using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class EconomicImpactTests
{
    [Fact]
    public void Normalize_ComputesInclusiveEndDay()
    {
        var impact = new EconomicImpact { StartTotalDay = 10, DurationDays = 3 };
        impact.Normalize();

        Assert.Equal(12, impact.EndTotalDay);
        Assert.True(impact.IsActiveOn(10));
        Assert.True(impact.IsActiveOn(12));
        Assert.False(impact.IsActiveOn(13));
    }

    [Fact]
    public void RemainingDays_CountsCurrentDay()
    {
        var impact = new EconomicImpact { StartTotalDay = 10, DurationDays = 3, EndTotalDay = 12 };

        Assert.Equal(3, impact.RemainingDays(10));
        Assert.Equal(1, impact.RemainingDays(12));
        Assert.Equal(0, impact.RemainingDays(13));
    }

    [Fact]
    public void Normalize_ClampsMultiplierAndDuration()
    {
        var impact = new EconomicImpact { Multiplier = 0.01, DurationDays = 99 };
        impact.Normalize();

        Assert.Equal(0.1, impact.Multiplier, 3);
        Assert.Equal(30, impact.DurationDays);
    }
}