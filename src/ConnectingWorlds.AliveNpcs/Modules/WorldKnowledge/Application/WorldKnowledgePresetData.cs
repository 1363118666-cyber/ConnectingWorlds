using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>One versioned bundle of optional common-knowledge entries shipped with the mod.</summary>
public sealed class WorldKnowledgePresetPack
{
    public int SchemaVersion { get; set; }
    public string Id { get; set; } = "";
    public int Version { get; set; }
    public string Name { get; set; } = "";
    public List<WorldKnowledgeCategoryDefinition> Categories { get; set; } = new();
    public List<WorldKnowledgeEntry> Entries { get; set; } = new();
}

/// <summary>The number of entries added or skipped by one preset import.</summary>
public sealed class WorldKnowledgePresetImportResult
{
    public int Added { get; init; }
    public int Updated { get; init; }
    public int Skipped { get; init; }
}

/// <summary>One selectable preset or shared export shown by the import picker.</summary>
public sealed class WorldKnowledgePresetChoice
{
    public WorldKnowledgePresetPack Pack { get; init; } = new();
    public string FileName { get; init; } = "";
    public string FullPath { get; init; } = "";
    public bool IsBuiltIn { get; init; }
    public string DisplayName => string.IsNullOrWhiteSpace(this.Pack.Name)
        ? System.IO.Path.GetFileNameWithoutExtension(this.FileName)
        : this.Pack.Name;
    public int EntryCount => this.Pack.Entries.Count;
}
/// <summary>Result of writing the current save's knowledge to a shareable file.</summary>
public sealed class WorldKnowledgeExportOutcome
{
    public bool Succeeded { get; init; }
    public bool HadEntries { get; init; }
    public int EntryCount { get; init; }
    public string FileName { get; init; } = "";
    public string FullPath { get; init; } = "";
}
/// <summary>The result surfaced by the menu after loading and saving one or more preset packs.</summary>
public sealed class WorldKnowledgePresetImportOutcome
{
    public int Added { get; init; }
    public int Updated { get; init; }
    public int Skipped { get; init; }
    public int PresetCount { get; init; }
    public bool SaveSucceeded { get; init; }
    public string Locale { get; init; } = "";
}