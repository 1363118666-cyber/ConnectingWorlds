using System;
using System.Collections.Generic;
using System.Linq;


namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class EconomicEffectKinds
{
    public const string SellBonus = "SellBonus";
    public const string ShopDiscount = "ShopDiscount";
}

internal sealed class EconomicRange
{
    public int Importance { get; set; }
    public double MinMultiplier { get; set; } = 1.0;
    public double MaxMultiplier { get; set; } = 1.0;
    public int MinDurationDays { get; set; } = 1;
    public int MaxDurationDays { get; set; } = 1;

    public void Normalize()
    {
        this.MinMultiplier = Math.Clamp(this.MinMultiplier, 0.10, 5.00);
        this.MaxMultiplier = Math.Clamp(this.MaxMultiplier, this.MinMultiplier, 5.00);
        this.MinDurationDays = Math.Clamp(this.MinDurationDays, 1, 30);
        this.MaxDurationDays = Math.Clamp(this.MaxDurationDays, this.MinDurationDays, 30);
    }
}

internal sealed class EconomyEffectConfig
{
    public int SchemaVersion { get; set; } = 1;
    public Dictionary<string, double> EconomicChanceByImportance { get; set; } = new()
    {
        ["3"] = 0.20,
        ["4"] = 0.45,
        ["5"] = 0.65
    };
    public int GlobalCooldownDays { get; set; } = 4;
    public int SameCategoryCooldownDays { get; set; } = 14;
    public int MaxActiveEffects { get; set; } = 2;
    public int RecentCategoryCount { get; set; } = 2;
    public double RecentCategoryWeightMultiplier { get; set; } = 0.5;
    public Dictionary<string, double> EffectKindWeights { get; set; } = new()
    {
        [EconomicEffectKinds.SellBonus] = 70,
        [EconomicEffectKinds.ShopDiscount] = 30
    };
    public Dictionary<string, double> SellCategoryWeights { get; set; } = new()
    {
        ["crops"] = 40,
        ["artisan"] = 33,
        ["fish"] = 23,
        ["minerals"] = 4
    };
    public Dictionary<string, double> ShopCategoryWeights { get; set; } = new()
    {
        ["animal"] = 55,
        ["cooking"] = 40,
        ["fish"] = 5
    };
    public Dictionary<string, string> CategoryLabels { get; set; } = new()
    {
        ["crops"] = "Crops",
        ["artisan"] = "Artisan goods",
        ["fish"] = "Fish",
        ["minerals"] = "Minerals",
        ["animal"] = "Animal products",
        ["cooking"] = "Cooking"
    };
    public List<EconomicRange> SellRanges { get; set; } = new()
    {
        new() { Importance = 1, MinMultiplier = 1.05, MaxMultiplier = 1.10, MinDurationDays = 1, MaxDurationDays = 1 },
        new() { Importance = 2, MinMultiplier = 1.10, MaxMultiplier = 1.20, MinDurationDays = 1, MaxDurationDays = 2 },
        new() { Importance = 3, MinMultiplier = 1.50, MaxMultiplier = 1.80, MinDurationDays = 2, MaxDurationDays = 3 },
        new() { Importance = 4, MinMultiplier = 1.80, MaxMultiplier = 2.20, MinDurationDays = 3, MaxDurationDays = 4 },
        new() { Importance = 5, MinMultiplier = 2.20, MaxMultiplier = 2.60, MinDurationDays = 4, MaxDurationDays = 5 }
    };
    public List<EconomicRange> ShopRanges { get; set; } = new()
    {
        new() { Importance = 1, MinMultiplier = 0.90, MaxMultiplier = 0.95, MinDurationDays = 1, MaxDurationDays = 1 },
        new() { Importance = 2, MinMultiplier = 0.85, MaxMultiplier = 0.90, MinDurationDays = 1, MaxDurationDays = 2 },
        new() { Importance = 3, MinMultiplier = 0.70, MaxMultiplier = 0.80, MinDurationDays = 2, MaxDurationDays = 3 },
        new() { Importance = 4, MinMultiplier = 0.55, MaxMultiplier = 0.70, MinDurationDays = 3, MaxDurationDays = 4 },
        new() { Importance = 5, MinMultiplier = 0.40, MaxMultiplier = 0.55, MinDurationDays = 4, MaxDurationDays = 5 }
    };

    public static EconomyEffectConfig CreateDefault()
    {
        return new EconomyEffectConfig();
    }


    public void Normalize()
    {
        EconomyEffectConfig defaults = CreateDefault();
        this.EconomicChanceByImportance ??= new Dictionary<string, double>();
        foreach ((string key, double value) in defaults.EconomicChanceByImportance)
            this.EconomicChanceByImportance.TryAdd(key, value);

        this.EffectKindWeights ??= new Dictionary<string, double>();
        foreach ((string key, double value) in defaults.EffectKindWeights)
            this.EffectKindWeights.TryAdd(key, value);

        this.SellCategoryWeights ??= new Dictionary<string, double>();
        foreach ((string key, double value) in defaults.SellCategoryWeights)
            this.SellCategoryWeights.TryAdd(key, value);

        this.ShopCategoryWeights ??= new Dictionary<string, double>();
        foreach ((string key, double value) in defaults.ShopCategoryWeights)
            this.ShopCategoryWeights.TryAdd(key, value);

        this.CategoryLabels ??= new Dictionary<string, string>();
        foreach ((string key, string value) in defaults.CategoryLabels)
            this.CategoryLabels.TryAdd(key, value);

        this.SellRanges ??= new List<EconomicRange>();
        if (this.SellRanges.Count == 0)
            this.SellRanges = defaults.SellRanges;
        this.ShopRanges ??= new List<EconomicRange>();
        if (this.ShopRanges.Count == 0)
            this.ShopRanges = defaults.ShopRanges;

        this.GlobalCooldownDays = Math.Clamp(this.GlobalCooldownDays, 0, 60);
        this.SameCategoryCooldownDays = Math.Clamp(this.SameCategoryCooldownDays, 0, 120);
        this.MaxActiveEffects = Math.Clamp(this.MaxActiveEffects, 1, 10);
        this.RecentCategoryCount = Math.Clamp(this.RecentCategoryCount, 0, 20);
        this.RecentCategoryWeightMultiplier = Math.Clamp(this.RecentCategoryWeightMultiplier, 0.0, 1.0);

        foreach (EconomicRange range in this.SellRanges.Concat(this.ShopRanges))
            range.Normalize();
    }

    public double GetChance(int importance)
    {
        return this.EconomicChanceByImportance.TryGetValue(importance.ToString(), out double chance)
            ? Math.Clamp(chance, 0.0, 1.0)
            : 0.0;
    }

    public Dictionary<string, double> GetCategoryWeights(string kind)
    {
        return string.Equals(kind, EconomicEffectKinds.ShopDiscount, StringComparison.Ordinal)
            ? this.ShopCategoryWeights
            : this.SellCategoryWeights;
    }

    public List<EconomicRange> GetRanges(string kind)
    {
        return string.Equals(kind, EconomicEffectKinds.ShopDiscount, StringComparison.Ordinal)
            ? this.ShopRanges
            : this.SellRanges;
    }
}