using System;
using System.Collections.Generic;
using System.Linq;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Owns the per-save common-knowledge payload and its read/write failures.</summary>
internal sealed class WorldKnowledgeStore
{
    private readonly object gate = new();
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private WorldKnowledgeSaveData state = new();

    public WorldKnowledgeStore(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;
    }

    public void Load()
    {
        WorldKnowledgeSaveData loaded;
        try
        {
            loaded = this.helper.Data.ReadSaveData<WorldKnowledgeSaveData>(WorldKnowledgeSaveKeys.Library)
                ?? new WorldKnowledgeSaveData();
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not read World Knowledge save data: {ex.Message}", LogLevel.Error);
            loaded = new WorldKnowledgeSaveData();
        }

        loaded.Normalize();
        lock (this.gate)
            this.state = loaded;
    }

    public bool Save()
    {
        lock (this.gate)
            return this.TrySaveLocked();
    }

    public WorldKnowledgePresetSeedResult SeedPreset(
        WorldKnowledgePresetPack pack,
        string? locale)
    {
        lock (this.gate)
            return WorldKnowledgePresetSeeder.Seed(this.state, pack, locale);
    }

    public WorldKnowledgePresetImportResult ImportPresets(
        IEnumerable<WorldKnowledgePresetPack>? packs,
        string? locale)
    {
        int added = 0;
        int skipped = 0;
        lock (this.gate)
        {
            foreach (WorldKnowledgePresetPack pack in packs ?? Enumerable.Empty<WorldKnowledgePresetPack>())
            {
                WorldKnowledgePresetImportResult result =
                    WorldKnowledgePresetImporter.Import(this.state, pack, locale);
                added += result.Added;
                skipped += result.Skipped;
            }
        }

        return new WorldKnowledgePresetImportResult
        {
            Added = added,
            Skipped = skipped
        };
    }

    public IReadOnlyList<WorldKnowledgeEntry> SnapshotEntries()
    {
        lock (this.gate)
            return this.state.Entries.Select(entry => entry.Clone()).ToList();
    }

    public IReadOnlyList<WorldKnowledgeCategoryDefinition> SnapshotCategories()
    {
        lock (this.gate)
            return this.state.CustomCategories.Select(category => category.Clone()).ToList();
    }

    public void ReplaceEntries(IEnumerable<WorldKnowledgeEntry>? entries)
    {
        lock (this.gate)
        {
            var replacement = new WorldKnowledgeSaveData
            {
                Entries = entries?.Select(entry => entry.Clone()).ToList() ?? new List<WorldKnowledgeEntry>(),
                CustomCategories = this.state.CustomCategories.Select(category => category.Clone()).ToList(),
                SeededDefaultIds = this.state.SeededDefaultIds.ToList()
            };
            replacement.Normalize();
            this.state = replacement;
        }
    }

    public void ReplaceCategories(IEnumerable<WorldKnowledgeCategoryDefinition>? categories)
    {
        lock (this.gate)
        {
            this.state.CustomCategories = categories?.Select(category => category.Clone()).ToList()
                ?? new List<WorldKnowledgeCategoryDefinition>();
            this.state.Normalize();
        }
    }

    public WorldKnowledgeCategoryMutationResult CreateCategory(string? name)
    {
        return this.MutateCategory(() => WorldKnowledgeCategoryService.Create(this.state, name));
    }

    public WorldKnowledgeCategoryMutationResult RenameCategory(string? categoryId, string? name)
    {
        return this.MutateCategory(() => WorldKnowledgeCategoryService.Rename(this.state, categoryId, name));
    }

    public WorldKnowledgeCategoryMutationResult DeleteCategory(string? categoryId)
    {
        return this.MutateCategory(() => WorldKnowledgeCategoryService.Delete(this.state, categoryId));
    }

    public void Reset()
    {
        lock (this.gate)
            this.state = new WorldKnowledgeSaveData();
    }

    private WorldKnowledgeCategoryMutationResult MutateCategory(
        Func<WorldKnowledgeCategoryMutationResult> mutation)
    {
        lock (this.gate)
        {
            WorldKnowledgeSaveData backup = CloneState(this.state);
            WorldKnowledgeCategoryMutationResult result = mutation();
            if (!result.Success || this.TrySaveLocked())
                return result;

            this.state = backup;
            return new WorldKnowledgeCategoryMutationResult
            {
                Status = WorldKnowledgeCategoryMutationStatus.SaveFailed,
                Category = result.Category,
                AffectedEntries = result.AffectedEntries
            };
        }
    }

    private bool TrySaveLocked()
    {
        try
        {
            this.state.Normalize();
            this.helper.Data.WriteSaveData(WorldKnowledgeSaveKeys.Library, this.state);
            return true;
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not save World Knowledge: {ex.Message}", LogLevel.Error);
            return false;
        }
    }

    private static WorldKnowledgeSaveData CloneState(WorldKnowledgeSaveData source)
    {
        return new WorldKnowledgeSaveData
        {
            SchemaVersion = source.SchemaVersion,
            Entries = source.Entries.Select(entry => entry.Clone()).ToList(),
            CustomCategories = source.CustomCategories.Select(category => category.Clone()).ToList(),
            SeededDefaultIds = source.SeededDefaultIds.ToList()
        };
    }
}