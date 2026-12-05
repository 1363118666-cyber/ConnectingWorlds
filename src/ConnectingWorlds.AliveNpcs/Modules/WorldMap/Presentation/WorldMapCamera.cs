using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public readonly record struct WorldMapScreenPoint(int X, int Y);

public readonly record struct WorldMapScreenRect(int X, int Y, int Width, int Height)
{
    public int Right => this.X + this.Width;
    public int Bottom => this.Y + this.Height;
}

public sealed class WorldMapCamera
{
    public const int MinCellSize = 4;
    public const int MaxCellSize = 24;

    public int CellSize { get; private set; } = 10;
    public double OffsetX { get; private set; }
    public double OffsetY { get; private set; }

    public void Fit(WorldMapScreenRect viewport)
    {
        int width = Math.Max(1, viewport.Width);
        int height = Math.Max(1, viewport.Height);
        int fit = Math.Min(width / WorldMapDocument.DefaultWidth, height / WorldMapDocument.DefaultHeight);
        this.CellSize = Math.Clamp(fit, MinCellSize, MaxCellSize);
        this.OffsetX = viewport.X + (width - this.CellSize * WorldMapDocument.DefaultWidth) / 2.0;
        this.OffsetY = viewport.Y + (height - this.CellSize * WorldMapDocument.DefaultHeight) / 2.0;
    }

    public bool TryScreenToCell(WorldMapScreenPoint screen, out WorldMapCell cell)
    {
        cell = default;
        if (this.CellSize <= 0) return false;
        int x = (int)Math.Floor((screen.X - this.OffsetX) / this.CellSize);
        int y = (int)Math.Floor((screen.Y - this.OffsetY) / this.CellSize);
        if (x < 0 || y < 0 || x >= WorldMapDocument.DefaultWidth || y >= WorldMapDocument.DefaultHeight)
            return false;
        cell = new WorldMapCell(x, y);
        return true;
    }

    public WorldMapScreenPoint CellOrigin(WorldMapCell cell) => new(
        (int)Math.Round(this.OffsetX + cell.X * this.CellSize),
        (int)Math.Round(this.OffsetY + cell.Y * this.CellSize));

    public bool ZoomAt(WorldMapScreenPoint anchor, int deltaCellSize)
    {
        if (deltaCellSize == 0) return false;
        int oldSize = this.CellSize;
        int next = Math.Clamp(oldSize + deltaCellSize, MinCellSize, MaxCellSize);
        if (next == oldSize) return false;
        double cellX = (anchor.X - this.OffsetX) / oldSize;
        double cellY = (anchor.Y - this.OffsetY) / oldSize;
        this.CellSize = next;
        this.OffsetX = anchor.X - cellX * next;
        this.OffsetY = anchor.Y - cellY * next;
        return true;
    }

    public bool ZoomIn() => this.ZoomAt(new WorldMapScreenPoint(0, 0), 1);
    public bool ZoomOut() => this.ZoomAt(new WorldMapScreenPoint(0, 0), -1);

    public void Pan(double deltaX, double deltaY)
    {
        this.OffsetX += deltaX;
        this.OffsetY += deltaY;
    }
}