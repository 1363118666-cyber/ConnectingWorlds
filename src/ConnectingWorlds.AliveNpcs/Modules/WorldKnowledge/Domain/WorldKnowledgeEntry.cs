using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>How one knowledge entry decides whether it matches the current dialogue.</summary>
public enum WorldKnowledgeMatchMode
{
    Any = 0,
    All = 1
}

/// <summary>A player-authored common-knowledge entry kept in the current save.</summary>
public sealed class WorldKnowledgeEntry
{
    public const int DefaultMaxChars = WorldKnowledgeBridgeEntry.DefaultMaxChars;

    public string Id { get; set; } = "";
    public string CategoryId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public List<string> Keywords { get; set; } = new();
    public WorldKnowledgeMatchMode MatchMode { get; set; } = WorldKnowledgeMatchMode.Any;
    public bool Enabled { get; set; } = true;
    public int Priority { get; set; }
    public List<string> TargetNpcNames { get; set; } = new();
    public int MaxChars { get; set; } = DefaultMaxChars;
    public List<string> RequiredKnowledgeIds { get; set; } = new();
    public string SourcePresetId { get; set; } = "";
    public int SourcePresetVersion { get; set; }
    public string SourceLocale { get; set; } = "";

    public WorldKnowledgeEntry Clone()
    {
        return new WorldKnowledgeEntry
        {
            Id = this.Id,
            CategoryId = this.CategoryId,
            Title = this.Title,
            Content = this.Content,
            Keywords = new List<string>(this.Keywords ?? new List<string>()),
            MatchMode = this.MatchMode,
            Enabled = this.Enabled,
            Priority = this.Priority,
            TargetNpcNames = new List<string>(this.TargetNpcNames ?? new List<string>()),
            MaxChars = this.MaxChars,
            RequiredKnowledgeIds = new List<string>(this.RequiredKnowledgeIds ?? new List<string>()),
            SourcePresetId = this.SourcePresetId,
            SourcePresetVersion = this.SourcePresetVersion,
            SourceLocale = this.SourceLocale
        };
    }

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.CategoryId = (this.CategoryId ?? "").Trim();
        this.Title = (this.Title ?? "").Trim();
        this.Content = (this.Content ?? "").Trim();
        this.Keywords = NormalizeList(this.Keywords);
        this.TargetNpcNames = NormalizeList(this.TargetNpcNames);
        this.RequiredKnowledgeIds = NormalizeList(this.RequiredKnowledgeIds);
        this.RequiredKnowledgeIds.RemoveAll(id =>
            string.Equals(id, this.Id, StringComparison.OrdinalIgnoreCase));
        this.SourcePresetId = (this.SourcePresetId ?? "").Trim();
        if (this.Id.StartsWith(WorldKnowledgeBridgeSources.CommerceProductIdPrefix, StringComparison.OrdinalIgnoreCase))
            this.SourcePresetId = WorldKnowledgeBridgeSources.Commerce;
        this.SourceLocale = (this.SourceLocale ?? "").Trim();
        this.SourcePresetVersion = Math.Max(0, this.SourcePresetVersion);

        if (!Enum.IsDefined(typeof(WorldKnowledgeMatchMode), this.MatchMode))
            this.MatchMode = WorldKnowledgeMatchMode.Any;

        this.Priority = Math.Max(0, this.Priority);
        this.MaxChars = this.MaxChars <= WorldKnowledgeBridgeEntry.LegacyExpandedDefaultMaxChars
            ? DefaultMaxChars
            : Math.Min(this.MaxChars, DefaultMaxChars);
    }

    private static List<string> NormalizeList(IEnumerable<string>? values)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalized = new List<string>();
        if (values is null)
            return normalized;

        foreach (string? value in values)
        {
            string trimmed = (value ?? "").Trim();
            if (trimmed.Length == 0 || !seen.Add(trimmed))
                continue;

            normalized.Add(trimmed);
        }

        return normalized;
    }
}
