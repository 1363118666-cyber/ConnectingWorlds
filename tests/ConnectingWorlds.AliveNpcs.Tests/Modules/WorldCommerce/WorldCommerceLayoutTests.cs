using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommerceLayoutTests
{
    [Theory]
    [InlineData(640, 360)]
    [InlineData(1280, 720)]
    [InlineData(1366, 768)]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    public void Calculate_ProducesPositiveBoundsInsideTheViewport(int width, int height)
    {
        var viewport = new WorldCommerceRect(0, 0, width, height);

        WorldCommerceLayout layout = WorldCommerceLayout.Calculate(viewport);

        AssertInside(viewport, layout.Frame);
        AssertInside(layout.Frame, layout.Header);
        AssertInside(layout.Frame, layout.CategoryRail);
        AssertInside(layout.Frame, layout.Content);
        AssertInside(layout.Frame, layout.OrdersButton);
        AssertInside(layout.Frame, layout.EmptyIcon);
        AssertInside(layout.Header, layout.Wallet);
        Assert.True(layout.Close.Width > 0 && layout.Close.Height > 0);
    }

    [Fact]
    public void Calculate_IgnoresNegativeWorldSpaceViewportOrigin()
    {
        var desiredScreen = new WorldCommerceRect(0, 0, 1280, 720);
        var uiViewport = new WorldCommerceRect(-640, -360, 1280, 720);

        WorldCommerceLayout layout = WorldCommerceLayout.Calculate(uiViewport);

        AssertInside(desiredScreen, layout.Frame);
        AssertInside(desiredScreen, layout.Content);
        AssertInside(desiredScreen, layout.Detail);
    }

    [Fact]
    public void Calculate_HidesDetailSidebarOnSmallWidth()
    {
        WorldCommerceLayout small = WorldCommerceLayout.Calculate(new WorldCommerceRect(0, 0, 640, 360));
        WorldCommerceLayout large = WorldCommerceLayout.Calculate(new WorldCommerceRect(0, 0, 1280, 720));

        Assert.Equal(0, small.Detail.Width);
        Assert.True(large.Detail.Width > 0);
    }

    private static void AssertInside(WorldCommerceRect outer, WorldCommerceRect inner)
    {
        Assert.True(inner.Width >= 0);
        Assert.True(inner.Height >= 0);
        Assert.True(inner.Left >= outer.Left, $"{inner} left of {outer}");
        Assert.True(inner.Top >= outer.Top, $"{inner} above {outer}");
        Assert.True(inner.Right <= outer.Right, $"{inner} right of {outer}");
        Assert.True(inner.Bottom <= outer.Bottom, $"{inner} below {outer}");
    }
}