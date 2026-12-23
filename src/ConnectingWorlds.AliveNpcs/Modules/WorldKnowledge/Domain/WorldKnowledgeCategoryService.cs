using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

public static class WorldKnowledgeCategoryIds
{
    public const string All = WorldKnowledgeBridgeCategoryIds.All;
    public const string Location = WorldKnowledgeBridgeCategoryIds.Location;
    public const string Commerce = WorldKnowledgeBridgeCategoryIds.Commerce;
    public const string Other = WorldKnowledgeBridgeCategoryIds.Other;
}

public sealed class WorldKnowledgeCategoryDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";

    public WorldKnowledgeCategoryDefinition Clone()
    {
        return new WorldKnowledgeCategoryDefinition
        {
            Id = this.Id,
            Name = this.Name
        };
    }
}

public enum WorldKnowledgeCategoryMutationStatus
{
    Success = 0,
    InvalidName = 1,
    DuplicateName = 2,
    NotFound = 3,
    BuiltInReadOnly = 4,
    SaveFailed = 5
}

public sealed class WorldKnowledgeCategoryMutationResult
{
    public WorldKnowledgeCategoryMutationStatus Status { get; init; }
    public WorldKnowledgeCategoryDefinition? Category { get; init; }
    public int AffectedEntries { get; init; }
    public bool Success => this.Status == WorldKnowledgeCategoryMutationStatus.Success;
}

public static class WorldKnowledgeCategoryService
{
    public const int MaxNameChars = 20;

    private static readonly string[] ReservedNames =
    {
        "全部", "地点常识", "商品常识", "其他",
        "all", "locations", "goods", "other",
        "todos", "locais", "mercadorias", "outros"
    };

    public static WorldKnowledgeCategoryMutationResult Create(
        WorldKnowledgeSaveData? data,
        string? name)
    {
        if (data == null)
            return new WorldKnowledgeCategoryMutationResult { Status = WorldKnowledgeCategoryMutationStatus.InvalidName };

        string normalized = (name ?? "").Trim();
        if (normalized.Length == 0 || normalized.Length > MaxNameChars)
            return new WorldKnowledgeCategoryMutationResult { Status = WorldKnowledgeCategoryMutationStatus.InvalidName };

        data.Normalize();
        if (IsReservedName(normalized)
            || data.CustomCategories.Any(category => string.Equals(
                (category.Name ?? "").Trim(),
                normalized,
                StringComparison.OrdinalIgnoreCase)))
        {
            return new WorldKnowledgeCategoryMutationResult
            {
                Status = WorldKnowledgeCategoryMutationStatus.DuplicateName
            };
        }

        var category = new WorldKnowledgeCategoryDefinition
        {
            Id = "custom-" + Guid.NewGuid().ToString("N"),
            Name = normalized
        };
        data.CustomCategories.Add(category);
        return new WorldKnowledgeCategoryMutationResult
        {
            Status = WorldKnowledgeCategoryMutationStatus.Success,
            Category = new WorldKnowledgeCategoryDefinition { Id = category.Id, Name = category.Name }
        };
    }

