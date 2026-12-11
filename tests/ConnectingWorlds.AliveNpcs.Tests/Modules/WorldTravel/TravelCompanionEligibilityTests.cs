using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelCompanionEligibilityTests
{
    [Fact]
    public void IsEligible_RequiresExistingAndEnabledNpc()
    {
        Assert.True(TravelCompanionEligibility.IsEligible(true, false));
        Assert.False(TravelCompanionEligibility.IsEligible(true, true));
        Assert.False(TravelCompanionEligibility.IsEligible(false, false));
    }
}