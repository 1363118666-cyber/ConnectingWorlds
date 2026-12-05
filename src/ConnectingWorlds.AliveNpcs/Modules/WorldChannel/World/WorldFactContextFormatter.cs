using System;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class WorldFactContextFormatter
{
    public static string FormatLine(WorldFact fact, int summaryLimit)
    {
        string summary = Shorten(fact.Summary, summaryLimit);
        string effect = BuildPriceEffectSuffix(fact);
        return $"- {fact.LocationName}: {summary}{effect}";
    }

    private static string BuildPriceEffectSuffix(WorldFact fact)
    {
        EconomicImpact? impact = fact.EconomicImpact ?? fact.Effect?.ToEconomicImpact();
        if (impact is null)
            return "";

        string direction = string.Equals(impact.Kind, EconomicEffectKinds.ShopDiscount, StringComparison.Ordinal)
            ? "shop price"
            : "sale price";
        return $" [Market effect: {impact.CategoryLabel} {direction} x{impact.Multiplier:0.00} for {impact.DurationDays} days]";
    }

    private static string Shorten(string text, int maxChars)
    {
        string value = (text ?? "").Trim();
        int limit = Math.Max(1, maxChars);
        return value.Length <= limit ? value : value[..limit].TrimEnd() + "…";
    }
}
