using System;
using ConnectingWorlds.AliveNpcs.Modules.WorldMap;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldMap;

public sealed class WorldMapCameraTests
{
    [Fact]
    public void Fit_MakesFullMapVisibleAndCentered()
    {
        var camera = new WorldMapCamera();
        camera.Fit(new WorldMapScreenRect(100, 100, 1000, 500));

        Assert.Equal(10, camera.CellSize);
        Assert.Equal(280, Math.Round(camera.OffsetX));
        Assert.Equal(110, Math.Round(camera.OffsetY));
        Assert.True(camera.TryScreenToCell(new WorldMapScreenPoint(280, 110), out WorldMapCell topLeft));
        Assert.Equal(new WorldMapCell(0, 0), topLeft);
        Assert.True(camera.TryScreenToCell(new WorldMapScreenPoint(919, 589), out WorldMapCell bottomRight));
        Assert.Equal(new WorldMapCell(63, 47), bottomRight);
    }

    [Fact]
    public void ScreenToCell_RejectsPointsOutsideTheGrid()
    {
        var camera = new WorldMapCamera();
        camera.Fit(new WorldMapScreenRect(0, 0, 640, 480));

        Assert.False(camera.TryScreenToCell(new WorldMapScreenPoint(-1, 0), out _));
        Assert.False(camera.TryScreenToCell(new WorldMapScreenPoint(640, 479), out _));
        Assert.True(camera.TryScreenToCell(new WorldMapScreenPoint(0, 0), out WorldMapCell origin));
        Assert.Equal(new WorldMapCell(0, 0), origin);
    }

    [Fact]
    public void ZoomAt_KeepsTheSameCellUnderTheMouse()
    {
        var camera = new WorldMapCamera();
        camera.Fit(new WorldMapScreenRect(0, 0, 640, 480));
        var anchor = new WorldMapScreenPoint(200, 100);
        Assert.True(camera.TryScreenToCell(anchor, out WorldMapCell before));
        double oldOffsetX = camera.OffsetX;
        double oldOffsetY = camera.OffsetY;

        Assert.True(camera.ZoomAt(anchor, 2));
        Assert.True(camera.TryScreenToCell(anchor, out WorldMapCell after));
        Assert.Equal(before, after);
        Assert.NotEqual(oldOffsetX, camera.OffsetX);
        Assert.NotEqual(oldOffsetY, camera.OffsetY);
    }

    [Fact]
    public void PanAndZoom_ClampToSafeCellSizes()
    {
        var camera = new WorldMapCamera();
        camera.Fit(new WorldMapScreenRect(0, 0, 1280, 720));
        double beforeX = camera.OffsetX;
        double beforeY = camera.OffsetY;
        camera.Pan(-25, -13);
        Assert.Equal(-25, Math.Round(camera.OffsetX - beforeX));
        Assert.Equal(-13, Math.Round(camera.OffsetY - beforeY));

        for (int i = 0; i < 100; i++)
            camera.ZoomIn();
        Assert.Equal(24, camera.CellSize);

        for (int i = 0; i < 100; i++)
            camera.ZoomOut();
        Assert.Equal(4, camera.CellSize);
        Assert.True(camera.CellSize > 0);
    }
}