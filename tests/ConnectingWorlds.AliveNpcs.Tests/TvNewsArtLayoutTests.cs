using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvNewsArtLayoutTests
{
    [Fact]
    public void FitHeader_PreservesAspectAndCentersInsideHero()
    {
        TvNewsRect header = TvNewsArtLayout.FitHeader(
            left: 100,
            top: 50,
            availableWidth: 600,
            sourceWidth: 2056,
            sourceHeight: 465);

        Assert.Equal(new TvNewsRect(240, 56, 320, 72), header);
    }

    [Fact]
    public void FitHeader_KeepsSmallHeroBannerInsideAvailableWidth()
    {
        TvNewsRect header = TvNewsArtLayout.FitHeader(
            left: 20,
            top: 30,
            availableWidth: 280,
            sourceWidth: 2056,
            sourceHeight: 465);

        Assert.Equal(151, header.Width);
        Assert.Equal(34, header.Height);
        Assert.True(header.X >= 20);
        Assert.True(header.X + header.Width <= 300);
        Assert.True(header.Y >= 30);
        Assert.True(header.Y + header.Height <= 170);
    }

    [Fact]
    public void TitleBounds_StayInsideBannerParchment()
    {
        TvNewsRect header = new(240, 56, 320, 72);

        TvNewsRect title = TvNewsArtLayout.GetTitleBounds(header);

        Assert.Equal(new TvNewsRect(291, 75, 218, 25), title);
    }

    [Fact]
    public void HeroTop_StartsBelowHeaderWithGap()
    {
        TvNewsRect header = new(240, 56, 320, 72);

        int heroTop = TvNewsArtLayout.GetHeroTopAfterHeader(header, gap: 8);

        Assert.Equal(136, heroTop);
        Assert.True(heroTop >= header.Y + header.Height);
    }

    [Fact]
    public void BackgroundBounds_CoversEntirePanelUnderFrameTransparency()
    {
        TvNewsRect panel = new(80, 20, 1120, 680);

        TvNewsRect background = TvNewsArtLayout.GetFrameBackgroundBounds(panel);

        Assert.Equal(panel, background);
    }
}
