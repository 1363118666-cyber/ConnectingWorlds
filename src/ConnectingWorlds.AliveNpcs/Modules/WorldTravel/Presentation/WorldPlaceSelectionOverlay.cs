using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>Draws selection feedback over real map tiles. It never edits map tiles, collision or pathfinding.</summary>
internal static class WorldPlaceSelectionOverlay
{
    private static readonly Color SelectionFill = new Color(245, 190, 72) * 0.38f;
    private static readonly Color SelectionBorder = new Color(126, 74, 20);
    private static readonly Color EraseFill = new Color(214, 84, 68) * 0.34f;
    private static readonly Color EraseBorder = new Color(132, 42, 36);

    public static void Draw(SpriteBatch b, WorldTravelModule module, bool drawStoredAreas = true)
    {
        if (!Context.IsWorldReady || Game1.currentLocation is null)
            return;

        string location = Game1.currentLocation.NameOrUniqueName;
        if (drawStoredAreas)
        {
            foreach (WorldPlaceBinding binding in module.PlaceBindings)
            {
                if (!string.Equals(binding.LocationUniqueName, location, System.StringComparison.OrdinalIgnoreCase))
                    continue;
                Color color = ToColor(WorldPlaceColors.Get(binding.ColorId).Rgb);
                DrawShape(
                    b,
                    binding.EnumerateTiles(),
                    color * 0.16f,
                    color * 0.78f,
                    1);
            }
        }

        if (!module.IsPlaceSelectionActive)
            return;
        if (!string.Equals(module.PlaceSelectionLocation, location, System.StringComparison.OrdinalIgnoreCase))
            return;
        DrawShape(b, module.PlaceSelectionTiles, SelectionFill, SelectionBorder, 2);
        if (module.PlaceSelectionRectanglePreview.HasValue)
        {
            PlaceTileArea preview = module.PlaceSelectionRectanglePreview.Value;
            bool erasing = module.PlaceSelectionRectangleErases;
            DrawShape(
                b,
                Enumerate(preview),
                erasing ? EraseFill : SelectionFill,
                erasing ? EraseBorder : SelectionBorder,
                2);
        }
        DrawHint(b, module.PlaceSelectionHint);
    }

    public static Rectangle ScreenBounds(PlaceTileArea area, Vector2 origin, int tileSize) =>
        new((int)origin.X, (int)origin.Y, area.Width * tileSize, area.Height * tileSize);

    private static void DrawShape(
        SpriteBatch b,
        IEnumerable<PlaceTileCoordinate>? source,
        Color fill,
        Color border,
        int borderWidth)
    {
        PlaceTileCoordinate[] tiles = (source ?? Enumerable.Empty<PlaceTileCoordinate>())
            .Where(tile => tile.IsValid)
            .Distinct()
            .ToArray();
        if (tiles.Length == 0)
            return;

        foreach (PlaceTileCoordinate tile in tiles)
            DrawTileFill(b, tile, fill);
        foreach (PlaceTileBoundaryEdge edge in PlaceTileShapeOutline.Edges(tiles))
            DrawBoundaryEdge(b, edge, border, borderWidth);
    }

    private static void DrawTileFill(SpriteBatch b, PlaceTileCoordinate tile, Color fill)
    {
        Rectangle screen = TileBounds(tile);
        b.Draw(Game1.staminaRect, screen, fill);
    }

    private static void DrawBoundaryEdge(
        SpriteBatch b,
        PlaceTileBoundaryEdge edge,
        Color border,
        int borderWidth)
    {
        Rectangle screen = TileBounds(edge.Tile);
        Rectangle line = edge.Side switch
        {
            PlaceTileSide.Top => new Rectangle(screen.X, screen.Y, screen.Width, borderWidth),
            PlaceTileSide.Right => new Rectangle(screen.Right - borderWidth, screen.Y, borderWidth, screen.Height),
            PlaceTileSide.Bottom => new Rectangle(screen.X, screen.Bottom - borderWidth, screen.Width, borderWidth),
            _ => new Rectangle(screen.X, screen.Y, borderWidth, screen.Height)
        };
        b.Draw(Game1.staminaRect, line, border);
    }

    private static Rectangle TileBounds(PlaceTileCoordinate tile)
    {
        Vector2 origin = Game1.GlobalToLocal(
            Game1.viewport,
            new Vector2(tile.X * Game1.tileSize, tile.Y * Game1.tileSize));
        return new Rectangle(
            (int)origin.X,
            (int)origin.Y,
            Game1.tileSize,
            Game1.tileSize);
    }

    private static IEnumerable<PlaceTileCoordinate> Enumerate(PlaceTileArea area)
    {
        if (!area.IsValid)
            yield break;
        for (int y = area.Y; y < area.Bottom; y++)
        for (int x = area.X; x < area.Right; x++)
            yield return new PlaceTileCoordinate(x, y);
    }

    private static Color ToColor(uint rgb) => new(
        (byte)((rgb >> 16) & 0xFF),
        (byte)((rgb >> 8) & 0xFF),
        (byte)(rgb & 0xFF));

    private static void DrawHint(SpriteBatch b, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;
        const float scale = 0.78f;
        int maxTextWidth = System.Math.Max(1, Game1.uiViewport.Width - 48);
        if (Game1.smallFont.MeasureString(text).X * scale > maxTextWidth)
        {
            for (int length = text.Length - 1; length > 0; length--)
            {
                string candidate = text[..length].TrimEnd() + "...";
                if (Game1.smallFont.MeasureString(candidate).X * scale <= maxTextWidth)
                {
                    text = candidate;
                    break;
                }
            }
        }
        Vector2 size = Game1.smallFont.MeasureString(text) * scale;
        int width = System.Math.Min(Game1.uiViewport.Width - 24, (int)size.X + 24);
        int x = (Game1.uiViewport.Width - width) / 2;
        int y = 14;
        var box = new Rectangle(x, y, width, (int)size.Y + 16);
        b.Draw(Game1.staminaRect, box, new Color(250, 241, 218) * 0.94f);
        b.Draw(Game1.staminaRect, new Rectangle(box.X, box.Y, box.Width, 1), new Color(153, 112, 63));
        b.Draw(Game1.staminaRect, new Rectangle(box.X, box.Bottom - 1, box.Width, 1), new Color(153, 112, 63));
        b.DrawString(
            Game1.smallFont,
            text,
            new Vector2(box.X + 12, box.Y + 7),
            new Color(63, 43, 29),
            0f,
            Vector2.Zero,
            scale,
            SpriteEffects.None,
            1f);
    }
}