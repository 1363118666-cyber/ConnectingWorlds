using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvHeroLayoutTests
{
    [Fact]
    public void Fit_PreservesSourceAspectAndCentersInsideAvailableWidth()
    {
        TvHeroRect rect = TvHeroLayout.Fit(
            left: 100,
            top: 50,
            availableWidth: 1000,
            sourceWidth: 1774,
            sourceHeight: 887,
            maxHeight: 300);

        Assert.Equal(300, rect.X);
        Assert.Equal(50, rect.Y);
        Assert.Equal(600, rect.Width);
        Assert.Equal(300, rect.Height);
    }

    [Fact]
    public void Fit_ShrinksWidthWhenAvailableWidthIsTheLimit()
    {
        TvHeroRect rect = TvHeroLayout.Fit(
            left: 100,
            top: 50,
            availableWidth: 400,
            sourceWidth: 1774,
            sourceHeight: 887,
            maxHeight: 300);

        Assert.Equal(100, rect.X);
        Assert.Equal(50, rect.Y);
        Assert.Equal(400, rect.Width);
        Assert.Equal(200, rect.Height);
    }
}