    public static WorldKnowledgeCategoryMutationResult Rename(
        WorldKnowledgeSaveData? data,
        string? categoryId,
        string? name)
    {
        if (data == null)
            return new WorldKnowledgeCategoryMutationResult { Status = WorldKnowledgeCategoryMutationStatus.NotFound };

        data.Normalize();
        string id = (categoryId ?? "").Trim();
        if (IsBuiltInCategory(id))
            return new WorldKnowledgeCategoryMutationResult { Status = WorldKnowledgeCategoryMutationStatus.BuiltInReadOnly };

        string normalized = (name ?? "").Trim();
        if (normalized.Length == 0 || normalized.Length > MaxNameChars)
            return new WorldKnowledgeCategoryMutationResult { Status = WorldKnowledgeCategoryMutationStatus.InvalidName };

        WorldKnowledgeCategoryDefinition? category = data.CustomCategories.FirstOrDefault(
            item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
        if (category == null)
            return new WorldKnowledgeCategoryMutationResult { Status = WorldKnowledgeCategoryMutationStatus.NotFound };

        if (IsReservedName(normalized)
            || data.CustomCategories.Any(item =>
                !string.Equals(item.Id, category.Id, StringComparison.OrdinalIgnoreCase)
                && string.Equals((item.Name ?? "").Trim(), normalized, StringComparison.OrdinalIgnoreCase)))
        {
            return new WorldKnowledgeCategoryMutationResult
            {
                Status = WorldKnowledgeCategoryMutationStatus.DuplicateName
            };
        }

        category.Name = normalized;
        return new WorldKnowledgeCategoryMutationResult
        {
            Status = WorldKnowledgeCategoryMutationStatus.Success,
            Category = new WorldKnowledgeCategoryDefinition { Id = category.Id, Name = category.Name }
        };
    }

    public static WorldKnowledgeCategoryMutationResult Delete(
        WorldKnowledgeSaveData? data,
        string? categoryId)
    {
        if (data == null)
            return new WorldKnowledgeCategoryMutationResult { Status = WorldKnowledgeCategoryMutationStatus.NotFound };

        data.Normalize();
        string id = (categoryId ?? "").Trim();
        if (IsBuiltInCategory(id))
            return new WorldKnowledgeCategoryMutationResult { Status = WorldKnowledgeCategoryMutationStatus.BuiltInReadOnly };

        WorldKnowledgeCategoryDefinition? category = data.CustomCategories.FirstOrDefault(
            item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
        if (category == null)
            return new WorldKnowledgeCategoryMutationResult { Status = WorldKnowledgeCategoryMutationStatus.NotFound };

        data.CustomCategories.Remove(category);
        int affected = 0;
        foreach (WorldKnowledgeEntry entry in data.Entries)
        {
            if (!string.Equals(entry.CategoryId, category.Id, StringComparison.OrdinalIgnoreCase))
                continue;

            entry.CategoryId = WorldKnowledgeCategoryIds.Other;
            affected++;
        }

        return new WorldKnowledgeCategoryMutationResult
        {
            Status = WorldKnowledgeCategoryMutationStatus.Success,
            Category = new WorldKnowledgeCategoryDefinition { Id = category.Id, Name = category.Name },
            AffectedEntries = affected
        };
    }

    public static Dictionary<string, string> MergeImportedCategories(
        WorldKnowledgeSaveData? data,
        IEnumerable<WorldKnowledgeCategoryDefinition>? imported)
    {
        var mapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (data == null || imported == null)
            return mapping;

        data.Normalize();
        foreach (WorldKnowledgeCategoryDefinition? source in imported)
        {
            if (source == null)
                continue;

            string sourceId = (source.Id ?? "").Trim();
            string name = (source.Name ?? "").Trim();
            if (sourceId.Length == 0 || name.Length == 0 || IsBuiltInCategory(sourceId))
                continue;

            if (name.Length > MaxNameChars)
                name = name[..MaxNameChars].Trim();
            if (name.Length == 0 || IsReservedName(name))
                continue;

            WorldKnowledgeCategoryDefinition? existing = data.CustomCategories.FirstOrDefault(
                category => string.Equals(category.Id, sourceId, StringComparison.OrdinalIgnoreCase));
            existing ??= data.CustomCategories.FirstOrDefault(
                category => string.Equals((category.Name ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                mapping[sourceId] = existing.Id;
                continue;
            }

            string id = data.CustomCategories.Any(category =>
                    string.Equals(category.Id, sourceId, StringComparison.OrdinalIgnoreCase))
                ? "custom-" + Guid.NewGuid().ToString("N")
                : sourceId;
            var category = new WorldKnowledgeCategoryDefinition
            {
                Id = id,
                Name = name
            };
            data.CustomCategories.Add(category);
            mapping[sourceId] = category.Id;
        }

        return mapping;
    }

    public static string ResolveCategoryId(

        WorldKnowledgeSaveData? data,
        WorldKnowledgeEntry? entry)
    {
        string assigned = (entry?.CategoryId ?? "").Trim();
        if (IsBuiltInCategory(assigned))
            return assigned;

        if (data?.CustomCategories != null
            && data.CustomCategories.Any(category =>
                string.Equals((category.Id ?? "").Trim(), assigned, StringComparison.OrdinalIgnoreCase)))
        {
            return assigned;
        }

        return WorldKnowledgeSourceClassifier.Classify(entry) switch
        {
            WorldKnowledgeCategory.Location => WorldKnowledgeCategoryIds.Location,
            WorldKnowledgeCategory.Commerce => WorldKnowledgeCategoryIds.Commerce,
            _ => WorldKnowledgeCategoryIds.Other
        };
    }

    public static List<WorldKnowledgeEntry> Filter(
        WorldKnowledgeSaveData? data,
        IEnumerable<WorldKnowledgeEntry>? entries,
        string? categoryId)
    {
        string filter = (categoryId ?? "").Trim();
        return (entries ?? Enumerable.Empty<WorldKnowledgeEntry>())
            .Where(entry => entry != null)
            .Where(entry => filter.Length == 0
                || string.Equals(ResolveCategoryId(data, entry), filter, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private static bool IsReservedName(string name)
    {
        return ReservedNames.Any(reserved => string.Equals(
            reserved,
            name,
            StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsKnownCategoryId(WorldKnowledgeSaveData? data, string? categoryId)
    {
        string id = (categoryId ?? "").Trim();
        return IsBuiltInCategory(id)
            || (data?.CustomCategories?.Any(category =>
                string.Equals((category.Id ?? "").Trim(), id, StringComparison.OrdinalIgnoreCase)) == true);
    }

    private static bool IsBuiltInCategory(string id)

    {
        return string.Equals(id, WorldKnowledgeCategoryIds.Location, StringComparison.OrdinalIgnoreCase)
            || string.Equals(id, WorldKnowledgeCategoryIds.Commerce, StringComparison.OrdinalIgnoreCase)
            || string.Equals(id, WorldKnowledgeCategoryIds.Other, StringComparison.OrdinalIgnoreCase);
    }
}