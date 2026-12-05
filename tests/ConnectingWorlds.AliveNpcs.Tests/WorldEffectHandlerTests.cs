using System;
using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldEffectHandlerTests
{
    [Fact]
    public void PriceHandler_PlansImportanceOneEffectsWithinLowTierRange()
    {
        var handler = new PriceEffectHandler(TestLocalization.Create("en"));
        WorldEffectPlanContext context = CreateContext(
            new WorldEffectBranch
            {
                Id = "test_crops",
                HandlerId = "price",
                Kind = EconomicEffectKinds.SellBonus,
                CategoryGroupId = "crops",
                CauseTags = new List<string> { "harvest", "demand" },
                InterestTags = new List<string> { "farming", "food" }
            },
            importance: 1,
            kindAvailable: true,
            random: new ConstantRandom(0));

        Assert.True(handler.CanPlan(context));
        WorldEffectPlan? plan = handler.TryPlan(context);

        Assert.NotNull(plan);
        Assert.Equal("price", plan!.HandlerId);
        Assert.Equal(EconomicEffectKinds.SellBonus, plan.Kind);
        Assert.Equal("crops", plan.CategoryGroupId);
        Assert.Equal(1.05, plan.Magnitude, 3);
        Assert.Equal(1, plan.DurationDays);
        Assert.Equal(10, plan.EndTotalDay);
        Assert.Contains("sale price", plan.PromptText);
        Assert.DoesNotContain("出售价", plan.PromptText);
        Assert.Contains("harvest", plan.CauseTags);
    }

    [Fact]
    public void PriceHandler_ReturnsNullWhenPatchKindIsUnavailable()
    {
        var handler = new PriceEffectHandler(TestLocalization.Create("en"));
        WorldEffectPlanContext context = CreateContext(
            new WorldEffectBranch
            {
                Id = "test_crops",
                HandlerId = "price",
                Kind = EconomicEffectKinds.SellBonus,
                CategoryGroupId = "crops"
            },
            importance: 2,
            kindAvailable: false,
            random: new ConstantRandom(0));

        Assert.False(handler.CanPlan(context));
        Assert.Null(handler.TryPlan(context));
    }

    [Fact]
    public void PriceHandler_ForceEconomicEffectsBypassesPacingLimits()
    {
        var handler = new PriceEffectHandler(TestLocalization.Create("en"));
        WorldEffectPlanContext context = CreateContext(
            new WorldEffectBranch
            {
                Id = "test_crops",
                HandlerId = "price",
                Kind = EconomicEffectKinds.SellBonus,
                CategoryGroupId = "crops"
            },
            importance: 3,
            kindAvailable: true,
            random: new ConstantRandom(0));
        context.ForceEconomicEffects = true;
        context.ActivePriceCount = context.Economy.MaxActiveEffects;
        context.History = new[]
        {
            new EconomicImpact
            {
                Kind = EconomicEffectKinds.SellBonus,
                CategoryGroupId = "crops",
                StartTotalDay = context.StartTotalDay - 1,
                DurationDays = 3
            }
        };

        Assert.True(handler.CanPlan(context));
        Assert.NotNull(handler.TryPlan(context));
    }

    [Fact]
    public void Registry_DispatchesToRegisteredHandler()
    {
        var registry = new WorldEffectRegistry();
        registry.Register(new PriceEffectHandler(TestLocalization.Create("en")));
        WorldEffectPlanContext context = CreateContext(
            new WorldEffectBranch
            {
                Id = "test_crops",
                HandlerId = "price",
                Kind = EconomicEffectKinds.SellBonus,
                CategoryGroupId = "crops"
            },
            importance: 2,
            kindAvailable: true,
            random: new ConstantRandom(0));

        WorldEffectPlan? plan = registry.TryPlan(context);

        Assert.NotNull(plan);
        Assert.Equal("price", plan!.HandlerId);
    }

    private static WorldEffectPlanContext CreateContext(
        WorldEffectBranch branch,
        int importance,
        bool kindAvailable,
        Random random)
    {
        branch.Normalize();
        return new WorldEffectPlanContext
        {
            Branch = branch,
            Importance = importance,
            StartTotalDay = 10,
            FactId = "tv:test",
            History = Array.Empty<EconomicImpact>(),
            ActivePriceCount = 0,
            Economy = EconomyEffectConfig.CreateDefault(),
            IsKindAvailable = _ => kindAvailable,
            Random = random
        };
    }

    private sealed class ConstantRandom : Random
    {
        private readonly int Value;

        public ConstantRandom(int value)
        {
            this.Value = value;
        }

        public override int Next(int minValue, int maxValue)
        {
            return Math.Clamp(this.Value, minValue, Math.Max(minValue, maxValue - 1));
        }

        public override int Next(int maxValue)
        {
            return this.Next(0, maxValue);
        }

        public override double NextDouble()
        {
            return 0.0;
        }
    }
}
