using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>A player-bound place: painted tiles (or legacy rectangles) on one real map plus linked knowledge IDs.</summary>
public sealed class WorldPlaceBinding
{
    public string PlaceId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string LocationUniqueName { get; set; } = "";
    public string LocationDisplayName { get; set; } = "";
    public string ColorId { get; set; } = WorldPlaceColors.DefaultId;
    public List<PlaceTileArea> Areas { get; set; } = new();
    public List<PlaceTileCoordinate> Tiles { get; set; } = new();
    public List<string> KnowledgeEntryIds { get; set; } = new();
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;

    public bool Contains(string? locationUniqueName, int tileX, int tileY)
    {
        if (!string.Equals(LocationUniqueName, (locationUniqueName ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
            return false;
        return Areas.Any(area => area.Contains(tileX, tileY))
            || Tiles.Any(tile => tile.X == tileX && tile.Y == tileY);
    }

    public bool Intersects(PlaceTileArea area) =>
        area.IsValid && (Areas.Any(existing => existing.Intersects(area))
            || Tiles.Any(tile => area.Contains(tile)));

    public bool Intersects(IEnumerable<PlaceTileCoordinate> tiles)
    {
        HashSet<PlaceTileCoordinate> candidate = (tiles ?? Enumerable.Empty<PlaceTileCoordinate>())
            .Where(tile => tile.IsValid)
            .ToHashSet();
        return candidate.Count > 0
            && (Tiles.Any(candidate.Contains)
                || Areas.Any(area => candidate.Any(area.Contains)));
    }

    public bool Intersects(WorldPlaceBinding other) =>
        other is not null
        && (Tiles.Any(tile => other.Tiles.Contains(tile)
                || other.Areas.Any(area => area.Contains(tile)))
            || Areas.Any(area => other.Areas.Any(area.Intersects)
                || other.Tiles.Any(area.Contains)));

    public IEnumerable<PlaceTileCoordinate> EnumerateTiles()
    {
        var seen = new HashSet<PlaceTileCoordinate>();
        foreach (PlaceTileCoordinate tile in Tiles)
        {
            if (tile.IsValid && seen.Add(tile))
                yield return tile;
        }
        foreach (PlaceTileArea area in Areas.Where(area => area.IsValid))
        {
            for (int y = area.Y; y < area.Bottom; y++)
            for (int x = area.X; x < area.Right; x++)
            {
                var tile = new PlaceTileCoordinate(x, y);
                if (seen.Add(tile))
                    yield return tile;
            }
        }
    }

    public void Normalize()
    {
        PlaceId = (PlaceId ?? "").Trim();
        DisplayName = (DisplayName ?? "").Trim();
        LocationUniqueName = (LocationUniqueName ?? "").Trim();
        LocationDisplayName = (LocationDisplayName ?? "").Trim();
        ColorId = WorldPlaceColors.Normalize(ColorId);
        Areas = (Areas ?? new List<PlaceTileArea>()).Where(area => area.IsValid).Distinct().ToList();
        Tiles = (Tiles ?? new List<PlaceTileCoordinate>())
            .Where(tile => tile.IsValid)
            .Distinct()
            .ToList();
        KnowledgeEntryIds = (KnowledgeEntryIds ?? new List<string>())
            .Select(id => (id ?? "").Trim())
            .Where(id => id.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (CreatedUtc == default)
            CreatedUtc = DateTime.UtcNow;
        if (UpdatedUtc == default)
            UpdatedUtc = CreatedUtc;
    }
}
