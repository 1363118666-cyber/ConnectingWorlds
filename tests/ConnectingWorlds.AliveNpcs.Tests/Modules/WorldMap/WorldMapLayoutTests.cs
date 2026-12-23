using ConnectingWorlds.AliveNpcs.Modules.WorldMap;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldMap;

public sealed class WorldMapLayoutTests
{
    [Fact]
    public void DefaultLayout_HasNoOverlappingMajorRegionsAndFitsViewport()
    {
        WorldMapLayout layout = WorldMapLayout.Calculate(1280, 720);

        Assert.True(layout.Frame.Contains(layout.Toolbar));
        Assert.True(layout.Frame.Contains(layout.LayerBar));
        Assert.True(layout.Frame.Contains(layout.Canvas));
        Assert.True(layout.Frame.Contains(layout.PlaceList));
        Assert.True(layout.Frame.Contains(layout.Details));
        Assert.True(layout.Frame.Contains(layout.StatusBar));
        Assert.False(layout.Toolbar.Intersects(layout.Canvas));
        Assert.False(layout.Toolbar.Intersects(layout.LayerBar));
        Assert.False(layout.LayerBar.Intersects(layout.Canvas));
        Assert.False(layout.Canvas.Intersects(layout.PlaceList));
        Assert.False(layout.PlaceList.Intersects(layout.Details));
        Assert.True(layout.Canvas.Width >= 500);
        Assert.True(layout.Canvas.Height >= 300);
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1366, 768)]
    [InlineData(1600, 900)]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    [InlineData(800, 600)]
    public void SupportedViewportSizes_KeepDetailsAndListControlsInside(int width, int height)
    {
        WorldMapLayout layout = WorldMapLayout.Calculate(width, height);

        Assert.True(layout.Frame.Contains(layout.RenameButton));
        Assert.True(layout.Frame.Contains(layout.LayerBar));
        Assert.True(layout.Frame.Contains(layout.RecolorButton));
        Assert.True(layout.Frame.Contains(layout.DeleteButton));
        Assert.True(layout.Frame.Contains(layout.KnowledgeButton));
        Assert.True(layout.Frame.Contains(layout.Palette));
        Assert.True(layout.PlaceList.Contains(layout.NewPlaceButton));
        Assert.False(layout.Toolbar.Intersects(layout.Canvas));
        Assert.False(layout.Toolbar.Intersects(layout.LayerBar));
        Assert.False(layout.LayerBar.Intersects(layout.Canvas));
        Assert.False(layout.Canvas.Intersects(layout.PlaceList));
        Assert.False(layout.PlaceList.Intersects(layout.Details));
    }
    [Fact]
    public void MinimumReachableLayout_KeepsDetailsControlsInsideTheirRegion()
    {
        WorldMapLayout layout = WorldMapLayout.Calculate(640, 360);

        Assert.True(layout.Frame.Contains(layout.LayerBar));
        Assert.False(layout.Toolbar.Intersects(layout.LayerBar));
        Assert.False(layout.LayerBar.Intersects(layout.Canvas));
        Assert.True(layout.Details.Contains(layout.RenameButton));
        Assert.True(layout.Details.Contains(layout.RecolorButton));
        Assert.True(layout.Details.Contains(layout.DeleteButton));
        Assert.True(layout.Details.Contains(layout.KnowledgeButton));
        Assert.True(layout.Details.Contains(layout.Palette));
        Assert.True(layout.PlaceList.Contains(layout.NewPlaceButton));
        Assert.False(layout.CanShowKnowledgeDialog);
    }

    [Fact]
    public void DefaultLayout_AllowsTheKnowledgeDialog()
    {
        WorldMapLayout layout = WorldMapLayout.Calculate(1280, 720);
        Assert.True(layout.CanShowKnowledgeDialog);
    }
    [Fact]
    public void MinimumLayout_HasUsableEmptyTextAndPaletteDrawingAreas()
    {
        WorldMapLayout layout = WorldMapLayout.Calculate(640, 360);

        Assert.True(layout.PlaceEmptyText.Height >= 15);
        Assert.True(layout.PlaceList.Contains(layout.PlaceEmptyText));
        int paletteCell = WorldMapPaletteGrid.CellSize(layout.Palette);
        Assert.True(paletteCell >= 1);
        Assert.True(WorldMapPaletteGrid.TotalHeight(paletteCell) <= layout.Palette.Height);
    }
    [Fact]
    public void SmallLayout_KeepsEveryRegionPositiveAndInsideViewport()
    {
        WorldMapLayout layout = WorldMapLayout.Calculate(800, 600);

        foreach (WorldMapRect region in new[]
                 {
                     layout.Frame, layout.Toolbar, layout.Canvas, layout.PlaceList,
                     layout.Details, layout.StatusBar, layout.CloseButton
                 })
        {
            Assert.True(region.Width > 0);
            Assert.True(region.Height > 0);
            Assert.True(region.X >= 0);
            Assert.True(region.Y >= 0);
            Assert.True(region.Right <= 800);
            Assert.True(region.Bottom <= 600);
        }

        Assert.False(layout.Toolbar.Intersects(layout.Canvas));
        Assert.False(layout.Toolbar.Intersects(layout.LayerBar));
        Assert.False(layout.LayerBar.Intersects(layout.Canvas));
        Assert.False(layout.Canvas.Intersects(layout.PlaceList));
    }
}