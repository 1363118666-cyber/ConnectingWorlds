using System;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

/// <summary>Owns the independent WorldMap app, save data and World Knowledge bridge use.</summary>
internal sealed class WorldMapModule
{
    private const string AliveNpcsId = "Lucas.AliveNpcs";

    private readonly IModHelper helper;
    private readonly IManifest manifest;
    private readonly IMonitor monitor;
    private readonly IWorldKnowledgeEntryBridge knowledgeBridge;
    private readonly WorldMapKnowledgeService knowledge;
    private WorldMapSaveStore? store;
    private WorldMapEditor? editor;
    private IDisposable? computerApp;
    private bool initialized;
    private bool saveLoaded;
    private WorldMapInitialPresetData? initialPreset;
    private bool initialPresetLoadAttempted;

    public WorldMapModule(
        IModHelper helper,
        IManifest manifest,
        IMonitor monitor,
        IWorldKnowledgeEntryBridge knowledgeBridge)
    {
        this.helper = helper;
        this.manifest = manifest;
        this.monitor = monitor;
        this.knowledgeBridge = knowledgeBridge;
        this.knowledge = new WorldMapKnowledgeService(knowledgeBridge);
    }

    public bool IsSaveLoaded => this.saveLoaded;

    public void BeginEditingSession()
    {
        this.EnsureInitialPresetSeeded();
        this.editor = new WorldMapEditor(this.Map);
    }

    public bool HasLoadErrors => this.store?.LoadErrors.Count > 0;
    public WorldMapSaveStatus SaveStatus => this.store?.Status ?? WorldMapSaveStatus.NotLoaded;
    public bool CanPersist => this.store?.CanPersist == true;
    public string Locale => this.helper.Translation.Locale ?? "en";
    public WorldMapDocument Map => this.store?.Document ?? WorldMapDocument.CreateEmpty();
    public WorldMapEditor Editor => this.editor ?? new WorldMapEditor(this.Map);
    public WorldMapKnowledgeService Knowledge => this.knowledge;
    public bool IsKnowledgeAvailable => this.knowledgeBridge.IsAvailable;

    public void Initialize()
    {
        if (this.initialized)
            return;

        this.helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        this.helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        this.helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        this.monitor.Log("World Map module initialized.", LogLevel.Trace);
        this.initialized = true;
    }

    public bool TryCreatePlace(string displayName, string colorId,
        out WorldMapPlace? place, out WorldMapPlaceError error)
    {
        if (!this.saveLoaded)
        {
            place = null;
            error = WorldMapPlaceError.NotFound;
            return false;
        }

        string id = "place-" + Guid.NewGuid().ToString("N");
        bool created = this.Map.TryCreatePlace(displayName, colorId, () => id, out place, out error);
        if (created)
            this.SaveMap();
        return created;
    }

    public bool TryRenamePlace(string placeId, string displayName, out WorldMapPlaceError error)
    {
        bool renamed = this.Map.TryRenamePlace(placeId, displayName, out error);
        if (renamed)
            this.SaveMap();
        return renamed;
    }

    public bool TryRecolorPlace(string placeId, string colorId, out WorldMapPlaceError error)
    {
        bool recolored = this.Map.TryRecolorPlace(placeId, colorId, out error);
        if (recolored)
            this.SaveMap();
        return recolored;
    }

    public bool DeletePlace(string placeId)
    {
        bool deleted = this.Editor.DeletePlace(placeId);
        if (deleted)
            this.SaveMap();
        return deleted;
    }

    public bool SaveMap()
    {
        if (!this.saveLoaded || this.store is null)
            return false;

        bool saved = this.store.Save();
        if (!saved)
            this.monitor.Log("World Map could not save its per-save data.", LogLevel.Error);
        return saved;
    }

    public bool DiscardUnsavedChanges()
    {
        if (this.store is null || !this.store.RestoreLastSaved())
            return false;
        this.editor = new WorldMapEditor(this.store.Document);
        return true;
    }
    public WorldMapKnowledgeStatus GetKnowledgeStatus(WorldMapPlace place) =>
        this.knowledge.GetStatus(place);

    public WorldKnowledgeBridgeEntry? GetSuggestedKnowledgeEntry(WorldMapPlace place) =>
        this.knowledge.GetSuggestedEntry(place);

