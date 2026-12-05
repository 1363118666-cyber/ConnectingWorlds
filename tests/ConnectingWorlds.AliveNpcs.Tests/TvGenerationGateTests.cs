using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvGenerationGateTests
{
    [Fact]
    public void ShouldStart_ImmediatelyWhenTodayIsDue()
    {
        bool start = TvGenerationGate.ShouldStart(
            worldReady: true,
            programEnabled: true,
            airsToday: true,
            hasTodayEpisode: false,
            isGenerating: false);

        Assert.True(start);
    }

    [Theory]
    [InlineData(false, true, true, false, false)]
    [InlineData(true, false, true, false, false)]
    [InlineData(true, true, false, false, false)]
    [InlineData(true, true, true, true, false)]
    [InlineData(true, true, true, false, true)]
    public void ShouldStart_RequiresEveryGuard(
        bool worldReady,
        bool programEnabled,
        bool airsToday,
        bool hasTodayEpisode,
        bool isGenerating)
    {
        bool start = TvGenerationGate.ShouldStart(
            worldReady,
            programEnabled,
            airsToday,
            hasTodayEpisode,
            isGenerating);

        Assert.False(start);
    }
}