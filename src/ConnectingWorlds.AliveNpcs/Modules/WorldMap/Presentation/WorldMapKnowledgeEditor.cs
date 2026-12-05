using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

internal enum WorldMapKnowledgeDraftError
{
    None = 0,
    MissingContent = 1,
    MissingKeywords = 2
}

/// <summary>Editable copy of one shared World Knowledge entry.</summary>
internal sealed class WorldMapKnowledgeEditorState
{
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string KeywordsText { get; set; } = "";
    public WorldKnowledgeBridgeMatchMode MatchMode { get; set; } = WorldKnowledgeBridgeMatchMode.Any;
    public bool Enabled { get; set; } = true;

    public static WorldMapKnowledgeEditorState FromEntry(WorldKnowledgeBridgeEntry entry)
    {
        return new WorldMapKnowledgeEditorState
        {
            Title = entry.Title ?? "",
            Content = entry.Content ?? "",
            KeywordsText = string.Join(", ", entry.Keywords ?? new List<string>()),
            MatchMode = entry.MatchMode,
            Enabled = entry.Enabled
        };
    }

    public bool TryBuildEntry(WorldKnowledgeBridgeEntry template,
        out WorldKnowledgeBridgeEntry entry, out WorldMapKnowledgeDraftError error)
    {
        entry = template.Clone();
        entry.Title = (this.Title ?? "").Trim();
        entry.Content = (this.Content ?? "").Trim();
        entry.Keywords = ParseKeywords(this.KeywordsText);
        entry.MatchMode = this.MatchMode;
        entry.Enabled = this.Enabled;

        if (entry.Content.Length == 0)
        {
            error = WorldMapKnowledgeDraftError.MissingContent;
            return false;
        }
        if (entry.Keywords.Count == 0)
        {
            error = WorldMapKnowledgeDraftError.MissingKeywords;
            return false;
        }

        error = WorldMapKnowledgeDraftError.None;
        return true;
    }

    public static List<string> ParseKeywords(string? value)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return (value ?? "")
            .Split(new[] { ',', '，', ';', '；', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(item => item.Trim())
            .Where(item => item.Length > 0 && seen.Add(item))
            .ToList();
    }
}