    public WorldMapKnowledgeSnapshot GetKnowledgeSnapshot(WorldMapPlace place) =>
        this.knowledge.GetSnapshot(place);

    public bool TryUnlinkKnowledge(WorldMapPlace place) =>
        this.knowledge.Unlink(place, this.SaveMap);

    public bool TryRestorePresetKnowledge(WorldMapPlace place) =>
        this.knowledge.RestorePresetLink(place, this.SaveMap);

    public WorldKnowledgeBridgeEntry? GetKnowledgeEntry(WorldMapPlace place) =>
        this.knowledge.GetEntry(place);

    public WorldKnowledgeBridgeEntry BuildNewKnowledge(WorldMapPlace place) =>
        this.knowledge.BuildNewEntry(place, this.Locale);

    public WorldMapKnowledgeSaveOutcome SaveKnowledge(WorldMapPlace place, WorldKnowledgeBridgeEntry entry)
    {
        WorldMapKnowledgeSaveOutcome result = this.knowledge.Save(place, entry);
        if (result.Status == WorldKnowledgeBridgeSaveStatus.Saved)
            this.SaveMap();
        return result;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        IAliveNpcsComputerApi? computer =
            this.helper.ModRegistry.GetApi<IAliveNpcsComputerApi>(AliveNpcsId);
        if (computer is null)
        {
            this.monitor.Log("AliveNpcs computer API is unavailable; World Map cannot be opened.", LogLevel.Error);
            return;
        }

        this.computerApp = WorldMapAppRegistrar.Register(
            this.helper,
            this.monitor,
            this.manifest.UniqueID,
            computer,
            this);
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this.initialPreset = null;
        this.initialPresetLoadAttempted = false;
        this.store = new WorldMapSaveStore(
            () => this.helper.Data.ReadSaveData<WorldMapSaveData>(WorldMapSaveKeys.Map),
            data => this.helper.Data.WriteSaveData(WorldMapSaveKeys.Map, data));
        bool readSucceeded = this.store.Load();
        this.saveLoaded = true;
        this.editor = new WorldMapEditor(this.store.Document);
        foreach (string error in this.store.LoadErrors)
            this.monitor.Log($"World Map load: {error}", LogLevel.Warn);
        this.monitor.Log(
            $"World Map loaded: places={this.store.Document.Places.Count}, status={this.store.Status}, canPersist={this.store.CanPersist}, readSucceeded={readSucceeded}.",
            LogLevel.Trace);
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        if (this.saveLoaded)
            this.SaveMap();
        this.saveLoaded = false;
        this.store = null;
        this.editor = null;
        this.initialPreset = null;
        this.initialPresetLoadAttempted = false;
    }

    private void EnsureInitialPresetSeeded()
    {
        if (!this.saveLoaded || this.store is null || this.store.HasExistingSave)
            return;

        if (!this.initialPresetLoadAttempted)
        {
            this.initialPresetLoadAttempted = true;
            try
            {
                this.initialPreset = this.helper.Data.ReadJsonFile<WorldMapInitialPresetData>(
                    WorldMapAssetPaths.InitialMap);
            }
            catch (Exception ex)
            {
                this.monitor.Log($"Could not read the initial World Map preset: {ex.Message}", LogLevel.Error);
            }
        }

        if (this.initialPreset is null)
        {
            this.monitor.Log("Initial World Map preset is unavailable.", LogLevel.Error);
            return;
        }

        try
        {
            WorldMapSaveData seed = WorldMapInitialPresetBuilder.Build(
                this.initialPreset,
                key => this.helper.Translation.Get(key).ToString());
            WorldMapInitialSeedStatus result = this.store.TrySeedInitial(seed);
            if (result == WorldMapInitialSeedStatus.Seeded)
            {
                this.monitor.Log(
                    $"World Map initial preset seeded: places={this.store.Document.Places.Count}.",
                    LogLevel.Info);
            }
            else if (result == WorldMapInitialSeedStatus.SaveFailed)
            {
                this.monitor.Log(
                    "World Map initial preset was loaded but could not be saved.",
                    LogLevel.Error);
            }
            else if (result == WorldMapInitialSeedStatus.InvalidPreset)
            {
                this.monitor.Log(
                    $"World Map initial preset is invalid: {string.Join("; ", this.store.LoadErrors)}",
                    LogLevel.Error);
            }
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not build the initial World Map preset: {ex.Message}", LogLevel.Error);
        }
    }
}