using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public readonly record struct WorldMapRect(int X, int Y, int Width, int Height)
{
    public int Right => this.X + this.Width;
    public int Bottom => this.Y + this.Height;

    public bool Contains(WorldMapRect other) =>
        other.X >= this.X && other.Y >= this.Y && other.Right <= this.Right && other.Bottom <= this.Bottom;

    public bool Contains(int x, int y) => x >= this.X && y >= this.Y && x < this.Right && y < this.Bottom;

    public bool Intersects(WorldMapRect other) =>
        this.X < other.Right && this.Right > other.X && this.Y < other.Bottom && this.Bottom > other.Y;
}

public sealed class WorldMapLayout
{
    public WorldMapRect Frame { get; init; } = new();
    public WorldMapRect Header { get; init; } = new();
    public WorldMapRect CloseButton { get; init; } = new();
    public WorldMapRect Toolbar { get; init; } = new();
    public WorldMapRect LayerBar { get; init; } = new();
    public WorldMapRect Canvas { get; init; } = new();
    public WorldMapRect PlaceList { get; init; } = new();
    public WorldMapRect Details { get; init; } = new();
    public WorldMapRect StatusBar { get; init; } = new();
    public WorldMapRect NewPlaceButton { get; init; } = new();
    public WorldMapRect RenameButton { get; init; } = new();
    public WorldMapRect RecolorButton { get; init; } = new();
    public WorldMapRect DeleteButton { get; init; } = new();
    public WorldMapRect KnowledgeButton { get; init; } = new();
    public WorldMapRect Palette { get; init; } = new();
    public WorldMapRect PlaceEmptyText { get; init; } = new();
    public bool CanShowKnowledgeDialog { get; init; }

    public static WorldMapLayout Calculate(int viewportWidth, int viewportHeight)
    {
        int width = Math.Max(320, viewportWidth);
        int height = Math.Max(240, viewportHeight);
        int margin = width >= 1000 ? 24 : 8;
        int frameWidth = Math.Max(1, Math.Min(width - margin * 2, 1280));
        int frameHeight = Math.Max(1, Math.Min(height - margin * 2, 720));
        int frameX = margin + Math.Max(0, (width - margin * 2 - frameWidth) / 2);
        int frameY = margin + Math.Max(0, (height - margin * 2 - frameHeight) / 2);
        var frame = new WorldMapRect(frameX, frameY, frameWidth, frameHeight);

        int headerHeight = Math.Clamp(frame.Height / 12, 38, 54);
        int statusHeight = Math.Clamp(frame.Height / 18, 24, 34);
        var header = new WorldMapRect(frame.X, frame.Y, frame.Width, headerHeight);
        var status = new WorldMapRect(frame.X, frame.Bottom - statusHeight, frame.Width, statusHeight);
        int bodyTop = header.Bottom;
        int bodyHeight = Math.Max(1, status.Y - bodyTop);

        int toolbarWidth = Math.Clamp(frame.Width / 18, 54, 72);
        int placeWidth = Math.Clamp(frame.Width / 5, 210, 286);
        int gap = frame.Width >= 900 ? 8 : 4;
        int canvasWidth = Math.Max(1, frame.Width - toolbarWidth - placeWidth - gap * 2);
        var toolbar = new WorldMapRect(frame.X, bodyTop, toolbarWidth, bodyHeight);
        int layerBarHeight = Math.Clamp(bodyHeight / 14, 26, 36);
        int layerGap = frame.Width >= 900 ? 6 : 4;
        int canvasX = toolbar.Right + gap;
        var layerBar = new WorldMapRect(canvasX, bodyTop, canvasWidth, layerBarHeight);
        var canvas = new WorldMapRect(
            canvasX,
            layerBar.Bottom + layerGap,
            canvasWidth,
            Math.Max(1, bodyHeight - layerBarHeight - layerGap));
        int rightX = canvas.Right + gap;
        int rightWidth = Math.Max(1, frame.Right - rightX);
        int detailsHeight = Math.Clamp((int)(bodyHeight * 0.35), 172, 240);
        detailsHeight = Math.Min(detailsHeight, Math.Max(1, bodyHeight - gap - 60));
        int listHeight = Math.Max(1, bodyHeight - gap - detailsHeight);
        var list = new WorldMapRect(rightX, bodyTop, rightWidth, listHeight);
        detailsHeight = Math.Max(1, bodyHeight - listHeight - gap);
        var details = new WorldMapRect(rightX, list.Bottom + gap, rightWidth, detailsHeight);

        int closeSize = Math.Max(24, Math.Min(headerHeight - 10, 34));
        var close = new WorldMapRect(header.Right - closeSize - 8, header.Y + (header.Height - closeSize) / 2, closeSize, closeSize);
        var newButton = new WorldMapRect(list.X + 8, list.Bottom - 38, Math.Max(1, list.Width - 16), 30);
        var emptyText = new WorldMapRect(
            list.X + 10, list.Y + 38, Math.Max(1, list.Width - 20),
            Math.Max(1, newButton.Y - (list.Y + 38) - 4));
        int pad = 8;
        int buttonY = details.Y + 74;
        int half = Math.Max(1, (details.Width - pad * 3) / 2);
        var rename = new WorldMapRect(details.X + pad, buttonY, half, 28);
        var recolor = new WorldMapRect(rename.Right + pad, buttonY, half, 28);
        var delete = new WorldMapRect(details.X + pad, rename.Bottom + 6, half, 28);
        var knowledge = new WorldMapRect(delete.Right + pad, delete.Y, half, 28);
        int paletteHeight = Math.Min(58, Math.Max(24, details.Bottom - knowledge.Bottom - 8));
        var palette = new WorldMapRect(details.X + pad, knowledge.Bottom + 8, Math.Max(1, details.Width - pad * 2), paletteHeight);

        return new WorldMapLayout
        {
            Frame = frame, Header = header, CloseButton = close, Toolbar = toolbar, LayerBar = layerBar,
            Canvas = canvas, PlaceList = list, Details = details, StatusBar = status,
            NewPlaceButton = newButton, RenameButton = rename, RecolorButton = recolor,
            DeleteButton = delete, KnowledgeButton = knowledge, Palette = palette,
            PlaceEmptyText = emptyText,
            CanShowKnowledgeDialog = frame.Height >= 584 && frame.Width >= 724
        };
    }
}
public static class WorldMapPaletteGrid
{
    public const int Columns = 6;
    public const int Rows = 4;
    public const int Gap = 2;

    public static int CellSize(WorldMapRect bounds)
    {
        int width = Math.Max(1, bounds.Width);
        int height = Math.Max(1, bounds.Height);
        return Math.Max(1, Math.Min(
            (width - Gap * (Columns - 1)) / Columns,
            (height - Gap * (Rows - 1)) / Rows));
    }

    public static int TotalHeight(int cellSize) =>
        Math.Max(0, cellSize * Rows + Gap * (Rows - 1));

    public static int TotalWidth(int cellSize) =>
        Math.Max(0, cellSize * Columns + Gap * (Columns - 1));
}