using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvImportanceMathTests
{
    [Fact]
    public void Roll_UsesCustomWeights()
    {
        Assert.Equal(3, TvImportanceMath.Roll(0, 100, 0, new FixedRandom(0)));
        Assert.Equal(4, TvImportanceMath.Roll(0, 0, 100, new FixedRandom(0)));
        Assert.Equal(1, TvImportanceMath.Roll(100, 0, 0, new FixedRandom(0)));
    }

    [Fact]
    public void Roll_FallsBackWhenWeightsAreZero()
    {
        int value = TvImportanceMath.Roll(0, 0, 0, new FixedRandom(0));
        Assert.InRange(value, 1, 5);
    }

    private sealed class FixedRandom : Random
    {
        private readonly int Value;
        public FixedRandom(int value) => this.Value = value;
        public override int Next(int maxValue) => Math.Clamp(this.Value, 0, Math.Max(0, maxValue - 1));
        public override int Next(int minValue, int maxValue) => Math.Clamp(this.Value, minValue, Math.Max(minValue, maxValue - 1));
    }
}