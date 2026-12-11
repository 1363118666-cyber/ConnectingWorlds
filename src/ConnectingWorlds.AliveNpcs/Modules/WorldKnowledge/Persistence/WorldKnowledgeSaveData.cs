using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>The per-save common-knowledge library.</summary>
public sealed class WorldKnowledgeSaveData
{
    public const int CurrentSchemaVersion = 3;

    public int SchemaVersion { get; set; }
    public List<WorldKnowledgeEntry> Entries { get; set; } = new();
    public List<WorldKnowledgeCategoryDefinition> CustomCategories { get; set; } = new();
    public List<string> SeededDefaultIds { get; set; } = new();

    public void Normalize()
    {
        this.SchemaVersion = CurrentSchemaVersion;
        this.Entries ??= new List<WorldKnowledgeEntry>();
        this.CustomCategories ??= new List<WorldKnowledgeCategoryDefinition>();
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

        var seenCategoryIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenCategoryNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var categories = new List<WorldKnowledgeCategoryDefinition>();
        foreach (WorldKnowledgeCategoryDefinition? category in this.CustomCategories)
        {
            if (category is null)
                continue;

            category.Id = (category.Id ?? "").Trim();
            category.Name = (category.Name ?? "").Trim();
            if (category.Id.Length == 0 || category.Name.Length == 0)
                continue;
            if (string.Equals(category.Id, WorldKnowledgeCategoryIds.Location, StringComparison.OrdinalIgnoreCase)
                || string.Equals(category.Id, WorldKnowledgeCategoryIds.Commerce, StringComparison.OrdinalIgnoreCase)
                || string.Equals(category.Id, WorldKnowledgeCategoryIds.Other, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (category.Name.Length > WorldKnowledgeCategoryService.MaxNameChars)
                category.Name = category.Name[..WorldKnowledgeCategoryService.MaxNameChars].Trim();
            if (category.Name.Length == 0
                || !seenCategoryIds.Add(category.Id)
                || !seenCategoryNames.Add(category.Name))
            {
                continue;
            }

            categories.Add(category);
        }

        this.CustomCategories = categories;
        var validCategoryIds = new HashSet<string>(seenCategoryIds, StringComparer.OrdinalIgnoreCase)
        {
            WorldKnowledgeCategoryIds.Location,
            WorldKnowledgeCategoryIds.Commerce,
            WorldKnowledgeCategoryIds.Other
        };
        foreach (WorldKnowledgeEntry entry in this.Entries)
        {
            if (entry.CategoryId.Length > 0 && !validCategoryIds.Contains(entry.CategoryId))
                entry.CategoryId = WorldKnowledgeCategoryIds.Other;
        }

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