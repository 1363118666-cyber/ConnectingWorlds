using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public static class WorldMapStroke
{
    public static IReadOnlyList<WorldMapCell> Interpolate(WorldMapCell from, WorldMapCell to)
    {
        var cells = new List<WorldMapCell>();
        int x = from.X;
        int y = from.Y;
        int dx = Math.Abs(to.X - from.X);
        int dy = Math.Abs(to.Y - from.Y);
        int sx = from.X < to.X ? 1 : -1;
        int sy = from.Y < to.Y ? 1 : -1;
        int error = dx - dy;

        while (true)
        {
            cells.Add(new WorldMapCell(x, y));
            if (x == to.X && y == to.Y) break;
            int twice = error * 2;
            if (twice > -dy) { error -= dy; x += sx; }
            if (twice < dx) { error += dx; y += sy; }
        }
        return cells;
    }

    public static IReadOnlyList<WorldMapCell> Rectangle(WorldMapCell from, WorldMapCell to)
    {
        int minX = Math.Min(from.X, to.X);
        int maxX = Math.Max(from.X, to.X);
        int minY = Math.Min(from.Y, to.Y);
        int maxY = Math.Max(from.Y, to.Y);
        var cells = new List<WorldMapCell>((maxX - minX + 1) * (maxY - minY + 1));
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
                cells.Add(new WorldMapCell(x, y));
        }
        return cells;
    }
}