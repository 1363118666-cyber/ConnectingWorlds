using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

internal sealed partial class WorldMapMenu
{
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        this.layout = WorldMapLayout.Calculate(Game1.uiViewport.Width, Game1.uiViewport.Height);
        if (this.mode != WorldMapMode.Map)
        {
            this.HandleDialogClick(x, y);
            return;
        }

        if (ToXna(this.layout.CloseButton).Contains(x, y)) { this.CloseMenu(); return; }
        this.closeWithoutSavingConfirmed = false;
        if (this.HandleLayerClick(x, y)) return;
        if (this.HandleToolbarClick(x, y)) return;
        if (this.HandleLayerDetailsClick(x, y)) return;
        if (ToXna(this.layout.NewPlaceButton).Contains(x, y)) { this.BeginNameDialogForCreate(); return; }
        if (this.layer == WorldMapLayer.Places)
        {
            if (ToXna(this.layout.RenameButton).Contains(x, y)) { this.BeginRenameDialog(); return; }
            if (ToXna(this.layout.RecolorButton).Contains(x, y)) { this.BeginRecolorDialog(); return; }
            if (ToXna(this.layout.DeleteButton).Contains(x, y)) { this.BeginDeleteDialog(); return; }
            if (ToXna(this.layout.KnowledgeButton).Contains(x, y)) { this.BeginKnowledgeDialog(); return; }
        }

