using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Normalizes player-entered trigger keywords, including common CJK punctuation.</summary>
public static class WorldCommerceKeywordParser
{
    private static readonly char[] Separators = { ',', ';', '\n', '\r', '，', '；', '、' };

    public static List<string> Parse(string? value)
    {
        return (value ?? "")
            .Split(Separators, StringSplitOptions.RemoveEmptyEntries)
            .Select(keyword => keyword.Trim())
            .Where(keyword => keyword.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static List<string> Merge(IEnumerable<string>? keywords, string? requiredKeyword)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string? keyword in keywords ?? Enumerable.Empty<string>())
        {
            string trimmed = (keyword ?? "").Trim();
            if (trimmed.Length > 0 && seen.Add(trimmed))
                result.Add(trimmed);
        }

        string required = (requiredKeyword ?? "").Trim();
        if (required.Length > 0 && seen.Add(required))
            result.Add(required);

        return result;
    }
}