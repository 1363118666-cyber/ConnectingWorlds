using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Result of the one-time starter-preset seed for a save.</summary>
public sealed class WorldKnowledgePresetSeedResult
{
    public bool Changed { get; init; }
    public bool AlreadySeeded { get; init; }
    public int Added { get; init; }
    public int Updated { get; init; }
    public int Skipped { get; init; }
}

/// <summary>Seeds a built-in preset once per save while preserving player edits and deletions.</summary>
public static class WorldKnowledgePresetSeeder
{
    public static WorldKnowledgePresetSeedResult Seed(
        WorldKnowledgeSaveData? data,
        WorldKnowledgePresetPack? pack,
        string? locale)
    {
        if (data == null || pack == null)
            return new WorldKnowledgePresetSeedResult();

        data.Normalize();
        string presetId = (pack.Id ?? "").Trim();
        List<WorldKnowledgeEntry> entries = pack.Entries ?? new List<WorldKnowledgeEntry>();
        if (presetId.Length == 0 || entries.Count == 0)
            return new WorldKnowledgePresetSeedResult();

        var seeded = new HashSet<string>(data.SeededDefaultIds, StringComparer.OrdinalIgnoreCase);
        if (seeded.Contains(presetId)
            || entries.Any(entry => entry != null && seeded.Contains(entry.Id)))
        {
            return new WorldKnowledgePresetSeedResult { AlreadySeeded = true };
        }

        WorldKnowledgePresetImportResult imported = WorldKnowledgePresetImporter.Import(data, pack, locale);
        data.SeededDefaultIds.Add(presetId);
        data.Normalize();
        return new WorldKnowledgePresetSeedResult
        {
            Changed = true,
            Added = imported.Added,
            Updated = imported.Updated,
            Skipped = imported.Skipped
        };
    }
}