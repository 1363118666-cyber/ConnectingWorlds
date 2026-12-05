using System.Linq;
using System.Text.Json;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class EconomyEffectConfigTests
{
    [Fact]
    public void PackagedJson_DeserializesWithApprovedValues()
    {
        string path = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ConnectingWorlds.AliveNpcs", "assets", "world-channel", "data", "economy_effects.json"));
        string json = File.ReadAllText(path);
        EconomyEffectConfig config = JsonSerializer.Deserialize<EconomyEffectConfig>(json)!;

        config.Normalize();
        TestLongContent.Load("zh").Apply(config);

        Assert.Equal(0.20, config.GetChance(3), 3);
        Assert.Equal(0.65, config.GetChance(5), 3);
        Assert.Equal(70, config.EffectKindWeights[EconomicEffectKinds.SellBonus]);
        Assert.Equal(30, config.EffectKindWeights[EconomicEffectKinds.ShopDiscount]);
        Assert.Equal("农作物", config.CategoryLabels["crops"]);
    }

    [Fact]
    public void CoreJson_PreservesEffectProbabilitiesWeightsAndRanges()
    {
        string path = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "ConnectingWorlds.AliveNpcs", "assets", "world-channel", "data", "economy_effects.json"));
        EconomyEffectConfig config = JsonSerializer.Deserialize<EconomyEffectConfig>(File.ReadAllText(path))!;
        config.Normalize();

        Assert.Equal(0.20, config.GetChance(3), 3);
        Assert.Equal(0.45, config.GetChance(4), 3);
        Assert.Equal(0.65, config.GetChance(5), 3);
        Assert.Equal(4, config.GlobalCooldownDays);
        Assert.Equal(14, config.SameCategoryCooldownDays);
        Assert.Equal(2, config.MaxActiveEffects);
        Assert.Equal(2, config.RecentCategoryCount);
        Assert.Equal(0.5, config.RecentCategoryWeightMultiplier, 3);
        Assert.Equal(70, config.EffectKindWeights[EconomicEffectKinds.SellBonus]);
        Assert.Equal(30, config.EffectKindWeights[EconomicEffectKinds.ShopDiscount]);
        Assert.Equal(
            "crops=40,artisan=33,fish=23,minerals=4",
            string.Join(",", config.SellCategoryWeights.Select(pair => $"{pair.Key}={pair.Value}")));
        Assert.Equal(
            "animal=55,cooking=40,fish=5",
            string.Join(",", config.ShopCategoryWeights.Select(pair => $"{pair.Key}={pair.Value}")));
        Assert.Equal(
            "1|1.05|1.10|1|1;2|1.10|1.20|1|2;3|1.50|1.80|2|3;4|1.80|2.20|3|4;5|2.20|2.60|4|5",
            string.Join(";", config.SellRanges.Select(range => $"{range.Importance}|{range.MinMultiplier:0.00}|{range.MaxMultiplier:0.00}|{range.MinDurationDays}|{range.MaxDurationDays}")));
        Assert.Equal(
            "1|0.90|0.95|1|1;2|0.85|0.90|1|2;3|0.70|0.80|2|3;4|0.55|0.70|3|4;5|0.40|0.55|4|5",
            string.Join(";", config.ShopRanges.Select(range => $"{range.Importance}|{range.MinMultiplier:0.00}|{range.MaxMultiplier:0.00}|{range.MinDurationDays}|{range.MaxDurationDays}")));
    }
}