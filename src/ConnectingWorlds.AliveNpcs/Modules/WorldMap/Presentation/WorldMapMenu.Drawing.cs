using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

internal sealed partial class WorldMapMenu
{
    private void DrawBackground(SpriteBatch b)
    {
        b.Draw(Game1.staminaRect,
            new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height),
            Color.Black * 0.54f);
    }

    private void DrawFrame(SpriteBatch b)
    {
        Rectangle frame = ToXna(this.layout.Frame);
        IClickableMenu.drawTextureBox(b, frame.X, frame.Y, frame.Width, frame.Height, Color.White);
    }

    private void DrawHeader(SpriteBatch b)
    {
        Rectangle header = ToXna(this.layout.Header);
        b.Draw(Game1.staminaRect, header, new Color(232, 211, 167));
        b.Draw(Game1.staminaRect, new Rectangle(header.X, header.Bottom - 3, header.Width, 3), new Color(153, 112, 63));
        this.DrawText(b, this.T("world-map.title"), new Vector2(header.X + 14, header.Y + 9), Ink, 1.1f);

        Rectangle close = ToXna(this.layout.CloseButton);
        b.Draw(Game1.staminaRect, close, new Color(139, 79, 50));
        this.DrawText(b, "X", new Vector2(close.Center.X - 7, close.Center.Y - 13), Color.White, 0.95f);
    }

    private void DrawLayerBar(SpriteBatch b)
    {
        Rectangle bar = ToXna(this.layout.LayerBar);
        b.Draw(Game1.staminaRect, bar, new Color(231, 216, 184));
        for (int index = 0; index < 3; index++)
        {
            var value = (WorldMapLayer)index;
            Rectangle button = this.LayerButton(index);
            bool active = this.layer == value;
            bool hover = button.Contains(Game1.getMouseX(), Game1.getMouseY());
            b.Draw(Game1.staminaRect, button,
                active ? Highlight : hover ? new Color(252, 245, 225) : Panel);
            b.Draw(Game1.staminaRect, new Rectangle(button.X, button.Y, button.Width, 2),
                active ? new Color(117, 76, 38) : new Color(188, 155, 94));
            float scale = button.Height >= 26 ? 0.70f : 0.58f;
            int textHeight = button.Height >= 26 ? 18 : 14;
            this.DrawFitText(b, this.LayerLabel(value),
                new Rectangle(button.X + 4, button.Y + Math.Max(2, (button.Height - textHeight) / 2), button.Width - 8, textHeight),
                Ink, scale);
        }
    }

    private string LayerLabel(WorldMapLayer value)
    {
        return this.T(value switch
        {
            WorldMapLayer.Background => "world-map.layer.background",
            WorldMapLayer.Decoration => "world-map.layer.decoration",
            _ => "world-map.layer.places"
        });
    }

    private void DrawToolbar(SpriteBatch b)
    {
        Rectangle toolbar = ToXna(this.layout.Toolbar);
        b.Draw(Game1.staminaRect, toolbar, new Color(239, 224, 193));
        string[] keys =
        {
            "world-map.tool.brush", "world-map.tool.eraser", "world-map.tool.fill",
            "world-map.tool.line", "world-map.tool.rectangle",
            "world-map.action.undo", "world-map.action.redo", "world-map.action.zoom-in",
            "world-map.action.zoom-out", "world-map.action.fit"
        };
        for (int index = 0; index < keys.Length; index++)
        {
            Rectangle button = this.ToolbarButton(index);
            bool active = index <= 4 && (int)this.tool == index;
            bool enabled = true;
            if (index == 5) enabled = this.module.Editor.CanUndo;
            if (index == 6) enabled = this.module.Editor.CanRedo;
            bool hover = button.Contains(Game1.getMouseX(), Game1.getMouseY());
            b.Draw(Game1.staminaRect, button, active ? Highlight : hover ? new Color(252, 245, 225) : enabled ? Panel : Disabled);
            b.Draw(Game1.staminaRect, new Rectangle(button.X, button.Y, button.Width, 2), active ? new Color(117, 76, 38) : new Color(188, 155, 94));
            this.DrawToolbarIcon(b, index, Inset(button, 8, 8), enabled ? Ink : MutedInk);
        }
    }
    private void DrawToolbarIcon(SpriteBatch b, int index, Rectangle bounds, Color color)
    {
        int cx = bounds.Center.X;
        int cy = bounds.Center.Y;
        switch (index)
        {
            case 0:
                for (int i = 0; i < 5; i++)
                    b.Draw(Game1.staminaRect, new Rectangle(cx - 9 + i * 4, cy + 6 - i * 3, 5, 5), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx + 7, cy - 9, 4, 8), color);
                break;
            case 1:
                b.Draw(Game1.staminaRect, new Rectangle(cx - 10, cy - 6, 18, 11), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx + 6, cy - 4, 5, 7), new Color(245, 235, 210));
                break;
            case 2:
                b.Draw(Game1.staminaRect, new Rectangle(cx - 9, cy - 7, 15, 14), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx + 6, cy - 9, 5, 5), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx + 9, cy - 4, 4, 6), color);
                break;
            case 3:
                for (int i = 0; i < 6; i++)
                    b.Draw(Game1.staminaRect, new Rectangle(cx - 10 + i * 4, cy + 8 - i * 3, 4, 4), color);
                break;
            case 4:
                b.Draw(Game1.staminaRect, new Rectangle(cx - 10, cy - 8, 20, 3), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx - 10, cy + 5, 20, 3), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx - 10, cy - 8, 3, 16), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx + 7, cy - 8, 3, 16), color);
                break;
            case 5:
                b.Draw(Game1.staminaRect, new Rectangle(cx - 8, cy - 7, 3, 12), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx - 5, cy, 8, 4), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx - 1, cy - 8, 8, 4), color);
                break;
            case 6:
                b.Draw(Game1.staminaRect, new Rectangle(cx - 4, cy - 8, 8, 4), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx, cy - 5, 3, 12), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx - 4, cy + 4, 8, 4), color);
                break;
            case 7:
                b.Draw(Game1.staminaRect, new Rectangle(cx - 10, cy - 2, 20, 4), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx - 2, cy - 10, 4, 20), color);
                break;
            case 8:
                b.Draw(Game1.staminaRect, new Rectangle(cx - 10, cy - 2, 20, 4), color);
                break;
            default:
                b.Draw(Game1.staminaRect, new Rectangle(cx - 10, cy - 10, 8, 3), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx - 10, cy - 10, 3, 8), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx + 2, cy + 7, 8, 3), color);
                b.Draw(Game1.staminaRect, new Rectangle(cx + 7, cy + 2, 3, 8), color);
                break;
        }
    }
    private void DrawCanvas(SpriteBatch b)
    {
        Rectangle canvas = ToXna(this.layout.Canvas);
        b.Draw(Game1.staminaRect, canvas, new Color(100, 84, 61));
        var inner = Inset(canvas, 2, 2);
        b.Draw(Game1.staminaRect, inner, Paper);

        WorldMapPlace? selected = this.layer == WorldMapLayer.Places ? this.SelectedPlace : null;
        int size = this.camera.CellSize;
        for (int y = 0; y < this.module.Map.Height; y++)
        {
            for (int x = 0; x < this.module.Map.Width; x++)
            {
                var cell = new WorldMapCell(x, y);
                string? colorId = this.module.Map.GetBackgroundColor(cell);
                if (colorId is null) continue;
                WorldMapScreenPoint origin = this.camera.CellOrigin(cell);
                Rectangle visible = Rectangle.Intersect(new Rectangle(origin.X, origin.Y, size, size), inner);
                if (visible.Width <= 0 || visible.Height <= 0) continue;
                b.Draw(Game1.staminaRect, visible, this.PaletteColor(colorId));
            }
        }

        for (int y = 0; y < this.module.Map.Height; y++)
        {
            for (int x = 0; x < this.module.Map.Width; x++)
            {
                var cell = new WorldMapCell(x, y);
                if (this.module.Map.GetDecoration(cell) is not WorldMapDecoration decoration)
                    continue;
                this.DrawDecoration(b, inner, cell, decoration, size);
            }
        }

        for (int y = 0; y < this.module.Map.Height; y++)
        {
            for (int x = 0; x < this.module.Map.Width; x++)
            {
                var cell = new WorldMapCell(x, y);
                string? owner = this.module.Map.GetPlaceId(cell);
                if (owner is null) continue;
                WorldMapPlace? place = this.module.Map.FindPlace(owner);
                if (place is null) continue;
                WorldMapScreenPoint origin = this.camera.CellOrigin(cell);
                var cellRect = new Rectangle(origin.X, origin.Y, size, size);
                Rectangle visible = Rectangle.Intersect(cellRect, inner);
                if (visible.Width <= 0 || visible.Height <= 0) continue;
                b.Draw(Game1.staminaRect, visible, this.PlaceColor(place));
            }
        }

        if (size >= 8)
            this.DrawGrid(b, inner);

        if (this.painting && (this.shapeStart is not null || this.shapeEnd is not null))
            this.DrawShapePreview(b, inner, size);

        if (selected is not null)
            this.DrawSelectedPlaceOutline(b, inner, selected);

        if (this.hoverCellX >= 0 && this.hoverCellY >= 0 && this.mode == WorldMapMode.Map)
        {
            WorldMapScreenPoint origin = this.camera.CellOrigin(new WorldMapCell(this.hoverCellX, this.hoverCellY));
            this.DrawClippedOutline(b, inner, new Rectangle(origin.X, origin.Y, size, size), new Color(255, 251, 230), 2);
        }

        b.Draw(Game1.staminaRect, new Rectangle(canvas.X, canvas.Y, canvas.Width, 2), new Color(112, 82, 52));
        b.Draw(Game1.staminaRect, new Rectangle(canvas.X, canvas.Bottom - 2, canvas.Width, 2), new Color(148, 112, 70));
    }

    private void DrawDecoration(
        SpriteBatch b,
        Rectangle clip,
        WorldMapCell cell,
        WorldMapDecoration decoration,
        int size)
    {
        WorldMapScreenPoint origin = this.camera.CellOrigin(cell);
        var rect = new Rectangle(origin.X, origin.Y, size, size);
        Rectangle visible = Rectangle.Intersect(rect, clip);
        if (visible.Width <= 0 || visible.Height <= 0) return;

        Color baseColor = this.PaletteColor(decoration.ColorId);
        Color fill = decoration.Kind == WorldMapDecorationKind.District
            ? new Color(baseColor.R, baseColor.G, baseColor.B, (byte)150)
            : baseColor;
        b.Draw(Game1.staminaRect, visible, fill);

        int lineWidth = decoration.Kind == WorldMapDecorationKind.Route
            ? Math.Max(1, Math.Min(2, size / 10))
            : 1;
        byte alpha = decoration.Kind == WorldMapDecorationKind.District ? (byte)185 : (byte)255;
        var edge = new Color(
            (byte)(baseColor.R * 0.42f),
            (byte)(baseColor.G * 0.42f),
            (byte)(baseColor.B * 0.42f),
            alpha);
        WorldMapDecoration? current = decoration;
        if (this.module.Map.GetDecoration(new WorldMapCell(cell.X, cell.Y - 1)) != current)
            this.DrawClippedLine(b, clip, new Rectangle(rect.X, rect.Y, rect.Width, lineWidth), edge);
        if (this.module.Map.GetDecoration(new WorldMapCell(cell.X, cell.Y + 1)) != current)
            this.DrawClippedLine(b, clip, new Rectangle(rect.X, rect.Bottom - lineWidth, rect.Width, lineWidth), edge);
        if (this.module.Map.GetDecoration(new WorldMapCell(cell.X - 1, cell.Y)) != current)
            this.DrawClippedLine(b, clip, new Rectangle(rect.X, rect.Y, lineWidth, rect.Height), edge);
        if (this.module.Map.GetDecoration(new WorldMapCell(cell.X + 1, cell.Y)) != current)
            this.DrawClippedLine(b, clip, new Rectangle(rect.Right - lineWidth, rect.Y, lineWidth, rect.Height), edge);
    }

    private void DrawShapePreview(SpriteBatch b, Rectangle clip, int size)
    {
        if (this.shapeStart is not WorldMapCell start || this.shapeEnd is not WorldMapCell end)
            return;

        IReadOnlyList<WorldMapCell> cells = this.tool == WorldMapTool.Rectangle
            ? WorldMapStroke.Rectangle(start, end)
            : WorldMapStroke.Interpolate(start, end);
        Color color = this.ShapePreviewColor();
        var fill = new Color(color.R, color.G, color.B, (byte)155);
        foreach (WorldMapCell cell in cells)
        {
            if (!this.module.Map.IsInside(cell)) continue;
            WorldMapScreenPoint origin = this.camera.CellOrigin(cell);
            Rectangle visible = Rectangle.Intersect(new Rectangle(origin.X, origin.Y, size, size), clip);
            if (visible.Width > 0 && visible.Height > 0)
                b.Draw(Game1.staminaRect, visible, fill);
        }
    }

    private Color ShapePreviewColor()
    {
        if (this.tool == WorldMapTool.Eraser)
            return new Color(255, 250, 235);
        if (this.layer == WorldMapLayer.Background)
            return this.PaletteColor(this.backgroundColor);
        if (this.layer == WorldMapLayer.Decoration)
            return this.PaletteColor(this.decorationColor);
        return this.SelectedPlace is WorldMapPlace place
            ? this.PlaceColor(place)
            : new Color(255, 250, 235);
    }
    private void DrawGrid(SpriteBatch b, Rectangle clip)
    {
        int size = this.camera.CellSize;
        Color line = new(126, 111, 85, 54);
        for (int x = 0; x <= this.module.Map.Width; x++)
        {
            int px = (int)Math.Round(this.camera.OffsetX + x * size);
            var rect = Rectangle.Intersect(new Rectangle(px, clip.Y, 1, clip.Height), clip);
            if (rect.Width > 0) b.Draw(Game1.staminaRect, rect, line);
        }
        for (int y = 0; y <= this.module.Map.Height; y++)
        {
            int py = (int)Math.Round(this.camera.OffsetY + y * size);
            var rect = Rectangle.Intersect(new Rectangle(clip.X, py, clip.Width, 1), clip);
            if (rect.Height > 0) b.Draw(Game1.staminaRect, rect, line);
        }
    }

    private void DrawSelectedPlaceOutline(SpriteBatch b, Rectangle clip, WorldMapPlace place)
    {
        int size = this.camera.CellSize;
        Color outline = new(49, 35, 24);
        for (int y = 0; y < this.module.Map.Height; y++)
        {
            for (int x = 0; x < this.module.Map.Width; x++)
            {
                if (!string.Equals(this.module.Map.GetPlaceId(new WorldMapCell(x, y)), place.PlaceId, StringComparison.Ordinal))
                    continue;
                WorldMapScreenPoint origin = this.camera.CellOrigin(new WorldMapCell(x, y));
                var rect = new Rectangle(origin.X, origin.Y, size, size);
                if (!string.Equals(this.module.Map.GetPlaceId(new WorldMapCell(x, y - 1)), place.PlaceId, StringComparison.Ordinal))
                    this.DrawClippedLine(b, clip, new Rectangle(rect.X, rect.Y, rect.Width, 2), outline);
                if (!string.Equals(this.module.Map.GetPlaceId(new WorldMapCell(x, y + 1)), place.PlaceId, StringComparison.Ordinal))
                    this.DrawClippedLine(b, clip, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), outline);
                if (!string.Equals(this.module.Map.GetPlaceId(new WorldMapCell(x - 1, y)), place.PlaceId, StringComparison.Ordinal))
                    this.DrawClippedLine(b, clip, new Rectangle(rect.X, rect.Y, 2, rect.Height), outline);
                if (!string.Equals(this.module.Map.GetPlaceId(new WorldMapCell(x + 1, y)), place.PlaceId, StringComparison.Ordinal))
                    this.DrawClippedLine(b, clip, new Rectangle(rect.Right - 2, rect.Y, 2, rect.Height), outline);
            }
        }
    }

    private void DrawClippedLine(SpriteBatch b, Rectangle clip, Rectangle line, Color color)
    {
        Rectangle visible = Rectangle.Intersect(clip, line);
        if (visible.Width > 0 && visible.Height > 0)
            b.Draw(Game1.staminaRect, visible, color);
    }

    private void DrawClippedOutline(SpriteBatch b, Rectangle clip, Rectangle rect, Color color, int width)
    {
        this.DrawClippedLine(b, clip, new Rectangle(rect.X, rect.Y, rect.Width, width), color);
        this.DrawClippedLine(b, clip, new Rectangle(rect.X, rect.Bottom - width, rect.Width, width), color);
        this.DrawClippedLine(b, clip, new Rectangle(rect.X, rect.Y, width, rect.Height), color);
        this.DrawClippedLine(b, clip, new Rectangle(rect.Right - width, rect.Y, width, rect.Height), color);
    }

    private void DrawPlaceList(SpriteBatch b)
    {
        Rectangle list = ToXna(this.layout.PlaceList);
        b.Draw(Game1.staminaRect, list, new Color(250, 243, 225));
        b.Draw(Game1.staminaRect, new Rectangle(list.X, list.Y, 2, list.Height), new Color(172, 139, 87));
        this.DrawText(b, this.T("world-map.list.heading"), new Vector2(list.X + 10, list.Y + 7), Accent, 0.9f);

        if (this.module.Map.Places.Count == 0)
        {
            this.DrawWrappedText(b, this.T("world-map.place.empty"),
                ToXna(this.layout.PlaceEmptyText),
                MutedInk, 0.72f, 3);
        }
        else
        {
            int visible = this.VisiblePlaceRows();
            this.placeScroll = Math.Clamp(this.placeScroll, 0,
                Math.Max(0, this.module.Map.Places.Count - visible));
            for (int row = 0; row < visible; row++)
            {
                int index = this.placeScroll + row;
                if (index >= this.module.Map.Places.Count) break;
                WorldMapPlace place = this.module.Map.Places[index];
                Rectangle rowRect = this.PlaceRowRect(row);
                bool selected = index == this.selectedPlaceIndex;
                b.Draw(Game1.staminaRect, rowRect, selected ? new Color(243, 215, 153) : new Color(249, 238, 211));
                if (selected)
                {
                    b.Draw(Game1.staminaRect, new Rectangle(rowRect.X, rowRect.Bottom - 2, rowRect.Width, 2), new Color(111, 77, 38));
                    b.Draw(Game1.staminaRect, new Rectangle(rowRect.X, rowRect.Y, 3, rowRect.Height), new Color(111, 77, 38));
                }
                var swatch = new Rectangle(rowRect.X + 7, rowRect.Y + 7, 14, 14);
                b.Draw(Game1.staminaRect, swatch, this.PlaceColor(place));
                b.Draw(Game1.staminaRect, new Rectangle(swatch.X, swatch.Bottom - 1, swatch.Width, 1), Color.Black * 0.3f);
                this.DrawFitText(b, place.DisplayName,
                    new Rectangle(swatch.Right + 7, rowRect.Y + 4, rowRect.Width - 54, 20), Ink, 0.76f);
                WorldMapKnowledgeSnapshot knowledgeSnapshot = this.KnowledgeSnapshot(place);
                WorldMapKnowledgeStatus knowledge = knowledgeSnapshot.Status;
                string mark = knowledge switch
                {
                    WorldMapKnowledgeStatus.Linked => "K",
                    WorldMapKnowledgeStatus.Missing => "!",
                    WorldMapKnowledgeStatus.NotLinked when knowledgeSnapshot.SuggestedEntryExists => "+",
                    _ => ""
                };
                if (mark.Length > 0)
                {
                    Color markColor = knowledge switch
                    {
                        WorldMapKnowledgeStatus.Missing => new Color(154, 69, 48),
                        WorldMapKnowledgeStatus.NotLinked => new Color(166, 113, 43),
                        _ => new Color(77, 112, 83)
                    };
                    this.DrawText(b, mark, new Vector2(rowRect.Right - 20, rowRect.Y + 3), markColor, 0.7f);
                }
            }
            if (this.module.Map.Places.Count > visible)
            {
                int trackHeight = Math.Max(1, visible * 30 - 4);
                int thumbHeight = Math.Max(18, trackHeight * visible / this.module.Map.Places.Count);
                int maxScroll = Math.Max(1, this.module.Map.Places.Count - visible);
                int thumbY = list.Y + 32 + (trackHeight - thumbHeight) * this.placeScroll / maxScroll;
                b.Draw(Game1.staminaRect, new Rectangle(list.Right - 5, list.Y + 32, 3, trackHeight), new Color(222, 205, 171));
                b.Draw(Game1.staminaRect, new Rectangle(list.Right - 5, thumbY, 3, thumbHeight), new Color(137, 106, 67));
            }
        }

        this.DrawButton(b, ToXna(this.layout.NewPlaceButton), this.T("world-map.place.new"), true);
    }

    private void DrawDetails(SpriteBatch b)
    {
        Rectangle details = ToXna(this.layout.Details);
        b.Draw(Game1.staminaRect, details, new Color(247, 235, 207));
        if (this.layer != WorldMapLayer.Places)
        {
            this.DrawLayerDetails(b, details);
            return;
        }
        WorldMapPlace? place = this.SelectedPlace;
        if (place is null)
        {
            this.DrawWrappedText(b, this.T("world-map.place.select"),
                new Rectangle(details.X + 10, details.Y + 12, details.Width - 20, details.Height - 20),
                MutedInk, 0.78f, 4);
            return;
        }

        this.DrawWrappedText(b, place.DisplayName,
            new Rectangle(details.X + 10, details.Y + 5, details.Width - 20, 42), Ink, 0.70f, 3);
        WorldMapKnowledgeSnapshot knowledgeSnapshot = this.KnowledgeSnapshot(place);
        WorldMapKnowledgeStatus knowledgeStatus = knowledgeSnapshot.Status;
        string knowledgeText = knowledgeStatus switch
        {
            WorldMapKnowledgeStatus.Unavailable => this.T("world-map.knowledge.unavailable"),
            WorldMapKnowledgeStatus.Missing => this.T("world-map.knowledge.missing"),
            WorldMapKnowledgeStatus.Linked => this.Format("world-map.knowledge.linked", "title",
                knowledgeSnapshot.Title),
            _ => this.T("world-map.knowledge.not-linked")
        };
        this.DrawFitText(b, knowledgeText,
            new Rectangle(details.X + 10, details.Y + 48, details.Width - 20, 16),
            knowledgeStatus == WorldMapKnowledgeStatus.Missing ? new Color(145, 60, 43) : MutedInk,
            0.62f);
        this.DrawButton(b, ToXna(this.layout.RenameButton), this.T("world-map.place.rename"), true);
        this.DrawButton(b, ToXna(this.layout.RecolorButton), this.T("world-map.place.recolor"), true);
        this.DrawButton(b, ToXna(this.layout.DeleteButton), this.T("world-map.place.delete"), true);
        WorldMapKnowledgeSnapshot detailKnowledge = this.KnowledgeSnapshot(place);
        string knowledgeButton = !this.module.IsKnowledgeAvailable
            ? this.T("world-map.knowledge.unavailable")
            : detailKnowledge.CanRestorePresetLink
                ? this.T("world-map.knowledge.restore-preset")
                : detailKnowledge.Status == WorldMapKnowledgeStatus.Linked
                    ? this.T("world-map.knowledge.edit")
                    : detailKnowledge.SuggestedEntryExists
                        ? this.T("world-map.knowledge.link-existing")
                        : this.T("world-map.knowledge.create");
        this.DrawButton(b, ToXna(this.layout.KnowledgeButton), knowledgeButton, this.module.IsKnowledgeAvailable);

        Rectangle palette = ToXna(this.layout.Palette);
        this.DrawDetailsPalette(b, palette, place.ColorId);
    }

    private void DrawLayerDetails(SpriteBatch b, Rectangle details)
    {
        this.DrawFitText(b, this.LayerLabel(this.layer),
            new Rectangle(details.X + 10, details.Y + 6, details.Width - 20, 20), Ink, 0.78f);
        string helpKey = this.layer == WorldMapLayer.Background
            ? "world-map.layer.background-help"
            : "world-map.layer.decoration-help";
        Rectangle palette = ToXna(this.layout.Palette);
        int reserved = this.layer == WorldMapLayer.Decoration ? 40 : 6;
        int helpHeight = Math.Max(15, palette.Y - details.Y - 36 - reserved);
        this.DrawWrappedText(b, this.T(helpKey),
            new Rectangle(details.X + 10, details.Y + 30, details.Width - 20, helpHeight),
            MutedInk, 0.62f, 2);

        if (this.layer == WorldMapLayer.Decoration)
        {
            this.DrawToggle(b, this.DecorationKindButton(false),
                this.T("world-map.decoration.route"),
                this.decorationKind == WorldMapDecorationKind.Route);
            this.DrawToggle(b, this.DecorationKindButton(true),
                this.T("world-map.decoration.district"),
                this.decorationKind == WorldMapDecorationKind.District);
        }

        string selected = this.layer == WorldMapLayer.Background
            ? this.backgroundColor
            : this.decorationColor;
        IReadOnlyList<Rectangle> swatches = this.DetailsPaletteSwatches();
        for (int index = 0; index < swatches.Count; index++)
        {
            WorldMapPaletteColor color = WorldMapPalette.All[index];
            b.Draw(Game1.staminaRect, swatches[index], new Color(color.Red, color.Green, color.Blue));
            if (string.Equals(color.Id, selected, StringComparison.Ordinal))
                this.DrawOutline(b, swatches[index], new Color(39, 28, 19), 2);
            else
                this.DrawOutline(b, swatches[index], new Color(102, 78, 51), 1);
        }
    }

    private void DrawDetailsPalette(SpriteBatch b, Rectangle bounds, string selectedColor)
    {
        IReadOnlyList<Rectangle> swatches = this.DetailsPaletteSwatches();
        for (int index = 0; index < swatches.Count; index++)
        {
            WorldMapPaletteColor color = WorldMapPalette.All[index];
            b.Draw(Game1.staminaRect, swatches[index], new Color(color.Red, color.Green, color.Blue));
            if (string.Equals(color.Id, selectedColor, StringComparison.Ordinal))
                this.DrawOutline(b, swatches[index], new Color(39, 28, 19), 2);
        }
    }
    private void DrawStatusBar(SpriteBatch b)
    {
        Rectangle statusBar = ToXna(this.layout.StatusBar);
        b.Draw(Game1.staminaRect, statusBar, new Color(229, 210, 171));
        string cellText = this.hoverCellX >= 0
            ? this.Format("world-map.status.cell", "x", this.hoverCellX.ToString())
                .Replace("{{y}}", this.hoverCellY.ToString(), StringComparison.Ordinal)
            : this.T("world-map.status.outside");
        string zoom = this.Format("world-map.status.zoom", "size", this.camera.CellSize.ToString());
        string layerText = this.Format("world-map.status.layer", "layer", this.LayerLabel(this.layer));
        string hint = this.ToolbarHint();
        string message = cellText + "  ·  " + layerText + "  ·  " + zoom + "  ·  " +
            (this.status.Length > 0 ? this.status : this.T("world-map.status.saved"));
        if (hint.Length > 0)
            message += "  ·  " + hint;
        this.DrawFitText(b, message,
            new Rectangle(statusBar.X + 10, statusBar.Y + 4, statusBar.Width - 20, statusBar.Height - 6),
            this.statusIsError ? new Color(145, 53, 39) : MutedInk, 0.68f);
    }

    private string ToolbarHint()
    {
        string[] keys =
        {
            "world-map.tool.brush", "world-map.tool.eraser", "world-map.tool.fill",
            "world-map.tool.line", "world-map.tool.rectangle",
            "world-map.action.undo", "world-map.action.redo", "world-map.action.zoom-in",
            "world-map.action.zoom-out", "world-map.action.fit"
        };
        for (int index = 0; index < keys.Length; index++)
        {
            if (this.ToolbarButton(index).Contains(Game1.getMouseX(), Game1.getMouseY()))
                return this.T(keys[index]);
        }
        return "";
    }
    private Color PaletteColor(string? colorId)
    {
        WorldMapPaletteColor? color = WorldMapPalette.Find(colorId);
        return color is WorldMapPaletteColor value
            ? new Color(value.Red, value.Green, value.Blue)
            : new Color(151, 141, 123);
    }

    private Color PlaceColor(WorldMapPlace place) => this.PaletteColor(place.ColorId);

    private void DrawButton(SpriteBatch b, Rectangle rect, string label, bool enabled)
    {
        bool hover = enabled && rect.Contains(Game1.getMouseX(), Game1.getMouseY());
        b.Draw(Game1.staminaRect, rect, enabled ? hover ? new Color(255, 247, 223) : Panel : Disabled);
        this.DrawOutline(b, rect, enabled ? new Color(138, 104, 64) : new Color(175, 164, 142), 1);
        this.DrawFitText(b, label,
            new Rectangle(rect.X + 4, rect.Y + Math.Max(2, (rect.Height - 18) / 2), rect.Width - 8, 18),
            enabled ? Ink : MutedInk, 0.66f);
    }

    private void DrawToggle(SpriteBatch b, Rectangle rect, string label, bool active)
    {
        b.Draw(Game1.staminaRect, rect, active ? new Color(231, 199, 128) : Panel);
        this.DrawOutline(b, rect, new Color(146, 111, 68), 1);
        this.DrawFitText(b, label, new Rectangle(rect.X + 4, rect.Y + 6, rect.Width - 8, 18), Ink, 0.64f);
    }

    private void DrawOutline(SpriteBatch b, Rectangle rect, Color color, int width)
    {
        b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y, rect.Width, width), color);
        b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Bottom - width, rect.Width, width), color);
        b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y, width, rect.Height), color);
        b.Draw(Game1.staminaRect, new Rectangle(rect.Right - width, rect.Y, width, rect.Height), color);
    }

    private void DrawText(SpriteBatch b, string? text, Vector2 position, Color color, float scale)
    {
        string value = text ?? "";
        b.DrawString(Game1.smallFont, value, position + new Vector2(1f, 2f), Color.Black * 0.16f,
            0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, value, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }

    private void DrawFitText(SpriteBatch b, string? text, Rectangle bounds, Color color, float scale)
    {
        string value = text ?? "";
        if (Game1.smallFont.MeasureString(value).X * scale <= bounds.Width)
        {
            this.DrawText(b, value, new Vector2(bounds.X, bounds.Y), color, scale);
            return;
        }
        const string suffix = "...";
        for (int length = value.Length - 1; length > 0; length--)
        {
            string candidate = value[..length].TrimEnd() + suffix;
            if (Game1.smallFont.MeasureString(candidate).X * scale <= bounds.Width)
            {
                this.DrawText(b, candidate, new Vector2(bounds.X, bounds.Y), color, scale);
                return;
            }
        }
        this.DrawText(b, suffix, new Vector2(bounds.X, bounds.Y), color, scale);
    }

    private void DrawWrappedText(SpriteBatch b, string? text, Rectangle bounds, Color color,
        float scale, int maxLines)
    {
        int lineHeight = Math.Max(15, (int)Math.Ceiling(Game1.smallFont.MeasureString("Ag").Y * scale));
        int drawn = 0;
        foreach (string line in WrapText(text, bounds.Width, scale))
        {
            if (drawn >= maxLines || bounds.Y + drawn * lineHeight + lineHeight > bounds.Bottom)
                break;
            this.DrawText(b, line, new Vector2(bounds.X, bounds.Y + drawn * lineHeight), color, scale);
            drawn++;
        }
    }

    private static IEnumerable<string> WrapText(string? text, int width, float scale)
    {
        string source = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
        foreach (string paragraph in source.Split('\n'))
        {
            var current = new StringBuilder();
            foreach (char ch in paragraph)
            {
                string candidate = current.ToString() + ch;
                if (current.Length > 0 && Game1.smallFont.MeasureString(candidate).X * scale > width)
                {
                    yield return current.ToString();
                    current.Clear();
                }
                current.Append(ch);
            }
            yield return current.ToString();
        }
    }
}