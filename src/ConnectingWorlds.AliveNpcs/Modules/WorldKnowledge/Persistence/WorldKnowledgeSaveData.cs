using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>The per-save common-knowledge library.</summary>
public sealed class WorldKnowledgeSaveData
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; set; }
    public List<WorldKnowledgeEntry> Entries { get; set; } = new();
    public List<string> SeededDefaultIds { get; set; } = new();

    public void Normalize()
    {
        this.SchemaVersion = CurrentSchemaVersion;
        this.Entries ??= new List<WorldKnowledgeEntry>();
        this.SeededDefaultIds ??= new List<string>();

        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalized = new List<WorldKnowledgeEntry>();
        foreach (WorldKnowledgeEntry? entry in this.Entries)
        {
            if (entry is null)
                continue;

            entry.Normalize();
            if (entry.Id.Length == 0 || entry.Content.Length == 0 || !seenIds.Add(entry.Id))
                continue;

            normalized.Add(entry);
        }

        this.Entries = normalized;

        var seenSeeded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seeded = new List<string>();
        foreach (string? id in this.SeededDefaultIds)
        {
            string trimmed = (id ?? "").Trim();
            if (trimmed.Length > 0 && seenSeeded.Add(trimmed))
                seeded.Add(trimmed);
        }

        this.SeededDefaultIds = seeded;
    }
}