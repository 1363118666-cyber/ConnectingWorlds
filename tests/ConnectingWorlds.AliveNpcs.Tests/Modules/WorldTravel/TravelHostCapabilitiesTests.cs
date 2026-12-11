using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelHostCapabilitiesTests
{
    [Fact]
    public void CanStartTravel_RequiresDialogueContextAndTargetedMemory()
    {
        Assert.True(TravelHostCapabilities.CanStartTravel(true, true));
        Assert.False(TravelHostCapabilities.CanStartTravel(true, false));
        Assert.False(TravelHostCapabilities.CanStartTravel(false, true));
        Assert.False(TravelHostCapabilities.CanStartTravel(false, false));
    }
}