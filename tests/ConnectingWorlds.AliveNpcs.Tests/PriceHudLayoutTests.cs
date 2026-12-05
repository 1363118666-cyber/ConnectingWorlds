using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class PriceHudLayoutTests
{
    [Theory]
    [InlineData(-560, -123)]
    [InlineData(0, 0)]
    [InlineData(1280, 0)]
    public void IconTopLeft_StaysInScreenSpaceWhenViewportOriginMoves(int viewportX, int viewportY)
    {
        (int x, int y) = PriceHudLayout.GetIconTopLeft(viewportX, viewportY);

        Assert.Equal(16, x);
        Assert.Equal(16, y);
    }
}
