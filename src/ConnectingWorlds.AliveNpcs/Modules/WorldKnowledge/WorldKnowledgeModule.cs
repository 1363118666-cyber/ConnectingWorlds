using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>
/// Owns the World Knowledge module lifecycle, per-save library, computer app, and
/// conditional AliveNpcs reply provider.
/// </summary>
internal sealed class WorldKnowledgeModule
{
    private const string AliveNpcsId = "Lucas.AliveNpcs";
    private const string ProviderId = "world-knowledge";
    private const string StarterPresetId = "world-channel-locations";

    private readonly IModHelper helper;
    private readonly string ownerModId;
    private readonly IMonitor monitor;

    private WorldKnowledgeStore library = null!;
    private AliveNpcsDialogueContextHost dialogueHost = null!;
    private WorldKnowledgeDialogueInjection? dialogueInjection;
    private IDisposable? computerApp;
    private bool initialized;
    private bool saveLoaded;

    public WorldKnowledgeModule(IModHelper helper, string ownerModId, IMonitor monitor)
    {
        this.helper = helper;
        this.ownerModId = ownerModId;
        this.monitor = monitor;
    }

    public bool IsDialogueInjectionAvailable => this.dialogueHost?.IsAvailable == true;
    public bool IsDialogueInjectionActive => this.dialogueInjection?.IsActive == true;

    public IWorldKnowledgeEntryBridge CreateCommerceBridge()
    {
        return new WorldKnowledgeCommerceBridge(
            () => this.saveLoaded,
            this.GetEntries,
            this.ReplaceAndSaveEntries,
            this.Preview);
    }

    public IWorldKnowledgeEntryBridge CreateMapBridge()
    {
        return new WorldKnowledgeCommerceBridge(
            () => this.saveLoaded,
            this.GetEntries,
            this.ReplaceAndSaveEntries,
            this.Preview,
            WorldKnowledgeBridgeSources.WorldMap);
    }
    public IWorldKnowledgeEntryCatalog CreateTravelBridge()
    {
        return new WorldKnowledgeCommerceBridge(
            () => this.saveLoaded,
            this.GetEntries,
            this.ReplaceAndSaveEntries,
            this.Preview,
            WorldKnowledgeBridgeSources.Commerce,
            this.GetCategories,
            resolveCategoryIds: true);
    }

    public void Initialize()
    {
        if (this.initialized)
            return;

        this.library = new WorldKnowledgeStore(new SmapiWorldKnowledgePersistence(this.helper, this.monitor));
        this.EnsureSharedFolders();
        this.helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        this.helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        this.helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        this.helper.Events.GameLoop.Saved += this.OnSaved;
        this.helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;

        this.monitor.Log("World Knowledge module initialized.", LogLevel.Trace);
        this.initialized = true;
    }

    public IReadOnlyList<WorldKnowledgeEntry> GetEntries()
    {
        return this.library.SnapshotEntries();
    }

    public bool ReplaceAndSaveEntries(IEnumerable<WorldKnowledgeEntry>? entries)
    {
        return this.library.ReplaceEntriesAndSave(entries);
    }

    public IReadOnlyList<WorldKnowledgeCategoryDefinition> GetCategories()
    {
        return this.library.SnapshotCategories();
    }

    public WorldKnowledgeCategoryMutationResult CreateCategory(string name)
    {
        return this.library.CreateCategory(name);
    }

    public WorldKnowledgeCategoryMutationResult RenameCategory(string categoryId, string name)
    {
        return this.library.RenameCategory(categoryId, name);
    }

    public WorldKnowledgeCategoryMutationResult DeleteCategory(string categoryId)
    {
        return this.library.DeleteCategory(categoryId);
    }

    public WorldKnowledgePresetLoadResult GetPresetChoices()
    {
        return WorldKnowledgePresetLoader.Load(
            this.helper,
            this.monitor,
            this.helper.Translation.Locale);
    }

    public WorldKnowledgePresetImportOutcome ImportPresetAndSave(
        WorldKnowledgePresetChoice choice,
        string locale)
    {
        if (choice == null)
            return new WorldKnowledgePresetImportOutcome { SaveSucceeded = false, Locale = locale };

        IReadOnlyList<WorldKnowledgeEntry> beforeImport = this.library.SnapshotEntries();
        IReadOnlyList<WorldKnowledgeCategoryDefinition> beforeCategories = this.library.SnapshotCategories();
        WorldKnowledgePresetImportResult imported =
            this.library.ImportPresets(new[] { choice.Pack }, locale);
        bool saved = (imported.Added == 0
            && this.library.SnapshotCategories().Count == beforeCategories.Count)
            || this.library.Save();
        if (!saved)
        {
            this.library.ReplaceEntries(beforeImport);
            this.library.ReplaceCategories(beforeCategories);
        }
        return new WorldKnowledgePresetImportOutcome
        {
            Added = imported.Added,
            Updated = imported.Updated,
            Skipped = imported.Skipped,
            PresetCount = 1,
            SaveSucceeded = saved,
            Locale = locale
        };
    }

    public bool DeleteSharedPreset(WorldKnowledgePresetChoice choice)
    {
        if (choice == null || choice.IsBuiltIn)
            return false;

        bool deleted = WorldKnowledgeSharedPresetFiles.TryDelete(
            choice.FullPath,
            this.GetSharedPresetFolders());
        if (!deleted)
            this.monitor.Log($"Could not delete shared World Knowledge preset: {choice.FullPath}", LogLevel.Warn);
        return deleted;
    }

