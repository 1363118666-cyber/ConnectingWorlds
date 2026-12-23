using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>Paints arbitrary tile sets while retaining the legacy two-click rectangle API.</summary>
public sealed class PlaceTileSelectionSession
{
    private string locationUniqueName = "";
    private string editingPlaceId = "";
    private PlaceTileCoordinate? anchor;
    private PlaceTileCoordinate? hover;
    private PlaceTileCoordinate? strokeEnd;
    private bool strokeErases;
    private bool strokeActive;
    private PlaceTileCoordinate? rectangleAnchor;
    private PlaceTileArea? rectanglePreview;
    private bool rectangleErases;
    private bool rectangleActive;
    private bool tilesDirty;
    private readonly HashSet<PlaceTileCoordinate> tiles = new();
    private PlaceTileCoordinate[] tileSnapshot = System.Array.Empty<PlaceTileCoordinate>();

    public bool IsActive => locationUniqueName.Length > 0;
    public bool HasAnchor => anchor.HasValue;
    public string LocationUniqueName => locationUniqueName;
    public string EditingPlaceId => editingPlaceId;
    public bool IsEditingExisting => editingPlaceId.Length > 0;
    public PlaceTileCoordinate? Anchor => anchor;
    public bool IsRectangleStroke => rectangleActive;
    public bool RectangleErases => rectangleActive && rectangleErases;
    public PlaceTileArea? RectanglePreview => rectangleActive ? rectanglePreview : null;
    public int TileCount => this.tiles.Count;
    public IReadOnlyList<PlaceTileCoordinate> Tiles
    {
        get
        {
            if (this.tilesDirty)
            {
                this.tileSnapshot = this.tiles.OrderBy(tile => tile.Y).ThenBy(tile => tile.X).ToArray();
                this.tilesDirty = false;
            }
            return this.tileSnapshot;
        }
    }
    public PlaceTileArea? Preview => anchor.HasValue && hover.HasValue
        ? PlaceTileArea.FromCorners(anchor.Value.X, anchor.Value.Y, hover.Value.X, hover.Value.Y)
        : null;

    public void Begin(
        string? location,
        IEnumerable<PlaceTileCoordinate>? initialTiles = null,
        string? editingExistingPlaceId = null)
    {
        locationUniqueName = (location ?? "").Replace("\r", "").Replace("\n", "").Trim();
        editingPlaceId = (editingExistingPlaceId ?? "").Trim();
        anchor = null;
        hover = null;
        strokeEnd = null;
        strokeActive = false;
        rectangleAnchor = null;
        rectanglePreview = null;
        rectangleErases = false;
        rectangleActive = false;
        tiles.Clear();
        foreach (PlaceTileCoordinate tile in initialTiles ?? Enumerable.Empty<PlaceTileCoordinate>())
        {
            if (tile.IsValid)
                tiles.Add(tile);
        }
        tilesDirty = true;
    }

    public void BeginStroke(PlaceTileCoordinate tile, bool erase)
    {
        if (!IsActive || !tile.IsValid)
            return;
        ClearRectangle();
        strokeActive = true;
        strokeErases = erase;
        strokeEnd = tile;
        ApplyLine(tile, tile);
    }

    /// <summary>Starts a deferred rectangle stroke. Its tiles are committed together by EndStroke.</summary>
    public void BeginRectangle(PlaceTileCoordinate tile, bool erase)
    {
        if (!IsActive || !tile.IsValid)
            return;
        strokeActive = false;
        strokeEnd = null;
        rectangleActive = true;
        rectangleAnchor = tile;
        rectangleErases = erase;
        rectanglePreview = new PlaceTileArea(tile.X, tile.Y, 1, 1);
    }

    public void ContinueStroke(PlaceTileCoordinate tile)
    {
        if (!IsActive || !tile.IsValid)
            return;
        if (rectangleActive && rectangleAnchor.HasValue)
        {
            rectanglePreview = PlaceTileArea.FromCorners(
                rectangleAnchor.Value.X,
                rectangleAnchor.Value.Y,
                tile.X,
                tile.Y);
            return;
        }
        if (!strokeActive || !strokeEnd.HasValue)
            return;
        ApplyLine(strokeEnd.Value, tile);
        strokeEnd = tile;
    }

    public void EndStroke()
    {
        if (rectangleActive && rectanglePreview.HasValue)
            ApplyArea(rectanglePreview.Value, rectangleErases);
        ClearRectangle();
        strokeActive = false;
        strokeEnd = null;
    }

    public void Hover(PlaceTileCoordinate tile)
    {
        if (IsActive)
            hover = tile;
    }

    public bool TryClick(PlaceTileCoordinate tile, out PlaceTileArea? completed)
    {
        completed = null;
        if (!IsActive)
            return false;
        if (!anchor.HasValue)
        {
            anchor = tile;
            hover = tile;
            return true;
        }

        completed = PlaceTileArea.FromCorners(anchor.Value.X, anchor.Value.Y, tile.X, tile.Y);
        anchor = null;
        hover = null;
        return true;
    }

    public void Finish()
    {
        locationUniqueName = "";
        editingPlaceId = "";
        anchor = null;
        hover = null;
        strokeEnd = null;
        strokeActive = false;
        ClearRectangle();
        tiles.Clear();
        tilesDirty = true;
    }

    private void ApplyArea(PlaceTileArea area, bool erase)
    {
        if (!area.IsValid)
            return;
        for (int y = area.Y; y < area.Bottom; y++)
        for (int x = area.X; x < area.Right; x++)
            ApplyTile(new PlaceTileCoordinate(x, y), erase);
    }

    private void ApplyLine(PlaceTileCoordinate from, PlaceTileCoordinate to)
    {
        foreach (PlaceTileCoordinate tile in PlaceTileLine.Between(from, to))
            ApplyTile(tile, strokeErases);
    }

    private void ApplyTile(PlaceTileCoordinate tile, bool erase)
    {
        if (!tile.IsValid)
            return;
        if (erase)
        {
            if (tiles.Remove(tile))
                tilesDirty = true;
        }
        else if (tiles.Add(tile))
        {
            tilesDirty = true;
        }
    }

    private void ClearRectangle()
    {
        rectangleAnchor = null;
        rectanglePreview = null;
        rectangleErases = false;
        rectangleActive = false;
    }
}
