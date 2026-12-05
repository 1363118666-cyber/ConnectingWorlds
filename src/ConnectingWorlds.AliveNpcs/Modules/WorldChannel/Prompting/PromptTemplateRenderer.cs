using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Renders {{PLACEHOLDER}} prompt templates and rejects unresolved placeholders.</summary>
internal static class PromptTemplateRenderer
{
    private static readonly Regex PlaceholderPattern = new(
        @"\{\{([A-Za-z0-9_]+)\}\}",
        RegexOptions.Compiled);

    public static string? Render(string? template, IReadOnlyDictionary<string, string> replacements)
    {
        if (string.IsNullOrWhiteSpace(template))
            return null;

        string result = template;
        foreach (KeyValuePair<string, string> replacement in replacements)
        {
            result = result.Replace(
                "{{" + replacement.Key + "}}",
                replacement.Value ?? "",
                StringComparison.OrdinalIgnoreCase);
        }

        return FindPlaceholders(result).Count == 0
            ? result.Trim()
            : null;
    }

    public static IReadOnlyList<string> FindPlaceholders(string? template)
    {
        if (string.IsNullOrWhiteSpace(template))
            return Array.Empty<string>();

        return PlaceholderPattern.Matches(template)
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}