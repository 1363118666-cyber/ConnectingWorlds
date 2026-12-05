using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class EconomicEffectPlannerTests
{
    [Fact]
    public void LowImportance_DoesNotPlanEffect()
    {
        EconomicImpact? result = EconomicEffectPlanner.TryPlan(
            2, 50, "tv:x", Array.Empty<EconomicImpact>(), 0,
            EconomyEffectConfig.CreateDefault(), _ => true, new SequenceRandom(0.1));

        Assert.Null(result);
    }

    [Fact]
    public void SellBonus_UsesApprovedRange()
    {
        EconomicImpact? result = EconomicEffectPlanner.TryPlan(
            5, 50, "tv:x", Array.Empty<EconomicImpact>(), 0,
            EconomyEffectConfig.CreateDefault(), kind => kind == EconomicEffectKinds.SellBonus,
            new SequenceRandom(0.1, 0, 0, 0, 0));

        Assert.NotNull(result);
        Assert.Equal(EconomicEffectKinds.SellBonus, result!.Kind);
        Assert.Equal("crops", result.CategoryGroupId);
        Assert.Equal(2.2, result.Multiplier, 3);
        Assert.Equal(4, result.DurationDays);
        Assert.Equal(53, result.EndTotalDay);
    }

    [Fact]
    public void ShopDiscount_SelectsCookingWhenWeightRollIsHigh()
    {
        EconomicImpact? result = EconomicEffectPlanner.TryPlan(
            4, 50, "tv:x", Array.Empty<EconomicImpact>(), 0,
            EconomyEffectConfig.CreateDefault(), kind => kind == EconomicEffectKinds.ShopDiscount,
            new SequenceRandom(0.1, 0, 55, 0, 0));

        Assert.NotNull(result);
        Assert.Equal(EconomicEffectKinds.ShopDiscount, result!.Kind);
        Assert.Equal("cooking", result.CategoryGroupId);
    }

    [Fact]
    public void GlobalCooldown_BlocksEffect()
    {
        var recent = new EconomicImpact
        {
            Kind = EconomicEffectKinds.SellBonus,
            CategoryGroupId = "crops",
            StartTotalDay = 47,
            DurationDays = 3,
            EndTotalDay = 49
        };

        EconomicImpact? result = EconomicEffectPlanner.TryPlan(
            5, 50, "tv:x", new[] { recent }, 0,
            EconomyEffectConfig.CreateDefault(), _ => true, new SequenceRandom(0.1));

        Assert.Null(result);
    }

    [Fact]
    public void ActiveEffectCap_BlocksEffect()
    {
        EconomicImpact? result = EconomicEffectPlanner.TryPlan(
            5, 50, "tv:x", Array.Empty<EconomicImpact>(), 2,
            EconomyEffectConfig.CreateDefault(), _ => true, new SequenceRandom(0.1));

        Assert.Null(result);
    }

    private sealed class SequenceRandom : Random
    {
        private readonly Queue<double> Doubles;
        private readonly Queue<int> Integers;

        public SequenceRandom(params double[] doubles)
        {
            this.Doubles = new Queue<double>(doubles);
            this.Integers = new Queue<int>();
        }

        public SequenceRandom(params int[] integers)
        {
            this.Doubles = new Queue<double>();
            this.Integers = new Queue<int>(integers);
        }

        public SequenceRandom(double chance, params int[] integers)
        {
            this.Doubles = new Queue<double>(new[] { chance });
            this.Integers = new Queue<int>(integers);
        }

        public override double NextDouble()
        {
            return this.Doubles.Count > 0 ? this.Doubles.Dequeue() : 0D;
        }

        public override int Next(int minValue, int maxValue)
        {
            if (maxValue <= minValue)
                return minValue;
            int value = this.Integers.Count > 0 ? this.Integers.Dequeue() : minValue;
            return Math.Clamp(value, minValue, maxValue - 1);
        }

        public override int Next(int maxValue)
        {
            return this.Next(0, maxValue);
        }
    }
}