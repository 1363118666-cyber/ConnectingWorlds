using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

internal enum WorldKnowledgeDraftError
{
    None,
    MissingContent,
    MissingKeywords,
    ContentTooLong
}

/// <summary>Plain-text editor values converted into one normalized knowledge entry.</summary>
internal sealed class WorldKnowledgeEditorDraft
{
    public string Id { get; set; } = "";
    public string CategoryId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string KeywordsText { get; set; } = "";
    public string TargetNpcNamesText { get; set; } = "";
    public WorldKnowledgeMatchMode MatchMode { get; set; } = WorldKnowledgeMatchMode.Any;
    public bool Enabled { get; set; } = true;
    public int Priority { get; set; }
    public int MaxChars { get; set; } = WorldKnowledgeEntry.DefaultMaxChars;
    public List<string> RequiredKnowledgeIds { get; set; } = new();
    public string SourcePresetId { get; set; } = "";
    public int SourcePresetVersion { get; set; }
    public string SourceLocale { get; set; } = "";

    public static WorldKnowledgeEditorDraft FromEntry(WorldKnowledgeEntry entry)
    {
        return new WorldKnowledgeEditorDraft
        {
            Id = entry.Id,
            CategoryId = entry.CategoryId,
            Title = entry.Title,
            Content = entry.Content,
            KeywordsText = string.Join(", ", entry.Keywords),
            TargetNpcNamesText = string.Join(", ", entry.TargetNpcNames),
            MatchMode = entry.MatchMode,
            Enabled = entry.Enabled,
            Priority = entry.Priority,
            MaxChars = entry.MaxChars,
            RequiredKnowledgeIds = new List<string>(entry.RequiredKnowledgeIds ?? new List<string>()),
            SourcePresetId = entry.SourcePresetId,
            SourcePresetVersion = entry.SourcePresetVersion,
            SourceLocale = entry.SourceLocale
        };
    }

    public WorldKnowledgeDraftError Validate()
    {
        if (string.IsNullOrWhiteSpace(this.Content))
            return WorldKnowledgeDraftError.MissingContent;
        if ((this.Content ?? "").Trim().Length > WorldKnowledgeEntry.DefaultMaxChars)
            return WorldKnowledgeDraftError.ContentTooLong;
        if (ParseList(this.KeywordsText).Count == 0)
            return WorldKnowledgeDraftError.MissingKeywords;
        return WorldKnowledgeDraftError.None;
    }

    public bool TryCreateEntry(out WorldKnowledgeEntry? entry)
    {
        if (this.Validate() != WorldKnowledgeDraftError.None)
        {
            entry = null;
            return false;
        }

        entry = new WorldKnowledgeEntry
        {
            Id = string.IsNullOrWhiteSpace(this.Id)
                ? Guid.NewGuid().ToString("N")
                : this.Id.Trim(),
            CategoryId = this.CategoryId,
            Title = this.Title ?? "",
            Content = this.Content ?? "",
            Keywords = ParseList(this.KeywordsText).ToList(),
            MatchMode = this.MatchMode,
            Enabled = this.Enabled,
            Priority = this.Priority,
            TargetNpcNames = ParseList(this.TargetNpcNamesText).ToList(),
            MaxChars = this.MaxChars,
            RequiredKnowledgeIds = new List<string>(this.RequiredKnowledgeIds ?? new List<string>()),
            SourcePresetId = this.SourcePresetId,
            SourcePresetVersion = this.SourcePresetVersion,
            SourceLocale = this.SourceLocale
        };
        entry.Normalize();
        return true;
    }

    public static IReadOnlyList<string> ParseList(string? text)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var values = new List<string>();
        foreach (string part in (text ?? "").Split(
                     new[] { ',', '，', ';', '；', '\r', '\n', '、' },
                     StringSplitOptions.RemoveEmptyEntries))
        {
            string trimmed = part.Trim();
            if (trimmed.Length > 0 && seen.Add(trimmed))
                values.Add(trimmed);
        }

        return values;
    }
}