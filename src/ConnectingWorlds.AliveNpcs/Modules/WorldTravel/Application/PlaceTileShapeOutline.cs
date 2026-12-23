using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public enum PlaceTileSide
{
    Top = 0,
    Right = 1,
    Bottom = 2,
    Left = 3
}

public readonly record struct PlaceTileBoundaryEdge(PlaceTileCoordinate Tile, PlaceTileSide Side);

/// <summary>Finds the outside and hole edges of an arbitrary set of painted tiles.</summary>
public static class PlaceTileShapeOutline
{
    public static IReadOnlyList<PlaceTileBoundaryEdge> Edges(IEnumerable<PlaceTileCoordinate>? tiles)
    {
        HashSet<PlaceTileCoordinate> set = (tiles ?? Enumerable.Empty<PlaceTileCoordinate>())
            .Where(tile => tile.IsValid)
            .ToHashSet();
        var edges = new List<PlaceTileBoundaryEdge>(set.Count * 4);
        foreach (PlaceTileCoordinate tile in set.OrderBy(item => item.Y).ThenBy(item => item.X))
        {
            if (!set.Contains(new PlaceTileCoordinate(tile.X, tile.Y - 1)))
                edges.Add(new PlaceTileBoundaryEdge(tile, PlaceTileSide.Top));
            if (!set.Contains(new PlaceTileCoordinate(tile.X + 1, tile.Y)))
                edges.Add(new PlaceTileBoundaryEdge(tile, PlaceTileSide.Right));
            if (!set.Contains(new PlaceTileCoordinate(tile.X, tile.Y + 1)))
                edges.Add(new PlaceTileBoundaryEdge(tile, PlaceTileSide.Bottom));
            if (!set.Contains(new PlaceTileCoordinate(tile.X - 1, tile.Y)))
                edges.Add(new PlaceTileBoundaryEdge(tile, PlaceTileSide.Left));
        }
        return edges;
    }
}