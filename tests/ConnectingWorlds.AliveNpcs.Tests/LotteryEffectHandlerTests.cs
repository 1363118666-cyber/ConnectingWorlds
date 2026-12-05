using System;
using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class LotteryEffectHandlerTests
{
    [Theory]
    [InlineData(10, 16, false)]
    [InlineData(10, 17, true)]
    public void CanPlan_EnforcesSevenDayCooldown(int lastLotteryDay, int startDay, bool expected)
    {
        LotteryEffectHandler handler = new(TestLocalization.Create("zh"));
        WorldEffectPlanContext context = CreateContext(startDay);
        context.LastLotteryStartDay = lastLotteryDay;

        Assert.Equal(expected, handler.CanPlan(context));
    }

    [Fact]
    public void CanPlan_ForceEconomicEffectsBypassesLotteryCooldown()
    {
        LotteryEffectHandler handler = new(TestLocalization.Create("zh"));
        WorldEffectPlanContext context = CreateContext(12);
        context.LastLotteryStartDay = 11;
        context.ForceEconomicEffects = true;

        Assert.True(handler.CanPlan(context));
    }

    [Fact]
    public void TryPlan_StoresFullLotteryResultInsideWorldEffectPlan()
    {
        LotteryEffectHandler handler = new(TestLocalization.Create("zh"));
        WorldEffectPlanContext context = CreateContext(20);
        context.Random = new SequenceRandom(75, 80, 1500, 1);

        WorldEffectPlan? plan = handler.TryPlan(context);

        Assert.NotNull(plan);
        Assert.Equal("lottery", plan!.HandlerId);
        Assert.Equal("LuckyAudience", plan.Kind);
        Assert.NotNull(plan.Lottery);
        Assert.Equal("Alex", plan.Lottery!.WinnerInternalName);
        Assert.Equal(1, plan.Lottery.PercentageNumerator);
        Assert.Equal(100, plan.Lottery.PercentageDenominator);
        Assert.Equal(123, plan.Lottery.AwardAmount);
        Assert.Equal(LotteryWheelIds.PercentageWealth, plan.Lottery.WheelId);
        Assert.Equal(LotteryPrizeTierIds.Fourth, plan.Lottery.PrizeTierId);
        Assert.Contains("星辉财富轮", plan.DisplayText);
        Assert.Contains("四等奖", plan.DisplayText);
    }

    private static WorldEffectPlanContext CreateContext(int startDay)
    {
        return new WorldEffectPlanContext
        {
            Branch = new WorldEffectBranch
            {
                Id = "zuzu_lucky_audience_lottery",
                HandlerId = "lottery",
                Kind = "LuckyAudience"
            },
            Importance = 3,
            StartTotalDay = startDay,
            FactId = "tv:world_news_1_spring_4",
            LotteryPlayerName = "阿星",
            LotteryNpcCandidates = new List<LotteryNpcCandidate>
            {
                new("Abigail", "阿比盖尔"),
                new("Alex", "亚历克斯")
            },
            PlayerMoney = 12345,
            Random = new SequenceRandom(0, 0, 0, 0)
        };
    }

    private sealed class SequenceRandom : Random
    {
        private readonly Queue<int> Values;

        public SequenceRandom(params int[] values)
        {
            this.Values = new Queue<int>(values);
        }

        public override int Next(int minValue, int maxValue)
        {
            int value = this.Values.Count > 0 ? this.Values.Dequeue() : minValue;
            return Math.Clamp(value, minValue, Math.Max(minValue, maxValue - 1));
        }

        public override int Next(int maxValue)
        {
            return this.Next(0, maxValue);
        }
    }
}
