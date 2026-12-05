using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Selects the exact language, its primary language, or the default preset directory.</summary>
public static class WorldKnowledgePresetLocale
{
    public static string Resolve(string? requested, IEnumerable<string>? available)
    {
        var locales = (available ?? Array.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        string normalized = Normalize(requested);
        if (normalized.Length > 0)
        {
            string? exact = locales.FirstOrDefault(
                value => string.Equals(Normalize(value), normalized, StringComparison.OrdinalIgnoreCase));
            if (exact != null)
                return exact;

            int separator = normalized.IndexOf('-');
            string primary = separator < 0 ? normalized : normalized[..separator];
            string? primaryMatch = locales.FirstOrDefault(
                value => string.Equals(Normalize(value), primary, StringComparison.OrdinalIgnoreCase));
            if (primaryMatch != null)
                return primaryMatch;
        }

        string? fallback = locales.FirstOrDefault(
            value => string.Equals(Normalize(value), "default", StringComparison.OrdinalIgnoreCase));
        return fallback ?? "default";
    }

    private static string Normalize(string? value)
    {
        return (value ?? "")
            .Trim()
            .Replace('_', '-')
            .ToLowerInvariant();
    }
}