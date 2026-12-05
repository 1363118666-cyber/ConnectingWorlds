using System;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommerceProductGridTests
{
    [Theory]
    [InlineData(536, 150, 3)]
    [InlineData(804, 400, 4)]
    [InlineData(1100, 500, 5)]
    public void Calculate_UsesMultipleColumnsAndKeepsCardsInsideArea(
        int width,
        int height,
        int minimumColumns)
    {
        var area = new WorldCommerceRect(40, 80, width, height);

        WorldCommerceProductGridMetrics grid = WorldCommerceProductGridLayout.Calculate(area, 9);

        Assert.InRange(grid.Columns, minimumColumns, 5);
        Assert.True(grid.CardWidth > 0);
        Assert.True(grid.CardHeight > 0);
        Assert.True(grid.VisibleRows >= 1);
        Assert.True(grid.Columns * grid.VisibleRows >= 2);
        for (int index = 0; index < Math.Min(9, grid.Columns * grid.VisibleRows); index++)
            AssertInside(area, WorldCommerceProductGridLayout.CardRect(area, grid, index));
    }

    [Fact]
    public void Calculate_DoesNotReportMoreVisibleItemsThanAvailable()
    {
        var area = new WorldCommerceRect(0, 0, 536, 150);

        WorldCommerceProductGridMetrics grid = WorldCommerceProductGridLayout.Calculate(area, 2);

        Assert.Equal(2, WorldCommerceProductGridLayout.VisibleItemCount(grid, 2));
    }

    private static void AssertInside(WorldCommerceRect outer, WorldCommerceRect inner)
    {
        Assert.True(inner.Width > 0);
        Assert.True(inner.Height > 0);
        Assert.True(inner.Left >= outer.Left);
        Assert.True(inner.Top >= outer.Top);
        Assert.True(inner.Right <= outer.Right);
        Assert.True(inner.Bottom <= outer.Bottom);
    }
}