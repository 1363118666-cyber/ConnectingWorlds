using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvScrollMathTests
{
    [Theory]
    [InlineData(1, -1)]
    [InlineData(-1, 1)]
    [InlineData(0, 0)]
    public void WheelNotch_MovesExactlyOneRenderedLine(int direction, int expected)
    {
        int actual = TvScrollMath.GetWheelLineDelta(direction);

        Assert.Equal(expected, actual);
    }
}