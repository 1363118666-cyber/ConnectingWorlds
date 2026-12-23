using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Creates a portable preset pack from the current save's knowledge entries.</summary>
public static class WorldKnowledgePresetExporter
{
    public const string ExportPresetId = "world-knowledge-player-export";

    public static WorldKnowledgePresetPack CreatePack(
        string? displayName,
        IEnumerable<WorldKnowledgeEntry>? entries,
        IEnumerable<WorldKnowledgeCategoryDefinition>? categories = null)
    {
        var exported = new List<WorldKnowledgeEntry>();
        foreach (WorldKnowledgeEntry? source in entries ?? Enumerable.Empty<WorldKnowledgeEntry>())
        {
            if (source == null)
                continue;

            WorldKnowledgeEntry entry = source.Clone();
            entry.Normalize();
            if (entry.CategoryId.Length == 0)
            {
                entry.CategoryId = WorldKnowledgeSourceClassifier.Classify(entry) switch
                {
                    WorldKnowledgeCategory.Location => WorldKnowledgeCategoryIds.Location,
                    WorldKnowledgeCategory.Commerce => WorldKnowledgeCategoryIds.Commerce,
                    _ => WorldKnowledgeCategoryIds.Other
                };
            }

            if (entry.Id.Length > 0 && entry.Content.Length > 0)
                exported.Add(entry);
        }

        var categoryById = (categories ?? Enumerable.Empty<WorldKnowledgeCategoryDefinition>())
            .Where(category => category != null)
            .Select(category => new WorldKnowledgeCategoryDefinition
            {
                Id = (category.Id ?? "").Trim(),
                Name = (category.Name ?? "").Trim()
            })
            .Where(category => category.Id.Length > 0 && category.Name.Length > 0)
            .GroupBy(category => category.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var usedCustomCategories = new List<WorldKnowledgeCategoryDefinition>();
        var seenCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (WorldKnowledgeEntry entry in exported)
        {
            string categoryId = (entry.CategoryId ?? "").Trim();
            if (categoryId.Length == 0
                || !seenCategories.Add(categoryId)
                || !categoryById.TryGetValue(categoryId, out WorldKnowledgeCategoryDefinition? category))
            {
                continue;
            }

            usedCustomCategories.Add(category);
        }

        return new WorldKnowledgePresetPack
        {
            SchemaVersion = 1,
            Id = ExportPresetId,
            Version = 1,
            Name = string.IsNullOrWhiteSpace(displayName) ? "World Knowledge Export" : displayName.Trim(),
            Categories = usedCustomCategories,
            Entries = exported
        };
    }

    public static string CreateFileName(string? playerName, DateTime localTime)
    {
        string safeName = SanitizeFileNamePart(playerName);
        return $"world-knowledge-{safeName}-{localTime:yyyyMMdd-HHmmss}.json";
    }

    private static string SanitizeFileNamePart(string? value)
    {
        string source = (value ?? "").Trim();
        if (source.Length == 0)
            return "farmer";

        var invalid = new HashSet<char>(Path.GetInvalidFileNameChars());
        invalid.UnionWith(new[] { ':', '*', '?', '"', '<', '>', '|', '/', '\\' });
        var builder = new StringBuilder(source.Length);
        bool previousDash = false;
        foreach (char c in source)
        {
            char output = invalid.Contains(c) || char.IsControl(c) ? '-' : c;
            if (output == '-')
            {
                if (previousDash)
                    continue;
                previousDash = true;
            }
            else
            {
                previousDash = false;
            }

            builder.Append(output);
        }

        string result = builder.ToString().Trim(' ', '-', '.');
        if (result.Length == 0)
            result = "farmer";
        return result.Length <= 40 ? result : result[..40].TrimEnd(' ', '-', '.');
    }
}