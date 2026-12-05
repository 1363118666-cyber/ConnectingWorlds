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
        try
        {
            lock (this.gate)
            {
                this.state.Normalize();
                this.helper.Data.WriteSaveData(WorldKnowledgeSaveKeys.Library, this.state);
            }

            return true;
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not save World Knowledge: {ex.Message}", LogLevel.Error);
            return false;
        }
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

    public void ReplaceEntries(IEnumerable<WorldKnowledgeEntry>? entries)
    {
        lock (this.gate)
        {
            var replacement = new WorldKnowledgeSaveData
            {
                Entries = entries?.Select(entry => entry.Clone()).ToList() ?? new List<WorldKnowledgeEntry>(),
                SeededDefaultIds = this.state.SeededDefaultIds.ToList()
            };
            replacement.Normalize();
            this.state = replacement;
        }
    }

    public void Reset()
    {
        lock (this.gate)
            this.state = new WorldKnowledgeSaveData();
    }
}