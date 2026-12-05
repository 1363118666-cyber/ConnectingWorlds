using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class PriceMathTests
{
    [Theory]
    [InlineData(100, 1.5, 150)]
    [InlineData(101, 1.5, 152)]
    [InlineData(1, 0.4, 1)]
    [InlineData(0, 2.0, 0)]
    [InlineData(100, 1.0, 100)]
    public void Apply_RoundsAndProtectsPositivePrices(int original, double multiplier, int expected)
    {
        Assert.Equal(expected, PriceMath.Apply(original, multiplier));
    }
}