using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvScheduleMathTests
{
    [Fact]
    public void CreatePlan_IsStableForSameSaveAndDay()
    {
        TvDailyPlan first = TvScheduleMath.CreatePlan(42UL, 120, "world_news", 25);
        TvDailyPlan second = TvScheduleMath.CreatePlan(42UL, 120, "world_news", 25);

        Assert.Equal(first, second);
    }

    [Fact]
    public void CreatePlan_ApproximatesTwentyFivePercentOverManyDays()
    {
        int aired = Enumerable.Range(0, 10000)
            .Count(day => TvScheduleMath.CreatePlan(99UL, day, "world_news").AirsToday);

        Assert.InRange(aired, 2250, 2750);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(100, true)]
    public void CreatePlan_UsesCustomDailyChance(int chance, bool expectedAirs)
    {
        TvDailyPlan plan = TvScheduleMath.CreatePlan(12UL, 55, "world_news", chance);
        Assert.Equal(expectedAirs, plan.AirsToday);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(100, true)]
    public void CreatePlanFromProgram_UsesProgramChance(int chance, bool expectedAirs)
    {
        var program = new TvProgram
        {
            DailyAirChancePercent = chance
        };

        TvDailyPlan plan = TvScheduleMath.CreatePlan(21UL, 77, program);
        Assert.Equal(expectedAirs, plan.AirsToday);
    }
}