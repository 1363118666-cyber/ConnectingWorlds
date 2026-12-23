using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>Names a painted place shape and links it to existing common-knowledge entries.</summary>
internal sealed class WorldPlaceBindingMenu : IClickableMenu
{
    private static readonly Color Ink = new(63, 43, 29);
    private static readonly Color MutedInk = new(108, 83, 61);
    private static readonly Color Paper = new(250, 241, 218);
    private static readonly Color Accent = new(38, 126, 123);
    private static readonly Color AccentDark = new(25, 82, 82);
    private static readonly Color Danger = new(157, 67, 48);

    private readonly ITranslationHelper translation;
    private Rectangle Frame => new(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height);
    private readonly WorldTravelModule module;
    private readonly string locationUniqueName;
    private readonly string locationDisplayName;
    private readonly IReadOnlyList<PlaceTileCoordinate> tiles;
    private readonly WorldPlaceBinding? editingBinding;
    private readonly HashSet<string> selectedKnowledge = new(StringComparer.OrdinalIgnoreCase);
    private readonly WorldTravelTextInput nameInput;
    private readonly List<PlaceKnowledgeCategory> categories;
    private readonly IReadOnlyList<WorldKnowledgeBridgeEntry> allOptions;
    private IReadOnlyList<WorldKnowledgeBridgeEntry> options = Array.Empty<WorldKnowledgeBridgeEntry>();
    private readonly PlaceCategoryPicker categoryPicker = new();
    private string selectedColorId = WorldPlaceColors.DefaultId;
    private string selectedCategoryId = "";
    private string name;
    private int knowledgeScroll;
    private string status = "";
    private bool statusIsError;
    private readonly PlaceDeleteConfirmation deleteConfirmation = new();

    public WorldPlaceBindingMenu(
        ITranslationHelper translation,
        WorldTravelModule module,
        string locationUniqueName,
        string locationDisplayName,
        IReadOnlyCollection<PlaceTileCoordinate> tiles,
        string defaultName,
        WorldPlaceBinding? editingBinding = null)
        : base(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height, showUpperRightCloseButton: false)
    {
        this.translation = translation;
        this.module = module;
        this.locationUniqueName = locationUniqueName;
        this.locationDisplayName = string.IsNullOrWhiteSpace(locationDisplayName)
            ? locationUniqueName
            : locationDisplayName;
        this.tiles = tiles?.ToArray() ?? Array.Empty<PlaceTileCoordinate>();
        this.editingBinding = editingBinding;
        this.selectedColorId = WorldPlaceColors.Normalize(editingBinding?.ColorId);
        this.name = (defaultName ?? "").Trim();
        this.categories = module.GetPlaceKnowledgeCategories().ToList();
        this.categoryPicker.Initialize(this.categories.Count);
        this.allOptions = module.GetKnowledgeOptionsForPlaces();
        this.RefreshOptions();
        if (editingBinding is not null)
        {
            foreach (string id in editingBinding.KnowledgeEntryIds)
            {
                if (this.allOptions.Any(option => string.Equals(option.Id, id, StringComparison.OrdinalIgnoreCase)))
                    this.selectedKnowledge.Add(id);
            }
        }
        this.nameInput = new WorldTravelTextInput(
            this.NameInputBounds(this.Frame),
            this.name,
            value => this.name = value,
            maxLength: 60);
    }

