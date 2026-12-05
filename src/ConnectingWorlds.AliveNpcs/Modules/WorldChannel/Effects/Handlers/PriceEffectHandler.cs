using System;
using System.Collections.Generic;
using System.Linq;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class PriceEffectHandler : IWorldEffectHandler
{
    private readonly WorldChannelText Text;

    public PriceEffectHandler(WorldChannelText text)
    {
        this.Text = text;
    }

    public string HandlerId => "price";

    public bool CanPlan(WorldEffectPlanContext context)
    {
        if (!string.Equals(context.Branch.HandlerId, this.HandlerId, StringComparison.OrdinalIgnoreCase))
            return false;

        string kind = context.Branch.Kind;
        string category = context.Branch.CategoryGroupId;
        if (kind != EconomicEffectKinds.SellBonus && kind != EconomicEffectKinds.ShopDiscount)
            return false;
        if (string.IsNullOrWhiteSpace(category) || !context.Economy.CategoryLabels.ContainsKey(category))
            return false;
        if (!context.IsKindAvailable(kind))
            return false;
        if (context.Economy.GetRanges(kind).All(range => range.Importance != context.Importance))
            return false;

        // Debug-only override for exercising price HUD/patches without waiting out pacing gates.
        if (context.ForceEconomicEffects)
            return true;

        if (context.ActivePriceCount >= context.Economy.MaxActiveEffects)
            return false;

        EconomicImpact[] ordered = context.History
            .Where(effect => effect is not null)
            .OrderByDescending(effect => effect.StartTotalDay)
            .ThenByDescending(effect => effect.CategoryGroupId, StringComparer.Ordinal)
            .ToArray();
        if (ordered.Length > 0
            && context.StartTotalDay - ordered[0].StartTotalDay < context.Economy.GlobalCooldownDays)
        {
            return false;
        }

        return !ordered.Any(effect =>
            string.Equals(effect.CategoryGroupId, category, StringComparison.OrdinalIgnoreCase)
            && context.StartTotalDay - effect.StartTotalDay < context.Economy.SameCategoryCooldownDays);
    }

    public WorldEffectPlan? TryPlan(WorldEffectPlanContext context)
    {
        if (!this.CanPlan(context))
            return null;

        string kind = context.Branch.Kind;
        string category = context.Branch.CategoryGroupId;
        EconomicRange range = context.Economy.GetRanges(kind)
            .Where(candidate => candidate.Importance == context.Importance)
            .OrderByDescending(candidate => candidate.Importance)
            .First();
        int minStep = (int)Math.Round(range.MinMultiplier * 20, MidpointRounding.AwayFromZero);
        int maxStep = (int)Math.Round(range.MaxMultiplier * 20, MidpointRounding.AwayFromZero);
        double multiplier = context.Random.Next(minStep, maxStep + 1) / 20.0;
        int duration = context.Random.Next(range.MinDurationDays, range.MaxDurationDays + 1);
        string promptLabel = context.Economy.CategoryLabels[category];
        string promptDirection = kind == EconomicEffectKinds.ShopDiscount ? "shop price" : "sale price";
        string label = this.Text.Category(category, promptLabel);
        string direction = this.Text.Direction(kind);
        string display = this.Text.Get("world-tv.effect.display", new Dictionary<string, string>
        {
            ["category"] = label,
            ["direction"] = direction,
            ["multiplier"] = multiplier.ToString("0.00"),
            ["days"] = duration.ToString()
        });
        string prompt = $"Price change; category: {promptLabel}; direction: {promptDirection}; multiplier: {multiplier:0.00}; duration: {duration} days";

        var effect = new WorldEffectPlan
        {
            EffectId = $"price:{context.FactId}",
            HandlerId = this.HandlerId,
            BranchId = context.Branch.Id,
            Kind = kind,
            CategoryGroupId = category,
            CategoryLabel = label,
            Magnitude = multiplier,
            StartTotalDay = context.StartTotalDay,
            DurationDays = duration,
            DisplayText = display,
            PromptText = prompt,
            CauseTags = new(context.Branch.CauseTags),
            InterestTags = new(context.Branch.InterestTags)
        };
        effect.Normalize();
        return effect;
    }
}