        if (this.TrySelectPlaceRow(x, y)) return;
        if (ToXna(this.layout.Canvas).Contains(x, y)) this.BeginCanvasClick(x, y);
    }
    public override void receiveScrollWheelAction(int direction)
    {
        if (this.mode == WorldMapMode.KnowledgeDialog && this.knowledgeContentInput?.IsFocused == true)
        {
            this.knowledgeContentInput.Scroll(direction);
            return;
        }
        if (this.mode != WorldMapMode.Map)
            return;

        int x = Game1.getMouseX();
        int y = Game1.getMouseY();
        if (ToXna(this.layout.Canvas).Contains(x, y))
        {
            this.camera.ZoomAt(new WorldMapScreenPoint(x, y), Math.Sign(direction) * 2);
            return;
        }
        if (ToXna(this.layout.PlaceList).Contains(x, y))
        {
            this.placeScroll = Math.Clamp(
                this.placeScroll - Math.Sign(direction) * 2,
                0,
                Math.Max(0, this.module.Map.Places.Count - this.VisiblePlaceRows()));
        }
    }

    public override void receiveKeyPress(Keys key)
    {
        if (this.HasFocusedInput)
        {
            if (key == Keys.Escape) this.CommitInputs();
            return;
        }

        if (this.mode != WorldMapMode.Map)
        {
            if (key == Keys.Escape) this.CancelDialog();
            else if (key == Keys.Enter) this.SaveCurrentDialog();
            return;
        }

        if (key == Keys.Escape) { this.CloseMenu(); return; }
        this.closeWithoutSavingConfirmed = false;
        bool control = Game1.input.GetKeyboardState().IsKeyDown(Keys.LeftControl)
            || Game1.input.GetKeyboardState().IsKeyDown(Keys.RightControl);
        if (control && key == Keys.Z)
        {
            if (this.module.Editor.Undo()) this.SetStatus(this.T("world-map.status.unsaved"));
            return;
        }
        if (control && key == Keys.Y)
        {
            if (this.module.Editor.Redo()) this.SetStatus(this.T("world-map.status.unsaved"));
            return;
        }

        if (key == Keys.OemPlus || key == Keys.Add)
            this.camera.ZoomAt(new WorldMapScreenPoint(Game1.getMouseX(), Game1.getMouseY()), 2);
        else if (key == Keys.OemMinus || key == Keys.Subtract)
            this.camera.ZoomAt(new WorldMapScreenPoint(Game1.getMouseX(), Game1.getMouseY()), -2);
        else if (key == Keys.F)
            this.camera.Fit(ToScreenRect(this.layout.Canvas));
        else if (key == Keys.B)
            this.tool = WorldMapTool.Brush;
        else if (key == Keys.E)
            this.tool = WorldMapTool.Eraser;
        else if (key == Keys.G)
            this.tool = WorldMapTool.Fill;
        else if (key == Keys.L)
            this.tool = WorldMapTool.Line;
        else if (key == Keys.R)
            this.tool = WorldMapTool.Rectangle;
        else if (key == Keys.D1)
            this.SetLayer(WorldMapLayer.Background);
        else if (key == Keys.D2)
            this.SetLayer(WorldMapLayer.Decoration);
        else if (key == Keys.D3)
            this.SetLayer(WorldMapLayer.Places);
    }

    private void UpdatePointerState()
    {
        MouseState mouse = Game1.input.GetMouseState();
        KeyboardState keyboard = Game1.input.GetKeyboardState();
        this.spaceDown = keyboard.IsKeyDown(Keys.Space);
        int mouseX = mouse.X;
        int mouseY = mouse.Y;
        Rectangle canvas = ToXna(this.layout.Canvas);

        if (this.mode == WorldMapMode.Map)
        {
            if (canvas.Contains(mouseX, mouseY)
                && this.camera.TryScreenToCell(new WorldMapScreenPoint(mouseX, mouseY), out WorldMapCell hover))
            {
                this.hoverCellX = hover.X;
                this.hoverCellY = hover.Y;
            }
            else
            {
                this.hoverCellX = -1;
                this.hoverCellY = -1;
            }

            if (mouse.MiddleButton == ButtonState.Pressed)
            {
                if (!this.middlePanning && canvas.Contains(mouseX, mouseY))
                {
                    this.middlePanning = true;
                    this.lastPointerX = mouseX;
                    this.lastPointerY = mouseY;
                }
                if (this.middlePanning)
                {
                    this.camera.Pan(mouseX - this.lastPointerX, mouseY - this.lastPointerY);
                    this.lastPointerX = mouseX;
                    this.lastPointerY = mouseY;
                }
            }
            else if (this.middlePanning)
            {
                this.middlePanning = false;
            }

            if (this.panning)
            {
                if (mouse.LeftButton == ButtonState.Pressed)
                {
                    this.camera.Pan(mouseX - this.lastPointerX, mouseY - this.lastPointerY);
                    this.lastPointerX = mouseX;
                    this.lastPointerY = mouseY;
                }
                else
                {
                    this.panning = false;
                }
            }

            if (this.painting)
            {
                if (mouse.LeftButton != ButtonState.Pressed || !canvas.Contains(mouseX, mouseY))
                {
                    this.FinishStroke();
                }
                else if (this.camera.TryScreenToCell(new WorldMapScreenPoint(mouseX, mouseY), out WorldMapCell cell))
                {
                    this.ContinueStroke(cell);
                }
            }
        }
        else
        {
            this.hoverCellX = -1;
            this.hoverCellY = -1;
        }

        this.lastPointerX = mouseX;
        this.lastPointerY = mouseY;
    }

    private void BeginCanvasClick(int x, int y)
    {
        if (this.spaceDown)
        {
            this.panning = true;
            this.lastPointerX = x;
            this.lastPointerY = y;
            return;
        }
        if (!this.camera.TryScreenToCell(new WorldMapScreenPoint(x, y), out WorldMapCell cell))
            return;
        if (this.layer == WorldMapLayer.Places
            && this.tool != WorldMapTool.Eraser
            && this.SelectedPlace is null)
        {
            this.SetStatus(this.T("world-map.place.select"), true);
            return;
        }

        this.module.Editor.BeginStroke();
        if (this.tool == WorldMapTool.Brush)
        {
            this.ApplyPaint(cell);
            this.painting = true;
            this.lastPaintCell = cell;
        }
        else if (this.tool == WorldMapTool.Eraser)
        {
            this.ApplyErase(cell);
            this.painting = true;
            this.lastPaintCell = cell;
        }
        else if (this.tool == WorldMapTool.Fill)
        {
            this.ApplyFill(cell);
            if (this.module.Editor.EndStroke())
                this.SetStatus(this.T("world-map.status.unsaved"));
        }
        else
        {
            this.shapeStart = cell;
            this.shapeEnd = cell;
            this.painting = true;
            this.lastPaintCell = cell;
        }
    }
    private void ContinueStroke(WorldMapCell cell)
    {
        if (this.lastPaintCell is not WorldMapCell from || from == cell)
            return;

        if (this.tool == WorldMapTool.Line || this.tool == WorldMapTool.Rectangle)
        {
            this.shapeEnd = cell;
            this.lastPaintCell = cell;
            return;
        }

        foreach (WorldMapCell lineCell in WorldMapStroke.Interpolate(from, cell))
        {
            if (this.tool == WorldMapTool.Brush)
                this.ApplyPaint(lineCell);
            else if (this.tool == WorldMapTool.Eraser)
                this.ApplyErase(lineCell);
        }
        this.lastPaintCell = cell;
    }
    private void FinishStroke()
    {
        if (!this.painting && this.lastPaintCell is null && this.shapeStart is null) return;
        if (this.painting
            && this.shapeStart is WorldMapCell start
            && this.shapeEnd is WorldMapCell end
            && (this.tool == WorldMapTool.Line || this.tool == WorldMapTool.Rectangle))
        {
            IReadOnlyList<WorldMapCell> cells = this.tool == WorldMapTool.Rectangle
                ? WorldMapStroke.Rectangle(start, end)
                : WorldMapStroke.Interpolate(start, end);
            foreach (WorldMapCell cell in cells)
                this.ApplyPaint(cell);
        }
        if (this.module.Editor.EndStroke())
            this.SetStatus(this.T("world-map.status.unsaved"));
        this.painting = false;
        this.lastPaintCell = null;
        this.shapeStart = null;
        this.shapeEnd = null;
    }

    private bool ApplyPaint(WorldMapCell cell)
    {
        return this.layer switch
        {
            WorldMapLayer.Background => this.module.Editor.PaintBackground(cell, this.backgroundColor),
            WorldMapLayer.Decoration => this.module.Editor.PaintDecoration(
                cell, this.decorationKind, this.decorationColor),
            _ => this.SelectedPlace is WorldMapPlace place && this.module.Editor.Paint(cell, place.PlaceId)
        };
    }

    private bool ApplyErase(WorldMapCell cell)
    {
        return this.layer switch
        {
            WorldMapLayer.Background => this.module.Editor.EraseBackground(cell),
            WorldMapLayer.Decoration => this.module.Editor.EraseDecoration(cell),
            _ => this.module.Editor.Erase(cell)
        };
    }

    private bool ApplyFill(WorldMapCell cell)
    {
        return this.layer switch
        {
            WorldMapLayer.Background => this.module.Editor.FillBackground(cell, this.backgroundColor),
            WorldMapLayer.Decoration => this.module.Editor.FillDecoration(cell, this.decorationKind, this.decorationColor),
            _ => this.SelectedPlace is WorldMapPlace place && this.module.Editor.Fill(cell, place.PlaceId)
        };
    }
    private bool HandleToolbarClick(int x, int y)
    {
        for (int index = 0; index < 10; index++)
        {
            if (!this.ToolbarButton(index).Contains(x, y)) continue;
            switch (index)
            {
                case 0: this.tool = WorldMapTool.Brush; break;
                case 1: this.tool = WorldMapTool.Eraser; break;
                case 2: this.tool = WorldMapTool.Fill; break;
                case 3: this.tool = WorldMapTool.Line; break;
                case 4: this.tool = WorldMapTool.Rectangle; break;
                case 5:
                    if (this.module.Editor.Undo()) this.SetStatus(this.T("world-map.status.unsaved"));
                    break;
                case 6:
                    if (this.module.Editor.Redo()) this.SetStatus(this.T("world-map.status.unsaved"));
                    break;
                case 7: this.camera.ZoomAt(new WorldMapScreenPoint(Game1.getMouseX(), Game1.getMouseY()), 2); break;
                case 8: this.camera.ZoomAt(new WorldMapScreenPoint(Game1.getMouseX(), Game1.getMouseY()), -2); break;
                case 9: this.camera.Fit(ToScreenRect(this.layout.Canvas)); break;
            }
            Game1.playSound("smallSelect");
            return true;
        }
        return false;
    }

    private bool HandleLayerClick(int x, int y)
    {
        for (int index = 0; index < 3; index++)
        {
            if (!this.LayerButton(index).Contains(x, y)) continue;
            this.SetLayer((WorldMapLayer)index);
            return true;
        }
        return false;
    }

    private void SetLayer(WorldMapLayer value)
    {
        this.FinishStroke();
        this.layer = value;
        if (this.statusIsError) this.SetStatus("");
        Game1.playSound("smallSelect");
    }

    private bool HandleLayerDetailsClick(int x, int y)
    {
        if (this.layer == WorldMapLayer.Places)
            return false;
        if (this.layer == WorldMapLayer.Decoration)
        {
            if (this.DecorationKindButton(false).Contains(x, y))
            {
                this.decorationKind = WorldMapDecorationKind.Route;
                Game1.playSound("smallSelect");
                return true;
            }
            if (this.DecorationKindButton(true).Contains(x, y))
            {
                this.decorationKind = WorldMapDecorationKind.District;
                Game1.playSound("smallSelect");
                return true;
            }
        }

        IReadOnlyList<Rectangle> swatches = this.DetailsPaletteSwatches();
        for (int index = 0; index < swatches.Count; index++)
        {
            if (!swatches[index].Contains(x, y)) continue;
            string color = WorldMapPalette.All[index].Id;
            if (this.layer == WorldMapLayer.Background)
                this.backgroundColor = color;
            else
                this.decorationColor = color;
            Game1.playSound("smallSelect");
            return true;
        }
        return false;
    }
    private bool TrySelectPlaceRow(int x, int y)
    {
        for (int row = 0; row < this.VisiblePlaceRows(); row++)
        {
            int index = this.placeScroll + row;
            if (index >= this.module.Map.Places.Count) break;
            if (!this.PlaceRowRect(row).Contains(x, y)) continue;
            this.SelectPlace(index);
            return true;
        }
        return false;
    }

    private void HandleDialogClick(int x, int y)
    {
        if (this.mode == WorldMapMode.NameDialog)
        {
            if (this.nameInput?.Contains(x, y) == true)
            {
                this.CommitInputs();
                this.nameInput.Focus();
                return;
            }
            if (this.nameDialogCreates && this.TryPickColor(this.NameDialogPanel(), x, y, out string color))
            {
                this.colorDraft = color;
                Game1.playSound("smallSelect");
                return;
            }
            if (this.DialogPrimaryButton(this.NameDialogPanel()).Contains(x, y)) { this.SaveCurrentDialog(); return; }
            if (this.DialogCancelButton(this.NameDialogPanel()).Contains(x, y)) { this.CancelDialog(); return; }
            return;
        }

        if (this.mode == WorldMapMode.RecolorDialog)
        {
            if (this.TryPickColor(this.RecolorDialogPanel(), x, y, out string color))
            {
                this.colorDraft = color;
                Game1.playSound("smallSelect");
                return;
            }
            if (this.DialogPrimaryButton(this.RecolorDialogPanel()).Contains(x, y)) { this.SaveCurrentDialog(); return; }
            if (this.DialogCancelButton(this.RecolorDialogPanel()).Contains(x, y)) { this.CancelDialog(); return; }
            return;
        }

        if (this.mode == WorldMapMode.ConfirmDelete)
        {
            Rectangle panel = ToXna(this.ConfirmDialogPanel());
            if (this.DialogPrimaryButton(this.ConfirmDialogPanel()).Contains(x, y)) { this.SaveCurrentDialog(); return; }
            if (this.DialogCancelButton(this.ConfirmDialogPanel()).Contains(x, y)) { this.CancelDialog(); return; }
            return;
        }

        if (this.mode == WorldMapMode.KnowledgeDialog)
        {
            if (this.knowledgeTitleInput?.Contains(x, y) == true) { this.CommitInputs(); this.knowledgeTitleInput.Focus(); return; }
            if (this.knowledgeKeywordsInput?.Contains(x, y) == true) { this.CommitInputs(); this.knowledgeKeywordsInput.Focus(); return; }
            if (this.knowledgeContentInput?.Contains(x, y) == true)
            {
                this.CommitInputs();
                this.knowledgeContentInput.Focus(x, y);
                return;
            }
            Rectangle panel = ToXna(this.KnowledgeDialogPanel());
            if (this.KnowledgeAnyRect().Contains(x, y))
            {
                this.knowledgeMatchMode = WorldKnowledgeBridgeMatchMode.Any;
                if (this.knowledgeDraft != null) this.knowledgeDraft.MatchMode = this.knowledgeMatchMode;
                return;
            }
            if (this.KnowledgeAllRect().Contains(x, y))
            {
                this.knowledgeMatchMode = WorldKnowledgeBridgeMatchMode.All;
                if (this.knowledgeDraft != null) this.knowledgeDraft.MatchMode = this.knowledgeMatchMode;
                return;
            }
            if (this.KnowledgeEnabledRect().Contains(x, y))
            {
                this.knowledgeEnabled = !this.knowledgeEnabled;
                if (this.knowledgeDraft != null) this.knowledgeDraft.Enabled = this.knowledgeEnabled;
                return;
            }
            if (this.HasKnowledgeLink && this.KnowledgeUnlinkButton().Contains(x, y)) { this.SaveUnlinkDialog(); return; }
            if (this.DialogPrimaryButton(this.KnowledgeDialogPanel()).Contains(x, y)) { this.SaveCurrentDialog(); return; }
            if (this.DialogCancelButton(this.KnowledgeDialogPanel()).Contains(x, y)) { this.CancelDialog(); return; }
        }
    }

    private void SaveCurrentDialog()
    {
        this.CommitInputs();
        if (this.mode == WorldMapMode.NameDialog) this.SaveNameDialog();
        else if (this.mode == WorldMapMode.RecolorDialog) this.SaveRecolorDialog();
        else if (this.mode == WorldMapMode.ConfirmDelete) this.SaveDeleteDialog();
        else if (this.mode == WorldMapMode.KnowledgeDialog) this.SaveKnowledgeDialog();
    }

    private void SaveNameDialog()
    {
        WorldMapPlaceError error;
        if (this.nameDialogCreates)
        {
            if (!this.module.TryCreatePlace(this.nameDraft, this.colorDraft, out WorldMapPlace? place, out error))
            {
                this.SetStatus(this.PlaceErrorText(error), true);
                return;
            }
            this.mode = WorldMapMode.Map;
            this.SelectPlace(place!.PlaceId);
            if (this.module.SaveStatus == WorldMapSaveStatus.SaveFailed)
                this.SetStatus(this.T("world-map.status.save-failed"), true);
            else
                this.SetStatus(this.T("world-map.status.saved"));
        }
        else
        {
            WorldMapPlace? place = this.SelectedPlace;
            if (place is null)
            {
                this.SetStatus(this.PlaceErrorText(WorldMapPlaceError.NotFound), true);
                return;
            }
            if (!this.module.TryRenamePlace(place.PlaceId, this.nameDraft, out error))
            {
                this.SetStatus(this.PlaceErrorText(error), true);
                return;
            }
            this.mode = WorldMapMode.Map;
            if (this.module.SaveStatus == WorldMapSaveStatus.SaveFailed)
                this.SetStatus(this.T("world-map.status.save-failed"), true);
            else
                this.SetStatus(this.T("world-map.status.saved"));
        }
        this.RebuildDialogInputs();
    }

    private void SaveRecolorDialog()
    {
        WorldMapPlace? place = this.SelectedPlace;
        if (place is null) { this.CancelDialog(); return; }
        if (!this.module.TryRecolorPlace(place.PlaceId, this.colorDraft, out WorldMapPlaceError error))
        {
            this.SetStatus(this.PlaceErrorText(error), true);
            return;
        }
        this.mode = WorldMapMode.Map;
        this.RebuildDialogInputs();
        if (this.module.SaveStatus == WorldMapSaveStatus.SaveFailed)
            this.SetStatus(this.T("world-map.status.save-failed"), true);
        else
            this.SetStatus(this.T("world-map.status.saved"));
    }
    private void SaveDeleteDialog()
    {
        WorldMapPlace? place = this.SelectedPlace;
        if (place is null) { this.CancelDialog(); return; }
        bool deleted = this.module.DeletePlace(place.PlaceId);
        this.knowledgeCacheDirty = true;
        this.mode = WorldMapMode.Map;
        this.selectedPlaceIndex = -1;
        this.placeScroll = 0;
        this.RebuildDialogInputs();
        if (deleted)
        {
            bool saveFailed = this.module.SaveStatus == WorldMapSaveStatus.SaveFailed;
            this.SetStatus(saveFailed
                ? this.T("world-map.status.save-failed")
                : this.T("world-map.place.deleted"), saveFailed);
        }
    }

    private void SaveUnlinkDialog()
    {
        WorldMapPlace? place = this.SelectedPlace;
        if (place is null) { this.CancelDialog(); return; }
        if (!this.module.TryUnlinkKnowledge(place))
        {
            this.SetStatus(this.T("world-map.status.save-failed"), true);
            return;
        }
        this.mode = WorldMapMode.Map;
        this.knowledgeCacheDirty = true;
        this.RebuildDialogInputs();
        this.SetStatus(this.T("world-map.status.saved"));
    }

    private void SaveKnowledgeDialog()
    {
        WorldMapPlace? place = this.SelectedPlace;
        if (place is null || this.knowledgeDraft is null || this.knowledgeTemplate is null)
        {
            this.CancelDialog();
            return;
        }
        if (!this.knowledgeDraft.TryBuildEntry(this.knowledgeTemplate,
            out WorldKnowledgeBridgeEntry entry, out WorldMapKnowledgeDraftError error))
        {
            this.SetStatus(error == WorldMapKnowledgeDraftError.MissingContent
                ? this.T("world-map.knowledge.content-required")
                : this.T("world-map.knowledge.keywords-required"), true);
            return;
        }
        WorldMapKnowledgeSaveOutcome outcome = this.module.SaveKnowledge(place, entry);
        if (outcome.Status != WorldKnowledgeBridgeSaveStatus.Saved)
        {
            this.SetStatus(this.T("world-map.knowledge.save-failed"), true);
            return;
        }
        this.mode = WorldMapMode.Map;
        this.knowledgeCacheDirty = true;
        this.RebuildDialogInputs();
        this.SetStatus(this.module.SaveStatus == WorldMapSaveStatus.SaveFailed
            ? this.T("world-map.status.save-failed")
            : this.T("world-map.knowledge.saved"),
            this.module.SaveStatus == WorldMapSaveStatus.SaveFailed);
    }
    private bool TryPickColor(WorldMapRect panel, int x, int y, out string color)
    {
        IReadOnlyList<Rectangle> swatches = this.PaletteSwatches(panel);
        for (int index = 0; index < swatches.Count; index++)
        {
            if (!swatches[index].Contains(x, y)) continue;
            if (!this.IsColorAvailable(WorldMapPalette.All[index].Id)) continue;
            color = WorldMapPalette.All[index].Id;
            return true;
        }
        color = "";
        return false;
    }

    private void EnsureSelectedVisible()
    {
        int visible = this.VisiblePlaceRows();
        if (this.selectedPlaceIndex < this.placeScroll)
            this.placeScroll = this.selectedPlaceIndex;
        else if (this.selectedPlaceIndex >= this.placeScroll + visible)
            this.placeScroll = this.selectedPlaceIndex - visible + 1;
        this.placeScroll = Math.Clamp(this.placeScroll, 0,
            Math.Max(0, this.module.Map.Places.Count - visible));
    }
}