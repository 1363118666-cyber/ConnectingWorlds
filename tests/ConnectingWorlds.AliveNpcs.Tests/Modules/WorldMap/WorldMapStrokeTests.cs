using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldMap;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldMap;

public sealed class WorldMapStrokeTests
{
    [Fact]
    public void Interpolate_IncludesEveryCellAcrossFastHorizontalDrag()
    {
        WorldMapCell[] cells = WorldMapStroke.Interpolate(new WorldMapCell(1, 4), new WorldMapCell(6, 4)).ToArray();

        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, cells.Select(cell => cell.X));
        Assert.All(cells, cell => Assert.Equal(4, cell.Y));
    }

    [Fact]
    public void Interpolate_HandlesDiagonalAndReverseDragsWithoutGaps()
    {
        WorldMapCell[] cells = WorldMapStroke.Interpolate(new WorldMapCell(0, 0), new WorldMapCell(3, 3)).ToArray();
        Assert.Equal(4, cells.Length);
        Assert.Equal(new WorldMapCell(3, 3), cells[^1]);

        WorldMapCell[] reverse = WorldMapStroke.Interpolate(new WorldMapCell(3, 3), new WorldMapCell(0, 0)).ToArray();
        Assert.Equal(new WorldMapCell(0, 0), reverse[^1]);
    }
}