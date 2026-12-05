using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>List-only grouping; matching and dialogue injection never read this value.</summary>
public enum WorldKnowledgeCategory
{
    All = 0,
    Location = 1,
    Commerce = 2,
    Other = 3
}

/// <summary>Classifies entries only by their stable source or stable source ID prefix.</summary>
public static class WorldKnowledgeSourceClassifier
{
    private const string LocationPreset = "world-channel-locations";
    private const string MapPreset = "world-map";
    private const string CommercePreset = WorldKnowledgeBridgeSources.Commerce;
    private const string MapKnowledgePrefix = "world-map.location.";
    private const string CommerceKnowledgePrefix = WorldKnowledgeBridgeSources.CommerceProductIdPrefix;

    public static WorldKnowledgeCategory Classify(WorldKnowledgeEntry? entry)
    {
        string source = (entry?.SourcePresetId ?? "").Trim();
        string id = (entry?.Id ?? "").Trim();

        if (IsSource(source, LocationPreset))
            return WorldKnowledgeCategory.Location;

        if (IsSource(source, MapPreset))
            return WorldKnowledgeCategory.Location;

        if (IsSource(source, CommercePreset))
            return WorldKnowledgeCategory.Commerce;

        if (source.Length == 0)
        {
            if (HasPrefix(id, MapKnowledgePrefix))
                return WorldKnowledgeCategory.Location;
            if (HasPrefix(id, CommerceKnowledgePrefix))
                return WorldKnowledgeCategory.Commerce;
        }

        return WorldKnowledgeCategory.Other;
    }

    public static List<WorldKnowledgeEntry> Filter(
        IEnumerable<WorldKnowledgeEntry>? entries,
        WorldKnowledgeCategory category)
    {
        return (entries ?? Enumerable.Empty<WorldKnowledgeEntry>())
            .Where(entry => entry != null)
            .Where(entry => category == WorldKnowledgeCategory.All || Classify(entry) == category)
            .ToList();
    }

    private static bool IsSource(string source, string root)
    {
        return string.Equals(source, root, StringComparison.OrdinalIgnoreCase)
            || HasPrefix(source, root + ".");
    }

    private static bool HasPrefix(string value, string prefix)
    {
        return value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}