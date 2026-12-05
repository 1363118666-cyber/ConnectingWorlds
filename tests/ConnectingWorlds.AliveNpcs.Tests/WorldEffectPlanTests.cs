using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldEffectPlanTests
{
    [Fact]
    public void Normalize_FillsDurationEndDayAndCollections()
    {
        var effect = new WorldEffectPlan
        {
            HandlerId = " custom ",
            BranchId = " branch ",
            Kind = " CustomKind ",
            StartTotalDay = 23,
            DurationDays = 0,
            CauseTags = null!,
            InterestTags = null!
        };

        effect.Normalize();

        Assert.Equal("custom", effect.HandlerId);
        Assert.Equal("branch", effect.BranchId);
        Assert.Equal("CustomKind", effect.Kind);
        Assert.Equal(1, effect.DurationDays);
        Assert.Equal(23, effect.EndTotalDay);
        Assert.Empty(effect.CauseTags);
        Assert.Empty(effect.InterestTags);
    }

    [Fact]
    public void ToEconomicImpact_ReturnsLegacyProjectionForPriceEffect()
    {
        var effect = new WorldEffectPlan
        {
            EffectId = "price:tv:day-1",
            HandlerId = "price",
            Kind = EconomicEffectKinds.SellBonus,
            CategoryGroupId = "crops",
            CategoryLabel = "农作物",
            Magnitude = 1.15,
            StartTotalDay = 20,
            DurationDays = 2
        };
        effect.Normalize();

        EconomicImpact? impact = effect.ToEconomicImpact();

        Assert.NotNull(impact);
        Assert.Equal("price:tv:day-1", impact!.EffectId);
        Assert.Equal("crops", impact.CategoryGroupId);
        Assert.Equal(1.15, impact.Multiplier, 3);
        Assert.Equal(21, impact.EndTotalDay);
    }

    [Fact]
    public void FromEconomicImpact_MapsLegacyFieldsToGenericPriceEffect()
    {
        var legacy = new EconomicImpact
        {
            EffectId = "price:tv:day-1",
            Kind = EconomicEffectKinds.ShopDiscount,
            CategoryGroupId = "fish",
            CategoryLabel = "鱼类",
            Multiplier = 0.88,
            StartTotalDay = 5,
            DurationDays = 2
        };
        legacy.Normalize();

        WorldEffectPlan? effect = WorldEffectPlan.FromEconomicImpact(legacy);

        Assert.NotNull(effect);
        Assert.Equal("price", effect!.HandlerId);
        Assert.Equal("fish", effect.CategoryGroupId);
        Assert.Equal(0.88, effect.Magnitude, 3);
        Assert.Equal(6, effect.EndTotalDay);
        Assert.Contains("shop price", effect.PromptText);
        Assert.DoesNotContain("价格倍率", effect.PromptText);
    }
}
