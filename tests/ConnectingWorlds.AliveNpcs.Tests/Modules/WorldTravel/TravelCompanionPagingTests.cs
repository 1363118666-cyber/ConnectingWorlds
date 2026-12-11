using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelCompanionPagingTests
{
    [Fact]
    public void VisibleCount_UsesTheAvailableGridCapacity()
    {
        Assert.Equal(4, TravelCompanionPaging.VisibleCount(0, 12, 4));
        Assert.Equal(3, TravelCompanionPaging.VisibleCount(9, 12, 4));
        Assert.Equal(0, TravelCompanionPaging.VisibleCount(12, 12, 4));
    }

    [Fact]
    public void ClampScroll_KeepsLastDynamicPageVisible()
    {
        Assert.Equal(8, TravelCompanionPaging.ClampScroll(20, 12, 4));
        Assert.Equal(0, TravelCompanionPaging.ClampScroll(20, 3, 4));
    }
    [Fact]
    public void ClampScroll_KeepsLastPageVisible()
    {
        Assert.Equal(0, TravelCompanionPaging.ClampScroll(-3, 12));
        Assert.Equal(4, TravelCompanionPaging.ClampScroll(9, 12));
        Assert.Equal(0, TravelCompanionPaging.ClampScroll(5, 4));
    }

    [Fact]
    public void VisibleCount_NeverExceedsOnePage()
    {
        Assert.Equal(8, TravelCompanionPaging.VisibleCount(0, 12));
        Assert.Equal(4, TravelCompanionPaging.VisibleCount(8, 12));
        Assert.Equal(0, TravelCompanionPaging.VisibleCount(20, 12));
    }
}