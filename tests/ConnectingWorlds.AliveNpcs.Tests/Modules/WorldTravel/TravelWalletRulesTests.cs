using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelWalletRulesTests
{
    [Fact]
    public void CanSpend_AllowsFreeTicketsAndRejectsOverspending()
    {
        Assert.True(TravelWalletRules.CanSpend(0, 0));
        Assert.True(TravelWalletRules.CanSpend(5, 0));
        Assert.True(TravelWalletRules.CanSpend(5, 5));
        Assert.False(TravelWalletRules.CanSpend(4, 5));
        Assert.False(TravelWalletRules.CanSpend(5, -1));
    }
}