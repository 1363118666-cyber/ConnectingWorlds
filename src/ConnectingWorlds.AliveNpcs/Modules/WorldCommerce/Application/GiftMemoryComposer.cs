using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Localized fallback text used when an old order has no snapshot template.</summary>
public sealed record GiftMemoryFallbackText(
    string Template,
    string TemplateWithNote,
    string PlayerNameFallback);

/// <summary>Builds the short private fact sent to one NPC after delivery.</summary>
public static class GiftMemoryComposer
{
    public const int MaxMemoryChars = 500;

    private static readonly GiftMemoryFallbackText EnglishFallback = new(
        "{player} gave {npc} {product}, style {style}, price {price}g on {date}.",
        "{player} gave {npc} {product}, style {style}, price {price}g on {date}. Note: {note}",
        "Player");

    public static string Build(VirtualGiftOrder order)
    {
        return Build(order, null);
    }

    public static string Build(VirtualGiftOrder order, GiftMemoryFallbackText? fallback)
    {
        if (order is null)
            return "";

        string recipient = string.IsNullOrWhiteSpace(order.RecipientDisplayNameSnapshot)
            ? order.RecipientNpcName
            : order.RecipientDisplayNameSnapshot;
        GiftMemoryFallbackText resolvedFallback = ResolveFallback(fallback);
        string player = string.IsNullOrWhiteSpace(order.PlayerNameSnapshot)
            ? resolvedFallback.PlayerNameFallback
            : order.PlayerNameSnapshot;
        string note = Clean(order.PlayerNote);
        bool usingFallback = string.IsNullOrWhiteSpace(order.MemoryTemplateSnapshot);
        string template = usingFallback
            ? (note.Length > 0 ? resolvedFallback.TemplateWithNote : resolvedFallback.Template)
            : order.MemoryTemplateSnapshot;
        if (!usingFallback && note.Length == 0)
            template = RemoveEmptyNoteClause(template);

        string text = template
            .Replace("{player}", Clean(player), StringComparison.Ordinal)
            .Replace("{npc}", Clean(recipient), StringComparison.Ordinal)
            .Replace("{product}", Clean(order.ProductNameSnapshot), StringComparison.Ordinal)
            .Replace("{style}", Clean(order.StyleSnapshot), StringComparison.Ordinal)
            .Replace("{price}", Math.Max(0, order.PricePaid).ToString(), StringComparison.Ordinal)
            .Replace("{date}", Clean(order.DeliveryDateText), StringComparison.Ordinal)
            .Replace("{note}", note, StringComparison.Ordinal);

        text = new string(text.Where(ch => !char.IsControl(ch)).ToArray()).Trim();
        return text.Length <= MaxMemoryChars
            ? text
            : text.Substring(0, MaxMemoryChars).TrimEnd();
    }

    private static GiftMemoryFallbackText ResolveFallback(GiftMemoryFallbackText? fallback)
    {
        if (fallback is null
            || string.IsNullOrWhiteSpace(fallback.Template)
            || string.IsNullOrWhiteSpace(fallback.TemplateWithNote)
            || string.IsNullOrWhiteSpace(fallback.PlayerNameFallback))
        {
            return EnglishFallback;
        }

        return fallback;
    }

    private static string RemoveEmptyNoteClause(string template)
    {
        string result = Regex.Replace(
            template,
            @"(?is)\s*(?:the\s+)?(?:gift\s+)?note\s*:\s*\{note\}\s*$",
            "");
        result = Regex.Replace(
            result,
            @"\s*礼物附言\s*[:：]\s*\{note\}\s*$",
            "");
        result = Regex.Replace(
            result,
            @"(?is)\s*(?:bilhete(?:\s+do\s+presente)?|observação|observacao|nota)\s*:\s*\{note\}\s*$",
            "");
        return result.Replace("{note}", "", StringComparison.Ordinal);
    }

    private static string Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        var builder = new StringBuilder(value.Length);
        foreach (char ch in value)
        {
            if (!char.IsControl(ch) || ch == '\n' || ch == '\t')
                builder.Append(ch);
        }

        return builder.ToString().Trim();
    }
}