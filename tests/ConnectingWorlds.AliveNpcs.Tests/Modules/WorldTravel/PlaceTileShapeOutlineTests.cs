using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class PlaceTileShapeOutlineTests
{
    [Fact]
    public void AdjacentTilesExposeOnlyTheirOuterEdges()
    {
        PlaceTileBoundaryEdge[] edges = PlaceTileShapeOutline.Edges(new[]
        {
            new PlaceTileCoordinate(1, 1),
            new PlaceTileCoordinate(2, 1)
        }).ToArray();

        Assert.Equal(6, edges.Length);
        Assert.DoesNotContain(edges, edge =>
            edge.Tile == new PlaceTileCoordinate(1, 1)
            && edge.Side == PlaceTileSide.Right);
        Assert.DoesNotContain(edges, edge =>
            edge.Tile == new PlaceTileCoordinate(2, 1)
            && edge.Side == PlaceTileSide.Left);
        Assert.Contains(edges, edge =>
            edge.Tile == new PlaceTileCoordinate(1, 1)
            && edge.Side == PlaceTileSide.Left);
        Assert.Contains(edges, edge =>
            edge.Tile == new PlaceTileCoordinate(2, 1)
            && edge.Side == PlaceTileSide.Right);
    }

    [Fact]
    public void ARingKeepsItsOutsideAndInsideBoundariesWithoutInternalGridLines()
    {
        var ring = new[]
        {
            new PlaceTileCoordinate(1, 1), new PlaceTileCoordinate(2, 1), new PlaceTileCoordinate(3, 1),
            new PlaceTileCoordinate(1, 2), new PlaceTileCoordinate(3, 2),
            new PlaceTileCoordinate(1, 3), new PlaceTileCoordinate(2, 3), new PlaceTileCoordinate(3, 3)
        };

        PlaceTileBoundaryEdge[] edges = PlaceTileShapeOutline.Edges(ring).ToArray();

        Assert.Equal(16, edges.Length);
        Assert.DoesNotContain(edges, edge =>
            edge.Tile == new PlaceTileCoordinate(1, 1)
            && edge.Side == PlaceTileSide.Right);
        Assert.Contains(edges, edge =>
            edge.Tile == new PlaceTileCoordinate(1, 2)
            && edge.Side == PlaceTileSide.Right);
        Assert.Contains(edges, edge =>
            edge.Tile == new PlaceTileCoordinate(3, 2)
            && edge.Side == PlaceTileSide.Left);
    }

    [Fact]
    public void DuplicateAndInvalidTilesDoNotCreateDuplicateEdges()
    {
        PlaceTileBoundaryEdge[] edges = PlaceTileShapeOutline.Edges(new[]
        {
            new PlaceTileCoordinate(1, 1),
            new PlaceTileCoordinate(1, 1),
            new PlaceTileCoordinate(-1, 2)
        }).ToArray();

        Assert.Equal(4, edges.Length);
        Assert.Equal(4, edges.Distinct().Count());
    }
}