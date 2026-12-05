using System;
using System.Text;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Normalizes AI text so it can render safely in the game font.</summary>
internal static class NewsResponseCleaner
{
    public static string Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        string value = text
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Replace("`", "")
            .Replace("*", "")
            .Trim();

        foreach (string prefix in new[]
        {
            "标题：", "标题:", "正文：", "正文:",
            "Título:", "Titulo:", "Manchete:", "Corpo:", "Texto:"
        })
        {
            if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                value = value[prefix.Length..].Trim();
        }

        StringBuilder builder = new(value.Length);
        foreach (char ch in value)
        {
            if (char.IsSurrogate(ch))
                continue; // emoji and other non-BMP glyphs do not render in the game font

            if (ch is >= '\uFE00' and <= '\uFE0F')
                continue; // variation selectors
            if (ch is >= '\u2600' and <= '\u27BF')
                continue; // common emoji/symbol range

            if (ch == '\n' || ch == '\t' || !char.IsControl(ch))
                builder.Append(ch == '\t' ? ' ' : ch);
        }

        return builder.ToString().Trim();
    }
}