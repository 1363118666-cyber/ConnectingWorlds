using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class WorldTravelPlaceListNavigationTests
{
    [Fact]
    public void RemovingTheLastSelectedPlaceClampsSelectionToThePreviousRow()
    {
        Assert.Equal(1, WorldTravelPlaceListNavigation.IndexAfterRemoval(2, remainingCount: 2));
        Assert.Equal(0, WorldTravelPlaceListNavigation.IndexAfterRemoval(0, remainingCount: 1));
        Assert.Equal(-1, WorldTravelPlaceListNavigation.IndexAfterRemoval(0, remainingCount: 0));
    }

    [Fact]
    public void RemovingAPlaceClampsTheScrollToTheRemainingRows()
    {
        Assert.Equal(0, WorldTravelPlaceListNavigation.ScrollAfterRemoval(5, remainingCount: 2, visibleRows: 5));
        Assert.Equal(1, WorldTravelPlaceListNavigation.ScrollAfterRemoval(5, remainingCount: 6, visibleRows: 5));
    }
}