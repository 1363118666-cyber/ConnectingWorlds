using System;
using System.Text;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Validates player-authored product names without changing stable catalog IDs.</summary>
public static class ProductNameRules
{
    public const int MaxLength = 60;

    public static string Normalize(string? value)
    {
        string normalized = NormalizeText(value);
        return normalized.Length <= MaxLength
            ? normalized
            : normalized.Substring(0, MaxLength).TrimEnd();
    }

    public static string NormalizeOfficial(string? value)
    {
        return NormalizeText(value);
    }

    private static string NormalizeText(string? value)
    {
        string raw = value ?? "";
        var builder = new StringBuilder(raw.Length);
        bool pendingSpace = false;
        foreach (char ch in raw)
        {
            if (char.IsControl(ch) || char.IsWhiteSpace(ch) || ch == '^')
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(ch);
        }

        return builder.ToString().Trim();
    }
}