    public override void draw(SpriteBatch b)
    {
        this.nameInput.Update();
        Rectangle frame = this.Frame;
        WorldPlaceDialogLayout dialog = WorldPlaceDialogGeometry.Calculate(ToWorldTravelRect(frame));
        Rectangle panel = ToRectangle(dialog.Panel);
        b.Draw(Game1.staminaRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.56f);
        IClickableMenu.drawTextureBox(b, panel.X, panel.Y, panel.Width, panel.Height, Color.White);
        this.DrawText(b, this.T(this.editingBinding is null ? "world-travel.place.heading" : "world-travel.place.edit-heading"), new Vector2(panel.X + 16, panel.Y + 12), Ink, 0.92f);
        string areaText = this.T("world-travel.place.area")
            .Replace("{location}", this.locationDisplayName, StringComparison.Ordinal)
            .Replace("{tiles}", this.tiles.Count.ToString(), StringComparison.Ordinal);
        this.DrawFitText(b, areaText, ToRectangle(dialog.SelectedSummary), MutedInk, 0.68f);
        this.DrawFitText(b, this.T("world-travel.place.name-label"), new Rectangle(panel.X + 16, panel.Y + 34, panel.Width - 32, 20), Ink, 0.72f);
        this.nameInput.Draw(b, this.T("world-travel.place.name-hint"));
        this.DrawCategorySelector(b, dialog);
        this.DrawColorSelector(b, dialog);
        Rectangle list = ToRectangle(dialog.KnowledgeList);
        if (this.options.Count == 0)
        {
            this.DrawFitText(b, this.T("world-travel.place.no-knowledge"), list, MutedInk, 0.72f);
        }
        else
        {
            int visible = dialog.VisibleRows;
            this.knowledgeScroll = Math.Clamp(this.knowledgeScroll, 0, Math.Max(0, this.options.Count - visible));
            for (int row = 0; row < visible; row++)
            {
                int index = this.knowledgeScroll + row;
                if (index >= this.options.Count)
                    break;
                var entry = this.options[index];
                Rectangle rect = ToRectangle(WorldPlaceDialogGeometry.Row(ToWorldTravelRect(list), row));
                bool selected = this.selectedKnowledge.Contains(entry.Id);
                b.Draw(Game1.staminaRect, rect, selected ? new Color(204, 229, 218) : new Color(249, 238, 211));
                this.DrawOutline(b, rect, selected ? Accent : new Color(180, 151, 105), 1);
                string title = string.IsNullOrWhiteSpace(entry.Title) ? entry.Content : entry.Title;
                this.DrawFitText(b, title, new Rectangle(rect.X + 8, rect.Y + 3, rect.Width - 16, 20), Ink, 0.70f);
            }
        }

        string selection = this.T("world-travel.place.selected-knowledge") + ": "
            + (this.selectedKnowledge.Count == 0
                ? this.T("world-travel.label.none")
                : this.selectedKnowledge.Count.ToString());
        this.DrawFitText(b, selection, new Rectangle(panel.X + 16, list.Bottom + 2, panel.Width - 32, 20), MutedInk, 0.68f);
        string statusText = this.deleteConfirmation.IsPending
            ? this.T("world-travel.place.confirm-delete")
            : this.status;
        if (statusText.Length > 0)
        {
            this.DrawFitText(
                b,
                statusText,
                ToRectangle(dialog.Status),
                this.deleteConfirmation.IsPending || this.statusIsError ? Danger : AccentDark,
                0.68f);
        }
        Rectangle deleteButton = ToRectangle(dialog.DeleteButton);
        if (this.editingBinding is not null)
        {
            this.DrawButton(b, deleteButton, this.T("world-travel.place.delete"), true, false);
            this.DrawButton(b, ToRectangle(dialog.AdjustButton), this.T("world-travel.place.adjust"), true, false);
        }
        this.DrawButton(b, ToRectangle(dialog.CancelButton), this.T("world-travel.dialog.cancel"), true, false);
        this.DrawButton(b, ToRectangle(dialog.SaveButton), this.T("world-travel.dialog.save"), true, true);
        this.DrawCategoryDropdown(b, dialog);
        base.draw(b);
        this.drawMouse(b);
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        Rectangle frame = this.Frame;
        WorldPlaceDialogLayout dialog = WorldPlaceDialogGeometry.Calculate(ToWorldTravelRect(frame));
        Rectangle panel = ToRectangle(dialog.Panel);
        if (this.editingBinding is not null && this.deleteConfirmation.IsPending)
        {
            PlaceDeleteClickResult pendingClick = this.deleteConfirmation.Click(
                ToRectangle(dialog.DeleteButton).Contains(x, y));
            if (pendingClick == PlaceDeleteClickResult.Confirmed)
            {
                this.DeleteEditingPlace();
                return;
            }
            if (pendingClick == PlaceDeleteClickResult.Cancelled)
                Game1.playSound("bigDeSelect");
            return;
        }
        if (ToRectangle(dialog.NameInput).Contains(x, y))
        {
            this.categoryPicker.Close();
            this.nameInput.Focus();
            return;
        }
        if (this.nameInput.IsFocused)
            this.nameInput.Blur();
        Rectangle category = ToRectangle(dialog.CategorySelector);
        if (category.Contains(x, y))
        {
            this.ToggleCategoryDropdown(dialog);
            return;
        }
        if (this.categoryPicker.IsOpen)
        {
            this.HandleCategoryDropdownClick(x, y, dialog);
            return;
        }
        Rectangle colorSelector = ToRectangle(dialog.ColorSelector);
        if (colorSelector.Contains(x, y))
        {
            this.HandleColorClick(x, y, dialog);
            return;
        }
        Rectangle list = ToRectangle(dialog.KnowledgeList);
        if (list.Contains(x, y))
        {
            int row = (y - list.Y) / 28;
            int index = this.knowledgeScroll + row;
            if (index >= 0 && index < this.options.Count)
            {
                string id = this.options[index].Id;
                if (!this.selectedKnowledge.Add(id))
                    this.selectedKnowledge.Remove(id);
                Game1.playSound("smallSelect");
            }
            return;
        }

        if (ToRectangle(dialog.CancelButton).Contains(x, y))
        {
            this.Cancel();
            return;
        }
        if (this.editingBinding is not null && ToRectangle(dialog.DeleteButton).Contains(x, y))
        {
            if (this.deleteConfirmation.Click(onDeleteButton: true) == PlaceDeleteClickResult.RequestConfirmation)
            {
                this.nameInput.Blur();
                Game1.playSound("smallSelect");
            }
            return;
        }
        if (this.editingBinding is not null && ToRectangle(dialog.AdjustButton).Contains(x, y))
        {
            this.nameInput.Blur();
            string placeId = this.editingBinding.PlaceId;
            this.exitThisMenu();
            if (!this.module.BeginPlaceShapeEdit(placeId))
                Game1.showRedMessage(this.T("world-travel.place.adjust-failed"));
            return;
        }
        if (ToRectangle(dialog.SaveButton).Contains(x, y))
            this.TrySave();
    }

