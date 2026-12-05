using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Shared.Effects;

internal sealed class WorldEffectPlan
{
    public string EffectId { get; set; } = "";
    public string HandlerId { get; set; } = "";
    public string BranchId { get; set; } = "";
    public string Kind { get; set; } = "";
    public string CategoryGroupId { get; set; } = "";
    public string CategoryLabel { get; set; } = "";
    public double Magnitude { get; set; } = 1.0;
    public int StartTotalDay { get; set; }
    public int DurationDays { get; set; } = 1;
    public int EndTotalDay { get; set; }
    public string DisplayText { get; set; } = "";
    public string PromptText { get; set; } = "";
    public int ContextBoost { get; set; }
    public List<string> CauseTags { get; set; } = new();
    public List<string> InterestTags { get; set; } = new();
    public LotteryResult? Lottery { get; set; }

    public void Normalize()
    {
        this.EffectId = (this.EffectId ?? "").Trim();
        this.HandlerId = (this.HandlerId ?? "").Trim();
        this.BranchId = (this.BranchId ?? "").Trim();
        this.Kind = (this.Kind ?? "").Trim();
        this.CategoryGroupId = (this.CategoryGroupId ?? "").Trim();
        this.CategoryLabel = (this.CategoryLabel ?? "").Trim();
        this.Magnitude = Math.Clamp(this.Magnitude, 0.10, 5.00);
        this.DurationDays = Math.Clamp(this.DurationDays, 1, 30);
        this.EndTotalDay = this.StartTotalDay + this.DurationDays - 1;
        this.DisplayText = (this.DisplayText ?? "").Trim();
        this.PromptText = (this.PromptText ?? "").Trim();
        this.ContextBoost = Math.Clamp(this.ContextBoost, 0, 100);
        this.CauseTags = NormalizeList(this.CauseTags);
        this.InterestTags = NormalizeList(this.InterestTags);
        this.Lottery?.Normalize();
    }

    public bool IsPrice => string.Equals(this.HandlerId, "price", StringComparison.Ordinal);

    public bool IsLottery => string.Equals(this.HandlerId, "lottery", StringComparison.Ordinal);

    public static WorldEffectPlan? FromEconomicImpact(EconomicImpact? impact)
    {
        if (impact is null)
            return null;

        impact.Normalize();
        var effect = new WorldEffectPlan
        {
            EffectId = impact.EffectId,
            HandlerId = "price",
            Kind = impact.Kind,
            CategoryGroupId = impact.CategoryGroupId,
            CategoryLabel = impact.CategoryLabel,
            Magnitude = impact.Multiplier,
            StartTotalDay = impact.StartTotalDay,
            DurationDays = impact.DurationDays,
            PromptText = string.Equals(impact.Kind, "ShopDiscount", StringComparison.Ordinal)
                ? $"{impact.CategoryLabel} shop price multiplier {impact.Multiplier:0.00}; duration {impact.DurationDays} days"
                : $"{impact.CategoryLabel} sale price multiplier {impact.Multiplier:0.00}; duration {impact.DurationDays} days"
        };
        effect.Normalize();
        return effect;
    }

    public EconomicImpact? ToEconomicImpact()
    {
        if (!this.IsPrice)
            return null;

        var impact = new EconomicImpact
        {
            EffectId = this.EffectId,
            Kind = this.Kind,
            CategoryGroupId = this.CategoryGroupId,
            CategoryLabel = this.CategoryLabel,
            Multiplier = this.Magnitude,
            StartTotalDay = this.StartTotalDay,
            DurationDays = this.DurationDays
        };
        impact.Normalize();
        return impact;
    }

    private static List<string> NormalizeList(List<string>? values)
    {
        values ??= new List<string>();
        for (int i = values.Count - 1; i >= 0; i--)
        {
            values[i] = (values[i] ?? "").Trim();
            if (values[i].Length == 0)
                values.RemoveAt(i);
        }

        return values.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}

