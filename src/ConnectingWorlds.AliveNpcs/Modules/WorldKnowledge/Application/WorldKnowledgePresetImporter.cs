using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Copies missing preset entries into one save without overwriting player edits.</summary>
public static class WorldKnowledgePresetImporter
{
    public static WorldKnowledgePresetImportResult Import(
        WorldKnowledgeSaveData? data,
        WorldKnowledgePresetPack? pack,
        string? locale)
    {
        if (data == null || pack == null)
            return new WorldKnowledgePresetImportResult();

        data.Normalize();
        Dictionary<string, string> categoryMap =
            WorldKnowledgeCategoryService.MergeImportedCategories(data, pack.Categories);
        var existingIds = new HashSet<string>(
            data.Entries.Select(entry => entry.Id),
            StringComparer.OrdinalIgnoreCase);
        var existingTitles = new HashSet<string>(
            data.Entries.Select(entry => entry.Title).Where(title => title.Length > 0),
            StringComparer.OrdinalIgnoreCase);

        string presetId = (pack.Id ?? "").Trim();
        string sourceLocale = (locale ?? "").Trim();
        int added = 0;
        int updated = 0;
        int skipped = 0;
        bool categoryAssignmentsChanged = false;
        foreach (WorldKnowledgeEntry? candidate in pack.Entries ?? new List<WorldKnowledgeEntry>())
        {
            if (candidate == null)
            {
                skipped++;
                continue;
            }

            WorldKnowledgeEntry entry = candidate.Clone();
            string importedCategoryId = (entry.CategoryId ?? "").Trim();
            if (importedCategoryId.Length > 0 && categoryMap.TryGetValue(importedCategoryId, out string? mappedCategoryId))
                entry.CategoryId = mappedCategoryId;
            else if (importedCategoryId.Length > 0 && !WorldKnowledgeCategoryService.IsKnownCategoryId(data, importedCategoryId))
                entry.CategoryId = WorldKnowledgeCategoryIds.Other;

            if ((entry.CategoryId ?? "").Length == 0)
                entry.CategoryId = WorldKnowledgeCategoryService.ResolveCategoryId(data, entry);

            entry.SourcePresetId = presetId;
            entry.SourcePresetVersion = Math.Max(0, pack.Version);
            entry.SourceLocale = sourceLocale;
            entry.Normalize();
            string mappedCategoryIdValue = (entry.CategoryId ?? "").Trim();

            bool valid = presetId.Length > 0 && entry.Id.Length > 0 && entry.Content.Length > 0;
            WorldKnowledgeEntry? existingById = data.Entries.FirstOrDefault(existing =>
                existing != null
                && string.Equals(existing.Id, entry.Id, StringComparison.OrdinalIgnoreCase));
            bool duplicateTitle = entry.Title.Length > 0 && existingTitles.Contains(entry.Title);
            if (!valid || existingById != null || duplicateTitle)
            {
                if (existingById != null
                    && mappedCategoryIdValue.Length > 0
                    && !WorldKnowledgeCategoryService.IsKnownCategoryId(data, existingById.CategoryId)
                    && WorldKnowledgeCategoryService.IsKnownCategoryId(data, mappedCategoryIdValue))
                {
                    existingById.CategoryId = mappedCategoryIdValue;
                    categoryAssignmentsChanged = true;
                    updated++;
                }
                else
                {
                    skipped++;
                }

                continue;
            }

            data.Entries.Add(entry);
            existingIds.Add(entry.Id);
            if (entry.Title.Length > 0)
                existingTitles.Add(entry.Title);
            added++;
        }

        if (added > 0 || categoryAssignmentsChanged)
            data.Normalize();

        return new WorldKnowledgePresetImportResult
        {
            Added = added,
            Updated = updated,
            Skipped = skipped
        };
    }
}