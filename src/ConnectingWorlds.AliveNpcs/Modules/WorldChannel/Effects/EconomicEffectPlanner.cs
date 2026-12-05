using System;
using System.Collections.Generic;
using System.Linq;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class EconomicEffectPlanner
{
    public static EconomicImpact? TryPlan(
        int importance,
        int startTotalDay,
        string factId,
        IReadOnlyList<EconomicImpact> history,
        int activeEffectCount,
        EconomyEffectConfig config,
        Func<string, bool> isKindAvailable,
        Random random)
    {
        if (importance < 3)
            return null;

        double chance = config.GetChance(importance);
        if (chance <= 0.0 || random.NextDouble() >= chance)
            return null;

        if (activeEffectCount >= config.MaxActiveEffects)
            return null;

        EconomicImpact[] ordered = history
            .Where(effect => effect is not null)
            .OrderByDescending(effect => effect.StartTotalDay)
            .ThenByDescending(effect => effect.CategoryGroupId, StringComparer.Ordinal)
            .ToArray();

        int? lastStart = ordered.Length > 0 ? ordered[0].StartTotalDay : null;
        if (lastStart.HasValue && startTotalDay - lastStart.Value < config.GlobalCooldownDays)
            return null;

        string? kind = PickWeighted(
            config.EffectKindWeights,
            candidate => isKindAvailable(candidate) && (candidate == EconomicEffectKinds.SellBonus || candidate == EconomicEffectKinds.ShopDiscount),
            _ => 1.0,
            random);
        if (kind is null)
            return null;

        HashSet<string> recentCategories = ordered
            .Take(config.RecentCategoryCount)
            .Select(effect => effect.CategoryGroupId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        string? category = PickWeighted(
            config.GetCategoryWeights(kind),
            candidate => config.CategoryLabels.ContainsKey(candidate)
                && !IsOnCategoryCooldown(ordered, candidate, startTotalDay, config.SameCategoryCooldownDays),
            candidate => recentCategories.Contains(candidate) ? config.RecentCategoryWeightMultiplier : 1.0,
            random);
        if (category is null)
            return null;

        EconomicRange? range = config.GetRanges(kind)
            .Where(range => range.Importance == importance)
            .OrderByDescending(range => range.Importance)
            .FirstOrDefault();
        if (range is null)
            return null;

        int minStep = (int)Math.Round(range.MinMultiplier * 20, MidpointRounding.AwayFromZero);
        int maxStep = (int)Math.Round(range.MaxMultiplier * 20, MidpointRounding.AwayFromZero);
        double multiplier = random.Next(minStep, maxStep + 1) / 20.0;
        int duration = random.Next(range.MinDurationDays, range.MaxDurationDays + 1);
        var impact = new EconomicImpact
        {
            EffectId = $"price:{factId}",
            Kind = kind,
            CategoryGroupId = category,
            CategoryLabel = config.CategoryLabels[category],
            Multiplier = multiplier,
            StartTotalDay = startTotalDay,
            DurationDays = duration
        };
        impact.Normalize();
        return impact;
    }

    private static bool IsOnCategoryCooldown(
        IReadOnlyList<EconomicImpact> history,
        string category,
        int startTotalDay,
        int cooldownDays)
    {
        return history.Any(effect =>
            string.Equals(effect.CategoryGroupId, category, StringComparison.OrdinalIgnoreCase)
            && startTotalDay - effect.StartTotalDay < cooldownDays);
    }

    private static string? PickWeighted(
        IReadOnlyDictionary<string, double> weights,
        Func<string, bool> isAvailable,
        Func<string, double> weightMultiplier,
        Random random)
    {
        List<(string Key, double Weight)> candidates = weights
            .Where(pair => pair.Value > 0 && isAvailable(pair.Key))
            .Select(pair => (Key: pair.Key, Weight: pair.Value * weightMultiplier(pair.Key)))
            .Where(pair => pair.Weight > 0)
            .ToList();
        if (candidates.Count == 0)
            return null;

        double total = candidates.Sum(pair => pair.Weight);
        int roll = random.Next(0, Math.Max(1, (int)Math.Round(total)));
        foreach ((string key, double weight) in candidates)
        {
            if (roll < weight)
                return key;
            roll -= (int)Math.Round(weight);
        }

        return candidates[^1].Key;
    }
}