    public override void receiveScrollWheelAction(int direction)
    {
        WorldPlaceDialogLayout dialog = WorldPlaceDialogGeometry.Calculate(ToWorldTravelRect(this.Frame));
        if (this.categoryPicker.IsOpen)
        {
            this.categoryPicker.Scroll(
                -Math.Sign(direction),
                this.categories.Count,
                WorldPlaceDialogGeometry.CategoryDropdownRows(dialog));
            return;
        }
        this.knowledgeScroll = Math.Clamp(
            this.knowledgeScroll - Math.Sign(direction),
            0,
            Math.Max(0, this.options.Count - dialog.VisibleRows));
    }
    public override void receiveKeyPress(Keys key)
    {
        if (key != Keys.Escape)
            return;
        if (this.categoryPicker.IsOpen)
        {
            this.categoryPicker.Close();
            Game1.playSound("bigDeSelect");
            return;
        }
        this.Cancel();
    }
    public override void emergencyShutDown()
    {
        this.nameInput.Blur();
        base.emergencyShutDown();
    }

    private void Cancel()
    {
        this.nameInput.Blur();
        Game1.playSound("bigDeSelect");
        this.exitThisMenu();
    }

    private void TrySave()
    {
        this.nameInput.Blur();
        string displayName = WorldTravelTextInput.Sanitize(this.name);
        if (displayName.Length == 0)
        {
            this.SetStatus(this.T("world-travel.place.name-required"), true);
            return;
        }
        if (this.selectedKnowledge.Count == 0)
        {
            this.SetStatus(this.T("world-travel.place.knowledge-required"), true);
            return;
        }
        List<string> availableIds = this.allOptions
            .Select(option => option.Id)
            .ToList();
        List<string> knowledgeIds = this.selectedKnowledge
            .Where(id => availableIds.Any(option =>
                string.Equals(option, id, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        PlaceSaveResult result = this.editingBinding is null
            ? this.module.TryCreatePlace(
                this.locationUniqueName,
                this.locationDisplayName,
                displayName,
                this.tiles,
                knowledgeIds,
                this.selectedColorId)
            : this.module.TryUpdatePlace(
                this.editingBinding.PlaceId,
                displayName,
                knowledgeIds,
                this.locationDisplayName,
                this.selectedColorId);
        if (result.Status == PlaceSaveStatus.Saved)
        {
            Game1.playSound("purchase");
            this.exitThisMenu();
            return;
        }
        this.SetStatus(result.Status == PlaceSaveStatus.Overlap
            ? this.T("world-travel.place.overlap")
            : result.Status == PlaceSaveStatus.SaveFailed
                ? this.T("world-travel.place.save-failed")
                : this.T("world-travel.place.invalid"), true);
        Game1.playSound("cancel");
    }

    private void SetStatus(string text, bool error)
    {
        this.status = text;
        this.statusIsError = error;
    }

    private void DeleteEditingPlace()
    {
        if (this.editingBinding is null)
            return;
        this.nameInput.Blur();
        if (!this.module.TryRemovePlace(this.editingBinding.PlaceId))
        {
            this.SetStatus(this.T("world-travel.place.delete-failed"), true);
            Game1.playSound("cancel");
            return;
        }
        Game1.playSound("trashcan");
        this.exitThisMenu();
    }

    private void RefreshOptions()
    {
        if (this.categories.Count == 0)
        {
            this.selectedCategoryId = "";
        }
        else
        {
            int selectedIndex = Math.Clamp(this.categoryPicker.SelectedIndex, 0, this.categories.Count - 1);
            this.selectedCategoryId = this.categories[selectedIndex].Id;
        }
        this.options = this.module.GetKnowledgeOptionsForPlaces(this.selectedCategoryId);
        this.knowledgeScroll = 0;
    }

    private void ToggleCategoryDropdown(WorldPlaceDialogLayout dialog)
    {
        if (this.categories.Count == 0)
            return;
        this.categoryPicker.Toggle(
            this.categories.Count,
            WorldPlaceDialogGeometry.CategoryDropdownRows(dialog));
        Game1.playSound("smallSelect");
    }

    private void HandleCategoryDropdownClick(int x, int y, WorldPlaceDialogLayout dialog)
    {
        WorldTravelRect dropdown = WorldPlaceDialogGeometry.CategoryDropdown(
            dialog,
            this.categories.Count);
        if (!dropdown.Contains(x, y))
        {
            this.categoryPicker.Close();
            Game1.playSound("bigDeSelect");
            return;
        }

        int visibleRows = WorldPlaceDialogGeometry.CategoryDropdownRows(dialog);
        int offset = this.categoryPicker.VisibleOffset(this.categories.Count, visibleRows);
        int row = (y - (dropdown.Y + 3)) / 26;
        int index = offset + row;
        if (row >= 0
            && row < visibleRows
            && this.categoryPicker.Select(index, this.categories.Count))
        {
            this.RefreshOptions();
            Game1.playSound("smallSelect");
        }
    }

    private void DrawCategoryDropdown(SpriteBatch b, WorldPlaceDialogLayout dialog)
    {
        if (!this.categoryPicker.IsOpen || this.categories.Count == 0)
            return;

        int visibleRows = WorldPlaceDialogGeometry.CategoryDropdownRows(dialog);
        int offset = this.categoryPicker.VisibleOffset(this.categories.Count, visibleRows);
        WorldTravelRect dropdown = WorldPlaceDialogGeometry.CategoryDropdown(
            dialog,
            this.categories.Count);
        Rectangle bounds = ToRectangle(dropdown);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X + 3, bounds.Y + 4, bounds.Width, bounds.Height), Color.Black * 0.18f);
        b.Draw(Game1.staminaRect, bounds, new Color(255, 249, 228));
        this.DrawOutline(b, bounds, new Color(153, 112, 63), 1);
        int visible = Math.Min(visibleRows, Math.Max(0, this.categories.Count - offset));
        for (int row = 0; row < visible; row++)
        {
            int index = offset + row;
            Rectangle rowBounds = ToRectangle(WorldPlaceDialogGeometry.CategoryDropdownRow(dropdown, row));
            bool selected = index == this.categoryPicker.SelectedIndex;
            if (selected)
                b.Draw(Game1.staminaRect, rowBounds, new Color(204, 229, 218));
            else if (rowBounds.Contains(Game1.getMouseX(), Game1.getMouseY()))
                b.Draw(Game1.staminaRect, rowBounds, new Color(225, 190, 117) * 0.32f);
            this.DrawFitText(
                b,
                this.CategoryDisplayName(this.categories[index]),
                new Rectangle(rowBounds.X + 8, rowBounds.Y + 2, rowBounds.Width - 16, 20),
                Ink,
                0.70f);
        }
        if (offset > 0)
            this.DrawText(b, "^", new Vector2(bounds.Right - 16, bounds.Y + 4), MutedInk, 0.68f);
        if (offset + visible < this.categories.Count)
            this.DrawText(b, "v", new Vector2(bounds.Right - 16, bounds.Bottom - 20), MutedInk, 0.68f);
    }

    private void DrawCategorySelector(SpriteBatch b, WorldPlaceDialogLayout dialog)
    {
        Rectangle rect = ToRectangle(dialog.CategorySelector);
        b.Draw(Game1.staminaRect, rect, new Color(241, 226, 196));
        this.DrawOutline(b, rect, new Color(170, 140, 93), 1);
        string categoryName = this.categories.Count == 0
            ? this.T("world-knowledge.category.none")
            : this.CategoryDisplayName(this.categories[Math.Clamp(
                this.categoryPicker.SelectedIndex,
                0,
                this.categories.Count - 1)]);
        string label = this.T("world-travel.place.category")
            .Replace("{name}", categoryName, StringComparison.Ordinal)
            + (this.categoryPicker.IsOpen ? " ▲" : " ▼");
        this.DrawFitText(b, label, new Rectangle(rect.X + 8, rect.Y + 3, rect.Width - 16, 22), MutedInk, 0.70f);
    }

    private void DrawColorSelector(SpriteBatch b, WorldPlaceDialogLayout dialog)
    {
        Rectangle rect = ToRectangle(dialog.ColorSelector);
        b.Draw(Game1.staminaRect, rect, new Color(241, 226, 196));
        this.DrawOutline(b, rect, new Color(170, 140, 93), 1);
        this.DrawFitText(
            b,
            this.T("world-travel.place.color"),
            new Rectangle(rect.X + 4, rect.Y + 3, 38, 20),
            MutedInk,
            0.62f);
        int count = WorldPlaceColors.All.Count;
        for (int index = 0; index < count; index++)
        {
            WorldPlaceColorOption option = WorldPlaceColors.All[index];
            Rectangle swatch = ToRectangle(WorldPlaceDialogGeometry.ColorSwatch(
                dialog.ColorSelector,
                index,
                count));
            b.Draw(Game1.staminaRect, swatch, ToXnaColor(option.Rgb));
            bool selected = string.Equals(option.Id, this.selectedColorId, StringComparison.OrdinalIgnoreCase);
            this.DrawOutline(
                b,
                swatch,
                selected ? Ink : new Color(117, 92, 64),
                selected ? 2 : 1);
        }
    }

    private void HandleColorClick(int x, int y, WorldPlaceDialogLayout dialog)
    {
        int count = WorldPlaceColors.All.Count;
        for (int index = 0; index < count; index++)
        {
            WorldTravelRect swatch = WorldPlaceDialogGeometry.ColorSwatch(
                dialog.ColorSelector,
                index,
                count);
            if (!swatch.Contains(x, y))
                continue;
            this.selectedColorId = WorldPlaceColors.All[index].Id;
            Game1.playSound("smallSelect");
            return;
        }
    }

    private static Color ToXnaColor(uint rgb) => new(
        (byte)((rgb >> 16) & 0xFF),
        (byte)((rgb >> 8) & 0xFF),
        (byte)(rgb & 0xFF));
    private string CategoryDisplayName(PlaceKnowledgeCategory category) => category.Id switch
    {
        WorldKnowledgeBridgeCategoryIds.All => this.T("world-knowledge.filter.all"),
        WorldKnowledgeBridgeCategoryIds.Location => this.T("world-knowledge.filter.location"),
        WorldKnowledgeBridgeCategoryIds.Commerce => this.T("world-knowledge.filter.commerce"),
        WorldKnowledgeBridgeCategoryIds.Other => this.T("world-knowledge.filter.other"),
        _ => category.CustomName
    };

    private Rectangle NameInputBounds(Rectangle frame) =>
        ToRectangle(WorldPlaceDialogGeometry.Calculate(ToWorldTravelRect(frame)).NameInput);

    private static Rectangle ToRectangle(WorldTravelRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);
    private static WorldTravelRect ToWorldTravelRect(Rectangle rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    private string T(string key) => this.translation.Get(key).ToString();

    private void DrawText(SpriteBatch b, string text, Vector2 position, Color color, float scale)
    {
        b.DrawString(Game1.smallFont, text, position + new Vector2(1f, 2f), Color.Black * 0.16f, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }

    private void DrawFitText(SpriteBatch b, string text, Rectangle bounds, Color color, float scale)
    {
        if (Game1.smallFont.MeasureString(text).X * scale > bounds.Width)
        {
            string suffix = "...";
            for (int length = text.Length - 1; length > 0; length--)
            {
                string candidate = text[..length].TrimEnd() + suffix;
                if (Game1.smallFont.MeasureString(candidate).X * scale <= bounds.Width)
                {
                    text = candidate;
                    break;
                }
            }
        }
        this.DrawText(b, text, new Vector2(bounds.X, bounds.Y), color, scale);
    }

    private void DrawButton(SpriteBatch b, Rectangle rect, string text, bool enabled, bool accent)
    {
        b.Draw(Game1.staminaRect, rect, accent ? Accent : new Color(232, 211, 167));
        this.DrawOutline(b, rect, accent ? AccentDark : new Color(153, 112, 63), 1);
        if (!enabled)
            return;
        Vector2 size = Game1.smallFont.MeasureString(text) * 0.72f;
        this.DrawText(b, text, new Vector2(rect.Center.X - size.X / 2f, rect.Center.Y - size.Y / 2f), accent ? Color.White : Ink, 0.72f);
    }

    private void DrawOutline(SpriteBatch b, Rectangle rect, Color color, int width)
    {
        b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y, rect.Width, width), color);
        b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Bottom - width, rect.Width, width), color);
        b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y, width, rect.Height), color);
        b.Draw(Game1.staminaRect, new Rectangle(rect.Right - width, rect.Y, width, rect.Height), color);
    }
}
