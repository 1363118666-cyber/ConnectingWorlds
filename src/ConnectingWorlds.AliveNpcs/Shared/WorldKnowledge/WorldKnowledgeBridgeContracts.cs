using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

/// <summary>Stable ownership markers shared by commerce and common knowledge.</summary>
public static class WorldKnowledgeBridgeCategoryIds
{
    public const string All = "";
    public const string Location = "builtin.location";
    public const string Commerce = "builtin.commerce";
    public const string Other = "builtin.other";
}

public sealed class WorldKnowledgeBridgeCategory
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
}

public static class WorldKnowledgeBridgeSources
{
    public const string Commerce = "world-commerce";
    public const string CommerceProductIdPrefix = "world-commerce.product.";
    public const string LocationChannel = "world-channel-locations";
    public const string WorldMap = "world-map";
}

/// <summary>Stable cross-module entry shape for a common-knowledge item.</summary>
public sealed class WorldKnowledgeBridgeEntry
{
    public const int LegacyDefaultMaxChars = 300;
    public const int LegacyExpandedDefaultMaxChars = 475;
    public const int DefaultMaxChars = 2000;

    public string Id { get; set; } = "";
    public string CategoryId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public List<string> Keywords { get; set; } = new();
    public WorldKnowledgeBridgeMatchMode MatchMode { get; set; } = WorldKnowledgeBridgeMatchMode.Any;
    public bool Enabled { get; set; } = true;
    public int Priority { get; set; }
    public List<string> TargetNpcNames { get; set; } = new();
    public int MaxChars { get; set; } = DefaultMaxChars;
    public List<string> RequiredKnowledgeIds { get; set; } = new();
    public string SourcePresetId { get; set; } = "";
    public int SourcePresetVersion { get; set; }
    public string SourceLocale { get; set; } = "";

    public WorldKnowledgeBridgeEntry Clone()
    {
        return new WorldKnowledgeBridgeEntry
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
        if (!Enum.IsDefined(typeof(WorldKnowledgeBridgeMatchMode), this.MatchMode))
            this.MatchMode = WorldKnowledgeBridgeMatchMode.Any;
        this.Priority = Math.Max(0, this.Priority);
        this.MaxChars = this.MaxChars <= LegacyExpandedDefaultMaxChars
            ? DefaultMaxChars
            : Math.Min(this.MaxChars, DefaultMaxChars);
    }

    private static List<string> NormalizeList(IEnumerable<string>? values)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalized = new List<string>();
        foreach (string? value in values ?? Enumerable.Empty<string>())
        {
            string trimmed = (value ?? "").Trim();
            if (trimmed.Length > 0 && seen.Add(trimmed))
                normalized.Add(trimmed);
        }

        return normalized;
    }
}

public enum WorldKnowledgeBridgeMatchMode
{
    Any = 0,
    All = 1
}

public sealed class WorldKnowledgeBridgePreview
{
    public IReadOnlyList<string> MatchedEntryIds { get; init; } = Array.Empty<string>();
    public string PromptBlock { get; init; } = "";
    public bool WasTruncated { get; init; }
}

public enum WorldKnowledgeBridgeSaveStatus
{
    Saved = 0,
    Unavailable = 1,
    Invalid = 2,
    SaveFailed = 3
}

public sealed class WorldKnowledgeBridgeSaveResult
{
    public WorldKnowledgeBridgeSaveStatus Status { get; init; }
    public WorldKnowledgeBridgeEntry? Entry { get; init; }
}

/// <summary>Narrow module-facing port for editing and previewing common knowledge.</summary>
public interface IWorldKnowledgeEntryBridge
{
    bool IsAvailable { get; }
    WorldKnowledgeBridgeEntry? GetEntry(string knowledgeId);
    WorldKnowledgeBridgeSaveResult SaveEntry(WorldKnowledgeBridgeEntry entry);
    WorldKnowledgeBridgePreview Preview(string npcName, string text);
}

/// <summary>Read-only catalog view for modules that only need to pick an existing entry.</summary>
public interface IWorldKnowledgeEntryCatalog
{
    bool IsAvailable { get; }
    WorldKnowledgeBridgeEntry? GetEntry(string knowledgeId);
    IReadOnlyList<WorldKnowledgeBridgeEntry> GetEntries();
    IReadOnlyList<WorldKnowledgeBridgeCategory> GetCategories();
}