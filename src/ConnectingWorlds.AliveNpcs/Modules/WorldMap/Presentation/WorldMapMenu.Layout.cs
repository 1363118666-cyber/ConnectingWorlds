using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

internal sealed partial class WorldMapMenu
{
    private Rectangle ToolbarButton(int index)
    {
        Rectangle toolbar = ToXna(this.layout.Toolbar);
        int top = toolbar.Y + 7;
        int gap = 5;
        int usable = Math.Max(1, toolbar.Height - 14);
        int height = Math.Max(18, Math.Min(42, (usable - gap * 9) / 10));
        return new Rectangle(toolbar.X + 6, top + index * (height + gap), Math.Max(20, toolbar.Width - 12), height);
    }

    private Rectangle LayerButton(int index)
    {
        Rectangle bar = ToXna(this.layout.LayerBar);
        int gap = 4;
        int width = Math.Max(1, (bar.Width - gap * 4) / 3);
        return new Rectangle(
            bar.X + gap + index * (width + gap),
            bar.Y + 4,
            width,
            Math.Max(1, bar.Height - 8));
    }

    private Rectangle DecorationKindButton(bool district)
    {
        Rectangle details = ToXna(this.layout.Details);
        Rectangle palette = ToXna(this.layout.Palette);
        int gap = 6;
        int width = Math.Max(1, (details.Width - 22 - gap) / 2);
        int height = Math.Max(20, Math.Min(30, palette.Y - details.Y - 46));
        int y = Math.Max(details.Y + 44, palette.Y - height - 6);
        return new Rectangle(details.X + 8 + (district ? width + gap : 0), y, width, height);
    }

    private IReadOnlyList<Rectangle> DetailsPaletteSwatches()
    {
        Rectangle bounds = ToXna(this.layout.Palette);
        int size = WorldMapPaletteGrid.CellSize(
            new WorldMapRect(bounds.X, bounds.Y, bounds.Width, bounds.Height));
        int totalWidth = WorldMapPaletteGrid.TotalWidth(size);
        int startX = bounds.X + (bounds.Width - totalWidth) / 2;
        int startY = bounds.Y;
        var swatches = new List<Rectangle>(WorldMapPalette.All.Count);
        for (int index = 0; index < WorldMapPalette.All.Count; index++)
        {
            swatches.Add(new Rectangle(
                startX + (index % WorldMapPaletteGrid.Columns) * (size + WorldMapPaletteGrid.Gap),
                startY + (index / WorldMapPaletteGrid.Columns) * (size + WorldMapPaletteGrid.Gap),
                size,
                size));
        }
        return swatches;
    }

    private int VisiblePlaceRows()
    {
        Rectangle list = ToXna(this.layout.PlaceList);
        return Math.Max(1, (list.Height - 32 - 46) / 30);
    }

    private Rectangle PlaceRowRect(int visibleRow)
    {
        Rectangle list = ToXna(this.layout.PlaceList);
        return new Rectangle(list.X + 6, list.Y + 32 + visibleRow * 30, Math.Max(20, list.Width - 12), 28);
    }

    private WorldMapRect NameDialogPanel() => CenterDialog(560, 320);
    private WorldMapRect RecolorDialogPanel() => CenterDialog(520, 250);
    private WorldMapRect ConfirmDialogPanel() => CenterDialog(500, 210);
    private WorldMapRect KnowledgeDialogPanel() => CenterDialog(900, 600);

    private WorldMapRect CenterDialog(int width, int height)
    {
        WorldMapRect frame = this.layout.Frame;
        int actualWidth = Math.Max(260, Math.Min(width, frame.Width - 24));
        int actualHeight = Math.Max(180, Math.Min(height, frame.Height - 24));
        return new WorldMapRect(
            frame.X + (frame.Width - actualWidth) / 2,
            frame.Y + (frame.Height - actualHeight) / 2,
            actualWidth,
            actualHeight);
    }

    private WorldMapRect NameDialogInputRect()
    {
        WorldMapRect panel = this.NameDialogPanel();
        return new WorldMapRect(panel.X + 24, panel.Y + 50, panel.Width - 48, 58);
    }

    private WorldMapRect NameDialogPaletteRect()
    {
        WorldMapRect panel = this.NameDialogPanel();
        return new WorldMapRect(panel.X + 24, panel.Y + 128, panel.Width - 48, 110);
    }

    private WorldMapRect RecolorPaletteRect()
    {
        WorldMapRect panel = this.RecolorDialogPanel();
        return new WorldMapRect(panel.X + 24, panel.Y + 58, panel.Width - 48, 110);
    }

    private Rectangle DialogPrimaryButton(WorldMapRect panel)
    {
        Rectangle rect = ToXna(panel);
        return new Rectangle(rect.Right - 292, rect.Bottom - 48, 154, 34);
    }

    private Rectangle DialogCancelButton(WorldMapRect panel)
    {
        Rectangle rect = ToXna(panel);
        return new Rectangle(rect.Right - 126, rect.Bottom - 48, 102, 34);
    }

    private Rectangle KnowledgeUnlinkButton()
    {
        Rectangle panel = ToXna(this.KnowledgeDialogPanel());
        return new Rectangle(panel.X + 20, panel.Bottom - 48, 154, 34);
    }
    private Rectangle KnowledgeAnyRect()
    {
        Rectangle panel = ToXna(this.KnowledgeDialogPanel());
        return new Rectangle(panel.X + 20, panel.Y + 430, 155, 32);
    }

    private Rectangle KnowledgeAllRect()
    {
        Rectangle any = this.KnowledgeAnyRect();
        return new Rectangle(any.Right + 8, any.Y, 155, 32);
    }

    private Rectangle KnowledgeEnabledRect()
    {
        Rectangle all = this.KnowledgeAllRect();
        return new Rectangle(all.Right + 12, all.Y, 140, 32);
    }

    private IReadOnlyList<Rectangle> PaletteSwatches(WorldMapRect panel)
    {
        WorldMapRect area = this.mode == WorldMapMode.NameDialog
            ? this.NameDialogPaletteRect()
            : this.RecolorPaletteRect();
        Rectangle bounds = ToXna(area);
        const int columns = 6;
        const int rows = 4;
        const int gap = 4;
        int size = Math.Max(8, Math.Min(
            (bounds.Width - gap * (columns - 1)) / columns,
            (bounds.Height - gap * (rows - 1)) / rows));
        int totalWidth = size * columns + gap * (columns - 1);
        int totalHeight = size * rows + gap * (rows - 1);
        int startX = bounds.X + (bounds.Width - totalWidth) / 2;
        int startY = bounds.Y + (bounds.Height - totalHeight) / 2;
        var swatches = new List<Rectangle>(24);
        for (int index = 0; index < WorldMapPalette.All.Count; index++)
        {
            int row = index / columns;
            int column = index % columns;
            swatches.Add(new Rectangle(
                startX + column * (size + gap),
                startY + row * (size + gap),
                size,
                size));
        }
        return swatches;
    }

    private static Rectangle Inset(Rectangle rect, int x, int y)
    {
        return new Rectangle(
            rect.X + x,
            rect.Y + y,
            Math.Max(1, rect.Width - x * 2),
            Math.Max(1, rect.Height - y * 2));
    }
}