    public bool RenameSharedPreset(WorldKnowledgePresetChoice choice, string? newDisplayName)
    {
        if (choice == null || choice.IsBuiltIn)
            return false;

        bool renamed = WorldKnowledgeSharedPresetFiles.TryRenameDisplayName(
            choice.FullPath,
            newDisplayName,
            this.GetSharedPresetFolders());
        if (!renamed)
            this.monitor.Log($"Could not rename shared World Knowledge preset: {choice.FullPath}", LogLevel.Warn);
        return renamed;
    }
    public WorldKnowledgeExportOutcome ExportEntries()
    {
        IReadOnlyList<WorldKnowledgeEntry> entries = this.library.SnapshotEntries();
        if (entries.Count == 0)
        {
            return new WorldKnowledgeExportOutcome
            {
                Succeeded = false,
                HadEntries = false
            };
        }

        try
        {
            string relativeDirectory = "world-knowledge/exports";
            string absoluteDirectory = Path.Combine(
                this.helper.DirectoryPath,
                relativeDirectory.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(absoluteDirectory);

            string playerName = Context.IsWorldReady ? Game1.player?.Name ?? "farmer" : "farmer";
            string fileName = WorldKnowledgePresetExporter.CreateFileName(playerName, DateTime.Now);
            string displayName = $"{playerName} - {DateTime.Now:yyyy-MM-dd HH:mm}";
            WorldKnowledgePresetPack pack =
                WorldKnowledgePresetExporter.CreatePack(displayName, entries, this.library.SnapshotCategories());
            this.helper.Data.WriteJsonFile(relativeDirectory + "/" + fileName, pack);

            return new WorldKnowledgeExportOutcome
            {
                Succeeded = true,
                HadEntries = true,
                EntryCount = pack.Entries.Count,
                FileName = fileName,
                FullPath = Path.Combine(absoluteDirectory, fileName)
            };
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not export World Knowledge: {ex.Message}", LogLevel.Error);
            return new WorldKnowledgeExportOutcome
            {
                Succeeded = false,
                HadEntries = true,
                EntryCount = entries.Count
            };
        }
    }

    public string GetSharedImportFolder()
    {
        return Path.Combine(this.helper.DirectoryPath, "world-knowledge", "imports");
    }

    public string GetSharedExportFolder()
    {
        return Path.Combine(this.helper.DirectoryPath, "world-knowledge", "exports");
    }

    private string[] GetSharedPresetFolders()
    {
        return new[]
        {
            this.GetSharedImportFolder(),
            this.GetSharedExportFolder()
        };
    }

    public WorldKnowledgeSelection Preview(string npcName, string playerMessage)
    {
        return WorldKnowledgeSelector.Select(
            this.library.SnapshotEntries(),
            new WorldKnowledgeDialogueContext
            {
                NpcName = npcName ?? "",
                PlayerMessage = playerMessage ?? ""
            });
    }

    private void EnsureSharedFolders()
    {
        try
        {
            Directory.CreateDirectory(this.GetSharedImportFolder());
            Directory.CreateDirectory(this.GetSharedExportFolder());
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not prepare World Knowledge shared folders: {ex.Message}", LogLevel.Warn);
        }
    }
    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.dialogueHost = AliveNpcsDialogueContextHost.Create(
            this.helper,
            this.monitor,
            AliveNpcsId,
            this.ownerModId);

        IAliveNpcsComputerApi? computer = this.helper.ModRegistry.GetApi<IAliveNpcsComputerApi>(AliveNpcsId);
        if (computer == null)
        {
            this.monitor.Log("AliveNpcs computer API is unavailable; the World Knowledge app cannot be opened.", LogLevel.Error);
            return;
        }

        this.computerApp = WorldKnowledgeAppRegistrar.Register(
            this.helper,
            this.monitor,
            this.ownerModId,
            computer,
            this);
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this.library.Load(Game1.uniqueIDForThisGame.ToString(CultureInfo.InvariantCulture));
        this.SeedStarterPreset();
        this.saveLoaded = true;
        this.dialogueHost ??= AliveNpcsDialogueContextHost.Create(
            this.helper,
            this.monitor,
            AliveNpcsId,
            this.ownerModId);
        this.dialogueInjection ??= new WorldKnowledgeDialogueInjection(
            this.dialogueHost,
            this.library.SnapshotEntries,
            ProviderId);
        this.dialogueInjection.Activate();
    }

    private void SeedStarterPreset()
    {
        WorldKnowledgePresetLoadResult loaded = WorldKnowledgePresetLoader.Load(
            this.helper,
            this.monitor,
            this.helper.Translation.Locale);
        WorldKnowledgePresetChoice? starter = loaded.Choices.FirstOrDefault(
            choice => choice.IsBuiltIn
                && string.Equals(choice.Pack.Id, StarterPresetId, StringComparison.OrdinalIgnoreCase));
        if (starter == null)
        {
            this.monitor.Log("World Knowledge starter preset is unavailable.", LogLevel.Warn);
            return;
        }

        WorldKnowledgePresetSeedResult seeded =
            this.library.SeedPreset(starter.Pack, loaded.Locale);
        if (seeded.Changed && !this.library.Save())
            this.monitor.Log("World Knowledge starter preset was added but could not be saved.", LogLevel.Error);
    }
    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        this.dialogueInjection?.ResetConversation();
    }

    private void OnSaved(object? sender, SavedEventArgs e)
    {
        this.library.ClearRecoveryCacheAfterSuccessfulSave();
    }
    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.dialogueInjection?.Deactivate();
        this.saveLoaded = false;
        this.library.Reset();
    }
}