using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Owns the per-save common-knowledge payload and its read/write failures.</summary>
internal sealed class WorldKnowledgeStore
{
    private readonly object gate = new();
    private readonly IWorldKnowledgePersistence persistence;
    private WorldKnowledgeSaveData state = new();
    private WorldKnowledgeUnsavedCacheData recoveryCache = new();
    private string saveKey = "";


    internal WorldKnowledgeStore(IWorldKnowledgePersistence persistence)
    {
        this.persistence = persistence;
    }

    public void Load()
    {
        this.Load("");
    }

    public void Load(string? saveKey)
    {
        this.saveKey = (saveKey ?? "").Trim();
        this.recoveryCache = new WorldKnowledgeUnsavedCacheData();
        WorldKnowledgeSaveData loaded;
        try
        {
            loaded = this.persistence.ReadSaveData(WorldKnowledgeSaveKeys.Library)
                ?? new WorldKnowledgeSaveData();
        }
        catch (Exception ex)
        {
            this.persistence.LogError($"Could not read World Knowledge save data: {ex.Message}");
            loaded = new WorldKnowledgeSaveData();
        }

        loaded.Normalize();
        try
        {
            this.recoveryCache =
                this.persistence.ReadUnsavedCache(WorldKnowledgeSaveKeys.UnsavedCache)
                    ?? new WorldKnowledgeUnsavedCacheData();
            this.recoveryCache.Normalize();
            WorldKnowledgeSaveData? recovered = this.recoveryCache.Select(this.saveKey);
            if (recovered != null)
            {
                loaded = CloneState(recovered);
                loaded.Normalize();
                try
                {
                    this.persistence.WriteSaveData(WorldKnowledgeSaveKeys.Library, loaded);
                }
                catch (Exception ex)
                {
                    this.persistence.LogError(
                        $"Could not restore recovered World Knowledge save data: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            this.persistence.LogError($"Could not read the World Knowledge recovery cache: {ex.Message}");
        }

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
        int updated = 0;
        int skipped = 0;
        lock (this.gate)
        {
            foreach (WorldKnowledgePresetPack pack in packs ?? Enumerable.Empty<WorldKnowledgePresetPack>())
            {
                WorldKnowledgePresetImportResult result =
                    WorldKnowledgePresetImporter.Import(this.state, pack, locale);
                added += result.Added;
                updated += result.Updated;
                skipped += result.Skipped;
            }
        }

        return new WorldKnowledgePresetImportResult
        {
            Added = added,
            Updated = updated,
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

    public bool ReplaceEntriesAndSave(IEnumerable<WorldKnowledgeEntry>? entries)
    {
        lock (this.gate)
        {
            WorldKnowledgeSaveData backup = CloneState(this.state);
            this.ReplaceEntries(entries);
            if (this.TrySaveLocked())
                return true;

            this.state = backup;
            return false;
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

    public void ClearRecoveryCacheAfterSuccessfulSave()
    {
        lock (this.gate)
        {
            if (this.saveKey.Length == 0 || !this.recoveryCache.Forget(this.saveKey))
                return;

            try
            {
                this.recoveryCache.Normalize();
                this.persistence.WriteUnsavedCache(
                    WorldKnowledgeSaveKeys.UnsavedCache,
                    this.recoveryCache);
            }
            catch (Exception ex)
            {
                this.persistence.LogError(
                    $"Could not clear the World Knowledge recovery cache: {ex.Message}");
            }
        }
    }
    public void Reset()
    {
        lock (this.gate)
        {
            this.state = new WorldKnowledgeSaveData();
            this.recoveryCache = new WorldKnowledgeUnsavedCacheData();
            this.saveKey = "";
        }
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
            this.persistence.WriteSaveData(WorldKnowledgeSaveKeys.Library, this.state);
            if (this.saveKey.Length > 0)
            {
                this.recoveryCache.Remember(this.saveKey, CloneState(this.state));
                try
                {
                    this.recoveryCache.Normalize();
                    this.persistence.WriteUnsavedCache(
                        WorldKnowledgeSaveKeys.UnsavedCache,
                        this.recoveryCache);
                }
                catch (Exception ex)
                {
                    this.persistence.LogError(
                        $"Could not update the World Knowledge recovery cache: {ex.Message}");
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            this.persistence.LogError($"Could not save World Knowledge: {ex.Message}");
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