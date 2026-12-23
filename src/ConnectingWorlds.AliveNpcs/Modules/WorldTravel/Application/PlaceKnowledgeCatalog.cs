using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed record PlaceKnowledgeCategory(
    string Id,
    string CustomName,
    bool IsBuiltIn);

public static class PlaceKnowledgeCatalog
{
    public static IReadOnlyList<PlaceKnowledgeCategory> BuildCategories(
        IEnumerable<WorldKnowledgeBridgeCategory>? customCategories)
    {
        var categories = new List<PlaceKnowledgeCategory>
        {
            new(WorldKnowledgeBridgeCategoryIds.All, "", true),
            new(WorldKnowledgeBridgeCategoryIds.Location, "", true),
            new(WorldKnowledgeBridgeCategoryIds.Commerce, "", true),
            new(WorldKnowledgeBridgeCategoryIds.Other, "", true)
        };
        var seen = new HashSet<string>(
            categories.Select(category => category.Id),
            StringComparer.OrdinalIgnoreCase);
        foreach (WorldKnowledgeBridgeCategory category in customCategories ?? Enumerable.Empty<WorldKnowledgeBridgeCategory>())
        {
            string id = (category?.Id ?? "").Trim();
            string name = (category?.Name ?? "").Trim();
            if (id.Length == 0 || name.Length == 0 || !seen.Add(id))
                continue;
            categories.Add(new PlaceKnowledgeCategory(id, name, false));
        }
        return categories;
    }

    public static IReadOnlyList<WorldKnowledgeBridgeEntry> Filter(
        IEnumerable<WorldKnowledgeBridgeEntry>? entries,
        string? categoryId)
    {
        string filter = (categoryId ?? "").Trim();
        return (entries ?? Enumerable.Empty<WorldKnowledgeBridgeEntry>())
            .Where(entry => entry is not null)
            .Where(entry => filter.Length == 0
                || string.Equals(entry.CategoryId, filter, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }
}
