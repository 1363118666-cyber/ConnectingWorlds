using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public readonly record struct PlaceTileCoordinate(int X, int Y)
{
    public bool IsValid => X >= 0 && Y >= 0;
}

public static class PlaceTileLine
{
    public static IEnumerable<PlaceTileCoordinate> Between(PlaceTileCoordinate from, PlaceTileCoordinate to)
    {
        int x = from.X;
        int y = from.Y;
        int dx = System.Math.Abs(to.X - from.X);
        int sx = from.X < to.X ? 1 : -1;
        int dy = -System.Math.Abs(to.Y - from.Y);
        int sy = from.Y < to.Y ? 1 : -1;
        int error = dx + dy;
        while (true)
        {
            yield return new PlaceTileCoordinate(x, y);
            if (x == to.X && y == to.Y)
                yield break;

            int doubled = error * 2;
            if (doubled >= dy)
            {
                error += dy;
                x += sx;
            }
            if (doubled <= dx)
            {
                error += dx;
                y += sy;
            }
        }
    }
}

/// <summary>Inclusive rectangle of map tiles. X/Y and width/height are stored after corner normalization.</summary>
public readonly record struct PlaceTileArea(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool IsValid => X >= 0 && Y >= 0 && Width > 0 && Height > 0;
    public bool Contains(int x, int y) => IsValid && x >= X && y >= Y && x < Right && y < Bottom;
    public bool Contains(PlaceTileCoordinate tile) => this.Contains(tile.X, tile.Y);
    public bool Intersects(PlaceTileArea other) => IsValid && other.IsValid && X < other.Right && Right > other.X && Y < other.Bottom && Bottom > other.Y;

    public static PlaceTileArea FromCorners(int x1, int y1, int x2, int y2)
    {
        int left = Math.Min(x1, x2);
        int top = Math.Min(y1, y2);
        return new PlaceTileArea(left, top, Math.Abs(x2 - x1) + 1, Math.Abs(y2 - y1) + 1);
    }
}