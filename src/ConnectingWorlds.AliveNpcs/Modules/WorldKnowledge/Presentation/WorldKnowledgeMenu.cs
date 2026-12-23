using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Simple list, editor, and preview surface for the World Knowledge app.</summary>
internal sealed class WorldKnowledgeMenu : IClickableMenu
{
    private enum Mode
    {
        List,
        Edit,
        Requires,
        Import,
        RenameFile,
        CategoryManager,
        CategoryName
    }

    private const int RowHeight = 52;
    private const int ListRowsTop = 66;
    private const string ManageCategoryAction = "__manage-category";
    private const string CreateCategoryAction = "__create-category";

    private readonly ITranslationHelper translation;
    private readonly WorldKnowledgeModule module;
    private readonly List<WorldKnowledgeTextInput> inputs = new();

    private List<WorldKnowledgeEntry> entries = new();
    private List<WorldKnowledgeEntry> filteredEntries = new();
    private string categoryFilterId = WorldKnowledgeCategoryIds.All;
    private List<WorldKnowledgeCategoryDefinition> customCategories = new();
    private bool listCategoryMenuOpen;
    private bool editorCategoryMenuOpen;
    private int listCategoryScrollOffset;
    private int editorCategoryScrollOffset;
    private List<WorldKnowledgePresetChoice> presetChoices = new();
    private int selectedPresetIndex = -1;
    private int presetScrollOffset;
    private string presetLocale = "default";
    private WorldKnowledgeEditorDraft? draft;
    private Mode mode = Mode.List;
    private int selectedIndex = -1;
    private int scrollOffset;
    private readonly WorldKnowledgeDeleteConfirmation deleteConfirmation = new();
    private readonly WorldKnowledgeDeleteConfirmation fileDeleteConfirmation = new();
    private readonly WorldKnowledgeDeleteConfirmation categoryDeleteConfirmation = new();
    private Mode categoryReturnMode = Mode.List;
    private string editingCategoryId = "";
    private string categoryName = "";
    private int categoryManagerScrollOffset;
    private int requiresScrollOffset;
    private WorldKnowledgeTextInput? categoryNameInput;
    private WorldKnowledgePresetChoice? renameChoice;
    private string renameName = "";
    private string previewNpc = "";
    private string previewText = "";
    private WorldKnowledgeTextInput? previewNpcInput;
    private WorldKnowledgeTextInput? previewDialogueInput;
    private string status = "";
    private bool statusIsError;

    private Rectangle panel;
    private Rectangle listSurface;
    private Rectangle detailSurface;
    private Rectangle closeButton;
    private Rectangle filterCategoryButton;
    private Rectangle editorCategoryButton;
    private Rectangle requiresButton;
    private Rectangle requiresBackButton;
    private Rectangle categoryManagerCreateButton;
    private Rectangle categoryManagerBackButton;
    private Rectangle categoryNameField;
    private Rectangle categoryNameSaveButton;
    private Rectangle categoryNameCancelButton;
    private Rectangle newButton;
    private Rectangle editButton;
    private Rectangle deleteButton;
    private Rectangle importButton;
    private Rectangle exportButton;
    private Rectangle presetSurface;
    private Rectangle importSelectedButton;
    private Rectangle importCancelButton;
    private Rectangle renameField;
    private Rectangle renameSaveButton;
    private Rectangle renameCancelButton;
    private Rectangle saveButton;
    private Rectangle cancelButton;
    private Rectangle matchToggle;
    private Rectangle enabledToggle;
    private Rectangle titleField;
    private Rectangle contentField;
    private Rectangle keywordsField;
    private Rectangle targetNpcField;
    private Rectangle priorityField;
    private Rectangle previewNpcField;
    private Rectangle previewTextField;

    public WorldKnowledgeMenu(ITranslationHelper translation, WorldKnowledgeModule module)
        : base(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height)
    {
        this.translation = translation;
        this.module = module;
        this.ReloadEntries();
        this.RebuildLayout();
        this.RebuildInputs();
    }

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.staminaRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.55f);
        this.DrawPanel(b);
        this.DrawHeader(b);

        if (this.mode == Mode.Edit)
            this.DrawEditor(b);
        else if (this.mode == Mode.Requires)
            this.DrawRequiresPage(b);
        else if (this.mode == Mode.Import)
            this.DrawImportPage(b);
        else if (this.mode == Mode.RenameFile)
            this.DrawRenameFilePage(b);
        else if (this.mode == Mode.CategoryManager)
            this.DrawCategoryManagerPage(b);
        else if (this.mode == Mode.CategoryName)
            this.DrawCategoryNamePage(b);
        else
            this.DrawListPage(b);

        foreach (WorldKnowledgeTextInput input in this.inputs)
            input.Draw(b);

        if (this.mode == Mode.List && this.listCategoryMenuOpen)
            this.DrawCategoryDropdown(b, atLeft: false);
        else if (this.mode == Mode.Edit && this.editorCategoryMenuOpen)
            this.DrawCategoryDropdown(b, atLeft: true);

        this.DrawButton(b, this.closeButton, this.T("world-knowledge.close"));
        if (this.mode == Mode.Edit)
        {
            this.DrawButton(b, this.saveButton, this.T("world-knowledge.save"));
            this.DrawButton(b, this.cancelButton, this.T("world-knowledge.cancel"));
        }
        else if (this.mode == Mode.List)
        {
            this.DrawButton(b, this.newButton, this.T("world-knowledge.new"));
            this.DrawButton(b, this.editButton, this.T("world-knowledge.edit"));
            this.DrawButton(b, this.deleteButton, this.deleteConfirmation.IsPendingFor(this.SelectedEntry?.Id)
                ? this.T("world-knowledge.confirm-delete")
                : this.T("world-knowledge.delete"));
            this.DrawButton(b, this.importButton, this.T("world-knowledge.presets.import"));
            this.DrawButton(b, this.exportButton, this.T("world-knowledge.presets.export"));
        }

        base.draw(b);
        this.drawMouse(b);
    }
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.closeButton.Contains(x, y))
        {
            this.Close();
            return;
        }

        if (this.mode == Mode.List && this.filterCategoryButton.Contains(x, y))
        {
            this.listCategoryMenuOpen = !this.listCategoryMenuOpen;
            this.editorCategoryMenuOpen = false;
            this.Sound();
            return;
        }

        if (this.mode == Mode.Edit && this.editorCategoryButton.Contains(x, y))
        {
            this.editorCategoryMenuOpen = !this.editorCategoryMenuOpen;
            this.listCategoryMenuOpen = false;
            this.Sound();
            return;
        }

        if (this.mode == Mode.List && this.listCategoryMenuOpen)
        {
            if (this.HandleCategoryDropdownClick(x, y, atLeft: false))
                return;
            this.listCategoryMenuOpen = false;
        }

        if (this.mode == Mode.Edit && this.editorCategoryMenuOpen)
        {
            if (this.HandleCategoryDropdownClick(x, y, atLeft: true))
                return;
            this.editorCategoryMenuOpen = false;
        }

        foreach (WorldKnowledgeTextInput input in this.inputs)
        {
            if (input.Contains(x, y))
            {
                this.FocusInput(input, x, y);
                return;
            }
        }

        this.CommitInputs();
        if (this.mode == Mode.Edit)
            this.HandleEditorClick(x, y);
        else if (this.mode == Mode.Requires)
            this.HandleRequiresClick(x, y);
        else if (this.mode == Mode.Import)
            this.HandleImportClick(x, y);
        else if (this.mode == Mode.RenameFile)
            this.HandleRenameClick(x, y);
        else if (this.mode == Mode.CategoryManager)
            this.HandleCategoryManagerClick(x, y);
        else if (this.mode == Mode.CategoryName)
            this.HandleCategoryNameClick(x, y);
        else
            this.HandleListClick(x, y);

        base.receiveLeftClick(x, y, playSound);
    }
    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape)
        {
            if (this.inputs.Any(input => input.IsFocused))
            {
                this.CommitInputs();
                return;
            }

            if (this.listCategoryMenuOpen || this.editorCategoryMenuOpen)
            {
                this.listCategoryMenuOpen = false;
                this.editorCategoryMenuOpen = false;
                return;
            }

            if (this.mode == Mode.Edit)
                this.CancelEdit();
            else if (this.mode == Mode.Requires)
                this.CloseRequiresPicker();
            else if (this.mode == Mode.Import)
                this.CancelImport();
            else if (this.mode == Mode.RenameFile)
                this.CancelRename();
            else if (this.mode == Mode.CategoryManager)
                this.CloseCategoryManager();
            else if (this.mode == Mode.CategoryName)
                this.CancelCategoryName();
            else
                this.Close();
            return;
        }

        if (key == Keys.Enter && !this.inputs.Any(input => input.IsFocused))
        {
            if (this.mode == Mode.Edit)
                this.SaveEdit();
            else if (this.mode == Mode.RenameFile)
                this.SaveRename();
            else if (this.mode == Mode.CategoryName)
                this.SaveCategoryName();
            return;
        }

        base.receiveKeyPress(key);
    }
    public override void receiveScrollWheelAction(int direction)
    {
        int delta = -Math.Sign(direction);
        if (this.mode == Mode.List && this.listCategoryMenuOpen)
        {
            this.ScrollCategoryDropdown(false, delta * 2);
            return;
        }

        if (this.mode == Mode.Edit && this.editorCategoryMenuOpen)
        {
            this.ScrollCategoryDropdown(true, delta * 2);
            return;
        }

        if (this.mode == Mode.List)
        {
            int visible = this.VisibleRowCount();
            int max = Math.Max(0, this.filteredEntries.Count - visible);
            this.scrollOffset = Math.Clamp(this.scrollOffset + delta * 3, 0, max);
        }
        else if (this.mode == Mode.Requires)
        {
            int visible = this.VisibleRequiresRowCount();
            int max = Math.Max(0, this.RequiresCandidates().Count - visible);
            this.requiresScrollOffset = Math.Clamp(this.requiresScrollOffset + delta * 2, 0, max);
        }
        else if (this.mode == Mode.Import)
        {
            int visible = this.VisiblePresetRowCount();
            int max = Math.Max(0, this.presetChoices.Count - visible);
            this.presetScrollOffset = Math.Clamp(this.presetScrollOffset + delta * 2, 0, max);
        }
        else if (this.mode == Mode.CategoryManager)
        {
            int visible = this.VisibleCategoryManagerRowCount();
            int max = Math.Max(0, this.ManagedCategories().Count - visible);
            this.categoryManagerScrollOffset = Math.Clamp(this.categoryManagerScrollOffset + delta * 2, 0, max);
        }
        else
        {
            WorldKnowledgeTextInput? focused = this.inputs.FirstOrDefault(input => input.IsFocused);
            if (focused != null)
            {
                focused.Scroll(direction);
                return;
            }
        }

        base.receiveScrollWheelAction(direction);
    }
    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.CommitInputs();
        base.gameWindowSizeChanged(oldBounds, newBounds);
        this.RebuildLayout();
        this.RebuildInputs();
    }

    private void ReloadEntries(string? selectId = null)
    {
        this.entries = this.module.GetEntries().ToList();
        this.ReloadCategories();
        this.RefreshFilteredEntries(selectId);
    }

    private void ReloadCategories()
    {
        this.customCategories = this.module.GetCategories()
            .OrderBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (this.categoryFilterId.Length > 0
            && !WorldKnowledgeCategoryService.IsKnownCategoryId(this.BuildCategoryData(), this.categoryFilterId))
        {
            this.categoryFilterId = WorldKnowledgeCategoryIds.All;
        }
    }

    private WorldKnowledgeSaveData BuildCategoryData()
    {
        return new WorldKnowledgeSaveData
        {
            CustomCategories = this.customCategories.Select(category => category.Clone()).ToList()
        };
    }

    private void RefreshFilteredEntries(string? selectId = null)
    {
        this.filteredEntries = WorldKnowledgeCategoryService.Filter(
            this.BuildCategoryData(),
            this.entries,
            this.categoryFilterId);
        int index = selectId == null
            ? this.selectedIndex
            : this.filteredEntries.FindIndex(entry => string.Equals(entry.Id, selectId, StringComparison.OrdinalIgnoreCase));
        this.selectedIndex = this.filteredEntries.Count == 0
            ? -1
            : Math.Clamp(index < 0 ? 0 : index, 0, this.filteredEntries.Count - 1);
        this.ClampScroll();
    }

    private void SetCategoryFilter(string categoryId)
    {
        string normalized = (categoryId ?? "").Trim();
        if (string.Equals(this.categoryFilterId, normalized, StringComparison.OrdinalIgnoreCase))
            return;

        this.categoryFilterId = normalized;
        this.scrollOffset = 0;
        this.deleteConfirmation.Reset();
        this.listCategoryMenuOpen = false;
        this.RefreshFilteredEntries();
        this.Sound();
    }
    private void RebuildLayout()
    {
        int width = Math.Min(1120, Math.Max(760, Game1.uiViewport.Width - 80));
        int height = Math.Min(740, Math.Max(600, Game1.uiViewport.Height - 80));
        this.panel = new Rectangle((Game1.uiViewport.Width - width) / 2, (Game1.uiViewport.Height - height) / 2, width, height);

        const int pad = 28;
        int contentTop = this.panel.Y + 102;
        int contentHeight = this.panel.Height - 176;
        int listWidth = Math.Clamp((this.panel.Width - pad * 3) * 2 / 5, 280, 410);
        this.listSurface = new Rectangle(this.panel.X + pad, contentTop, listWidth, contentHeight);
        this.detailSurface = new Rectangle(this.listSurface.Right + pad, contentTop, this.panel.Right - pad - (this.listSurface.Right + pad), contentHeight);

        this.closeButton = new Rectangle(this.panel.Right - 144, this.panel.Y + 18, 116, 40);
        this.filterCategoryButton = new Rectangle(this.listSurface.X + 10, this.listSurface.Y + 32, this.listSurface.Width - 20, 30);
        const int listButtonGap = 6;
        int listButtonWidth = Math.Max(46, (this.listSurface.Width - listButtonGap * 4) / 5);
        this.newButton = new Rectangle(this.listSurface.X, this.listSurface.Bottom + 8, listButtonWidth, 38);
        this.editButton = new Rectangle(this.newButton.Right + listButtonGap, this.newButton.Y, listButtonWidth, 38);
        this.deleteButton = new Rectangle(this.editButton.Right + listButtonGap, this.newButton.Y, listButtonWidth, 38);
        this.importButton = new Rectangle(this.deleteButton.Right + listButtonGap, this.newButton.Y, listButtonWidth, 38);
        this.exportButton = new Rectangle(this.importButton.Right + listButtonGap, this.newButton.Y, listButtonWidth, 38);
        this.saveButton = new Rectangle(this.detailSurface.Right - 240, this.detailSurface.Bottom + 8, 116, 38);
        this.cancelButton = new Rectangle(this.detailSurface.Right - 116, this.detailSurface.Bottom + 8, 116, 38);
        this.presetSurface = new Rectangle(
            this.listSurface.X,
            this.listSurface.Y,
            this.detailSurface.Right - this.listSurface.X,
            this.listSurface.Height);
        this.importCancelButton = new Rectangle(this.presetSurface.Right - 122, this.presetSurface.Bottom - 46, 112, 36);
        this.importSelectedButton = new Rectangle(this.importCancelButton.X - 132, this.importCancelButton.Y, 122, 36);
        this.renameField = new Rectangle(this.presetSurface.X + 40, this.presetSurface.Y + 96, this.presetSurface.Width - 80, 64);
        this.renameCancelButton = new Rectangle(this.presetSurface.Right - 122, this.presetSurface.Bottom - 46, 112, 36);
        this.renameSaveButton = new Rectangle(this.renameCancelButton.X - 132, this.renameCancelButton.Y, 122, 36);
        this.categoryManagerCreateButton = new Rectangle(this.presetSurface.X + 14, this.presetSurface.Bottom - 46, 150, 36);
        this.categoryManagerBackButton = new Rectangle(this.presetSurface.Right - 122, this.presetSurface.Bottom - 46, 112, 36);
        this.categoryNameField = new Rectangle(this.presetSurface.X + 40, this.presetSurface.Y + 96, this.presetSurface.Width - 80, 64);
        this.categoryNameCancelButton = new Rectangle(this.presetSurface.Right - 122, this.presetSurface.Bottom - 46, 112, 36);
        this.categoryNameSaveButton = new Rectangle(this.categoryNameCancelButton.X - 132, this.categoryNameCancelButton.Y, 122, 36);

        int fieldX = this.detailSurface.X + 16;
        int fieldWidth = this.detailSurface.Width - 32;
        int editorContentHeight = Math.Clamp(this.detailSurface.Height - 300, 96, 156);
        this.titleField = new Rectangle(fieldX, this.detailSurface.Y + 38, fieldWidth, 56);
        this.contentField = new Rectangle(fieldX, this.titleField.Bottom + 8, fieldWidth, editorContentHeight);
        this.keywordsField = new Rectangle(fieldX, this.contentField.Bottom + 8, fieldWidth, 56);
        this.targetNpcField = new Rectangle(fieldX, this.keywordsField.Bottom + 8, fieldWidth, 56);
        this.priorityField = new Rectangle(fieldX, this.targetNpcField.Bottom + 8, 150, 56);
        this.matchToggle = new Rectangle(fieldX + 170, this.priorityField.Y + 8, 150, 40);
        this.enabledToggle = new Rectangle(fieldX + 334, this.priorityField.Y + 8, 130, 40);
        int headerButtonSpace = Math.Max(180, this.detailSurface.Width - 32 - 154);
        int constantGap = 8;
        int categoryWidth = Math.Max(72, Math.Min(194, (headerButtonSpace - constantGap) / 2 + 18));
        int requiresWidth = Math.Max(72, Math.Min(204, headerButtonSpace - constantGap - categoryWidth));
        this.editorCategoryButton = new Rectangle(
            this.detailSurface.Right - 16 - categoryWidth,
            this.detailSurface.Y + 4,
            categoryWidth,
            30);
        this.requiresButton = new Rectangle(
            this.editorCategoryButton.X - constantGap - requiresWidth,
            this.detailSurface.Y + 4,
            requiresWidth,
            30);
        this.requiresBackButton = new Rectangle(
            this.presetSurface.Right - 122,
            this.presetSurface.Bottom - 46,
            112,
            36);

        this.previewNpcField = new Rectangle(fieldX, this.detailSurface.Bottom - 140, Math.Min(280, fieldWidth / 3), 62);
        this.previewTextField = new Rectangle(this.previewNpcField.Right + 12, this.previewNpcField.Y, this.detailSurface.Right - 16 - (this.previewNpcField.Right + 12), 62);
    }

    private void RebuildInputs()
    {
        this.BlurInputs();
        this.inputs.Clear();
        this.previewNpcInput = null;
        this.previewDialogueInput = null;

        if (this.mode == Mode.Edit && this.draft != null)
        {
            this.inputs.Add(new WorldKnowledgeTextInput(
                this.T("world-knowledge.field.title"),
                this.titleField,
                this.draft.Title,
                value => this.draft!.Title = value,
                80));
            int contentInputMax = Math.Max(
                WorldKnowledgeEntry.DefaultMaxChars,
                (this.draft.Content ?? "").Length);
            this.inputs.Add(new WorldKnowledgeTextInput(
                this.T("world-knowledge.field.content"),
                this.contentField,
                this.draft.Content ?? "",
                value => this.draft!.Content = value,
                contentInputMax,
                multiline: true));
            this.inputs.Add(new WorldKnowledgeTextInput(
                this.T("world-knowledge.field.keywords"),
                this.keywordsField,
                this.draft.KeywordsText,
                value => this.draft!.KeywordsText = value,
                500));
            this.inputs.Add(new WorldKnowledgeTextInput(
                this.T("world-knowledge.field.target-npcs"),
                this.targetNpcField,
                this.draft.TargetNpcNamesText,
                value => this.draft!.TargetNpcNamesText = value,
                240));
            this.inputs.Add(new WorldKnowledgeTextInput(
                this.T("world-knowledge.field.priority"),
                this.priorityField,
                this.draft.Priority.ToString(),
                value =>
                {
                    this.draft!.Priority = int.TryParse(value, out int priority) ? Math.Max(0, priority) : 0;
                },
                4));
        }
        else if (this.mode == Mode.RenameFile)
        {
            this.inputs.Add(new WorldKnowledgeTextInput(
                this.T("world-knowledge.presets.new-name"),
                this.renameField,
                this.renameName,
                value => this.renameName = value,
                80));
        }
        else if (this.mode == Mode.CategoryName)
        {
            this.categoryNameInput = new WorldKnowledgeTextInput(
                this.T("world-knowledge.category.name"),
                this.categoryNameField,
                this.categoryName,
                value => this.categoryName = value,
                WorldKnowledgeCategoryService.MaxNameChars);
            this.inputs.Add(this.categoryNameInput);
        }
        else if (this.mode == Mode.List)
        {
            this.previewNpcInput = new WorldKnowledgeTextInput(
                this.T("world-knowledge.preview.npc"),
                this.previewNpcField,
                this.previewNpc,
                value => this.previewNpc = value,
                60);
            this.previewDialogueInput = new WorldKnowledgeTextInput(
                this.T("world-knowledge.preview.input"),
                this.previewTextField,
                this.previewText,
                value => this.previewText = value,
                WorldKnowledgeEntry.DefaultMaxChars);
            this.inputs.Add(this.previewNpcInput);
            this.inputs.Add(this.previewDialogueInput);
        }
    }

    private void DrawPanel(SpriteBatch b)
    {
        IClickableMenu.drawTextureBox(b, this.panel.X, this.panel.Y, this.panel.Width, this.panel.Height, Color.White);
        if (this.mode == Mode.Requires || this.mode == Mode.Import || this.mode == Mode.RenameFile || this.mode == Mode.CategoryManager || this.mode == Mode.CategoryName)
        {
            this.DrawSurface(b, this.presetSurface, new Color(255, 249, 226));
            return;
        }

        this.DrawSurface(b, this.listSurface, new Color(255, 251, 235));
        this.DrawSurface(b, this.detailSurface, new Color(255, 249, 226));
    }

    private void DrawHeader(SpriteBatch b)
    {
        this.DrawText(b, this.T("world-knowledge.title"), new Vector2(this.panel.X + 30, this.panel.Y + 18), new Color(46, 83, 92), 1.25f);
        string state = this.module.IsDialogueInjectionAvailable
            ? this.module.IsDialogueInjectionActive
                ? this.T("world-knowledge.status.active")
                : this.T("world-knowledge.status.inactive")
            : this.T("world-knowledge.status.unavailable");
        this.DrawText(b, state, new Vector2(this.panel.X + 32, this.panel.Y + 58), this.module.IsDialogueInjectionAvailable ? new Color(72, 116, 90) : new Color(170, 79, 53), 0.85f);
        if (!string.IsNullOrWhiteSpace(this.status))
        {
            this.DrawText(
                b,
                this.status,
                new Vector2(this.panel.X + 32, this.panel.Y + 77),
                this.statusIsError ? new Color(172, 69, 49) : new Color(69, 112, 91),
                0.8f);
        }
    }

    private void DrawListPage(SpriteBatch b)
    {
        this.DrawText(b, this.T("world-knowledge.list.heading"), new Vector2(this.listSurface.X + 10, this.listSurface.Y + 10), new Color(46, 83, 92), 1f);
        this.DrawButton(
            b,
            this.filterCategoryButton,
            this.translation.Get(
                "world-knowledge.category.filter-label",
                new { name = this.CategoryDisplayName(this.categoryFilterId) }).ToString() + " ▼");

        if (this.entries.Count == 0)
        {
            this.DrawWrapped(b, this.T("world-knowledge.list.empty"), this.listSurface.X + 10, this.listSurface.Y + ListRowsTop, this.listSurface.Width - 20, new Color(91, 99, 89), 5);
        }
        else if (this.filteredEntries.Count == 0)
        {
            this.DrawWrapped(b, this.T("world-knowledge.list.no-filtered"), this.listSurface.X + 10, this.listSurface.Y + ListRowsTop, this.listSurface.Width - 20, new Color(91, 99, 89), 4);
        }
        else
        {
            int visible = this.VisibleRowCount();
            for (int row = 0; row < visible && this.scrollOffset + row < this.filteredEntries.Count; row++)
            {
                int index = this.scrollOffset + row;
                WorldKnowledgeEntry entry = this.filteredEntries[index];
                Rectangle bounds = new Rectangle(this.listSurface.X + 6, this.listSurface.Y + ListRowsTop + row * RowHeight, this.listSurface.Width - 12, RowHeight - 4);
                if (index == this.selectedIndex)
                {
                    b.Draw(Game1.staminaRect, bounds, new Color(112, 193, 208) * 0.35f);
                    b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Bottom - 2, bounds.Width, 2), new Color(226, 169, 77));
                }

                string title = string.IsNullOrWhiteSpace(entry.Title) ? entry.Content : entry.Title;
                string keywordSummary = string.Join(", ", entry.Keywords.Take(3));
                string sourceLabel = this.SourceLabel(entry);
                string categoryLabel = this.CategoryDisplayName(this.ResolveCategoryId(entry));
                string summary = categoryLabel + " · " + sourceLabel
                    + (keywordSummary.Length == 0
                        ? ""
                        : " · " + (entry.Enabled ? keywordSummary : this.T("world-knowledge.disabled")));
                this.DrawText(b, Fit(title, bounds.Width - 18), new Vector2(bounds.X + 8, bounds.Y + 5), entry.Enabled ? new Color(43, 73, 72) : new Color(126, 119, 104), 0.9f);
                this.DrawText(b, Fit(summary, bounds.Width - 18), new Vector2(bounds.X + 8, bounds.Y + 27), new Color(106, 107, 91), 0.72f);
            }
        }

        WorldKnowledgeEntry? selected = this.SelectedEntry;
        if (selected == null)
        {
            this.DrawWrapped(b, this.T("world-knowledge.detail.empty"), this.detailSurface.X + 16, this.detailSurface.Y + 18, this.detailSurface.Width - 32, new Color(91, 99, 89), 4);
        }
        else
        {
            this.DrawText(b, string.IsNullOrWhiteSpace(selected.Title) ? this.T("world-knowledge.untitled") : selected.Title, new Vector2(this.detailSurface.X + 16, this.detailSurface.Y + 12), new Color(46, 83, 92), 1.08f);
            string meta = $"{this.CategoryDisplayName(this.ResolveCategoryId(selected))} · {this.SourceLabel(selected)} · {(selected.Enabled ? this.T("world-knowledge.on") : this.T("world-knowledge.off"))} · {(selected.MatchMode == WorldKnowledgeMatchMode.All ? this.T("world-knowledge.match.all") : this.T("world-knowledge.match.any"))} · {this.T("world-knowledge.field.priority")}: {selected.Priority}";
            this.DrawText(b, meta, new Vector2(this.detailSurface.X + 16, this.detailSurface.Y + 38), new Color(111, 100, 76), 0.78f);
            int y = this.DrawWrapped(b, selected.Content, this.detailSurface.X + 16, this.detailSurface.Y + 64, this.detailSurface.Width - 32, new Color(48, 66, 74), 4);
            y += 6;
            string keywordLine = this.T("world-knowledge.field.keywords") + ": " + string.Join(", ", selected.Keywords);
            y = this.DrawWrapped(b, keywordLine, this.detailSurface.X + 16, y, this.detailSurface.Width - 32, new Color(73, 96, 92), 2) + 4;
            string targetLine = this.T("world-knowledge.field.target-npcs") + ": " +
                (selected.TargetNpcNames.Count == 0 ? this.T("world-knowledge.targets.all") : string.Join(", ", selected.TargetNpcNames));
            y = this.DrawWrapped(b, targetLine, this.detailSurface.X + 16, y, this.detailSurface.Width - 32, new Color(73, 96, 92), 2) + 8;
            string requiredLine = this.RequiredKnowledgeSummary(selected);
            if (requiredLine.Length > 0 && y + 28 <= this.previewNpcField.Y - 30)
            {
                y = this.DrawWrapped(
                    b,
                    requiredLine,
                    this.detailSurface.X + 16,
                    y,
                    this.detailSurface.Width - 32,
                    new Color(92, 82, 54),
                    1) + 8;
            }
            this.DrawText(b, this.T("world-knowledge.preview.heading"), new Vector2(this.detailSurface.X + 16, y), new Color(46, 83, 92), 0.95f);
            WorldKnowledgeSelection preview = this.module.Preview(this.previewNpcInput?.Value ?? this.previewNpc, this.previewDialogueInput?.Value ?? this.previewText);
            string previewBody = preview.Entries.Count == 0
                ? this.T("world-knowledge.preview.none")
                : preview.PromptBlock;
            int previewLines = Math.Clamp((this.previewNpcField.Y - (y + 30)) / 20, 0, 6);
            this.DrawWrapped(b, previewBody, this.detailSurface.X + 16, y + 24, this.detailSurface.Width - 32, new Color(64, 80, 79), previewLines);
        }

    }
    private void DrawEditor(SpriteBatch b)
    {
        this.DrawText(b, this.T("world-knowledge.edit.heading"), new Vector2(this.detailSurface.X + 16, this.detailSurface.Y + 10), new Color(46, 83, 92), 1.05f);
        this.DrawButton(
            b,
            this.editorCategoryButton,
            this.translation.Get(
                "world-knowledge.category.editor-label",
                new { name = this.CategoryDisplayName(this.draft?.CategoryId ?? WorldKnowledgeCategoryIds.Other) }).ToString() + " ▼");
        this.DrawButton(b, this.matchToggle, this.draft?.MatchMode == WorldKnowledgeMatchMode.All
            ? this.T("world-knowledge.match.all")
            : this.T("world-knowledge.match.any"));
        this.DrawButton(b, this.enabledToggle, this.draft?.Enabled == true
            ? this.T("world-knowledge.on")
            : this.T("world-knowledge.off"));
        this.DrawButton(
            b,
            this.requiresButton,
            this.translation.Get(
                "world-knowledge.requires.button",
                new { count = this.draft?.RequiredKnowledgeIds?.Count ?? 0 }).ToString());
    }

    private void HandleListClick(int x, int y)
    {
        if (this.newButton.Contains(x, y))
        {
            this.deleteConfirmation.Reset();
            this.BeginNew();
            return;
        }

        if (this.importButton.Contains(x, y))
        {
            this.deleteConfirmation.Reset();
            this.BeginImport();
            return;
        }

        if (this.exportButton.Contains(x, y))
        {
            this.deleteConfirmation.Reset();
            this.ExportEntries();
            return;
        }

        if (this.editButton.Contains(x, y) && this.SelectedEntry != null)
        {
            this.deleteConfirmation.Reset();
            this.BeginEdit(this.SelectedEntry);
            return;
        }

        if (this.deleteButton.Contains(x, y) && this.SelectedEntry != null)
        {
            string id = this.SelectedEntry.Id;
            if (!this.deleteConfirmation.Request(id))
            {
                int referencingCount = this.entries.Count(entry =>
                    !string.Equals(entry.Id, id, StringComparison.OrdinalIgnoreCase)
                    && (entry.RequiredKnowledgeIds ?? new List<string>()).Any(requiredId =>
                        string.Equals(requiredId, id, StringComparison.OrdinalIgnoreCase)));
                this.status = referencingCount > 0
                    ? this.translation
                        .Get("world-knowledge.delete.confirm-referenced", new { count = referencingCount })
                        .ToString()
                    : this.T("world-knowledge.delete.confirm");
                this.statusIsError = false;
                return;
            }

            List<WorldKnowledgeEntry> updated = this.entries
                .Where(entry => !string.Equals(entry.Id, id, StringComparison.OrdinalIgnoreCase))
                .Select(entry => entry.Clone())
                .ToList();
            WorldKnowledgeRelationshipRules.RemoveReferences(updated, id);
            if (this.module.ReplaceAndSaveEntries(updated))
            {
                this.status = this.T("world-knowledge.saved");
                this.statusIsError = false;
                this.ReloadEntries();
            }
            else
            {
                this.status = this.T("world-knowledge.save-failed");
                this.statusIsError = true;
            }

            this.deleteConfirmation.Reset();
            return;
        }

        int visible = this.VisibleRowCount();
        int row = (y - (this.listSurface.Y + ListRowsTop)) / RowHeight;
        if (x >= this.listSurface.X
            && x < this.listSurface.Right
            && y >= this.listSurface.Y + ListRowsTop
            && row >= 0
            && row < visible)
        {
            int index = this.scrollOffset + row;
            if (index < this.filteredEntries.Count)
            {
                this.selectedIndex = index;
                this.deleteConfirmation.Reset();
                this.status = "";
                this.Sound();
            }
        }
    }
    private void HandleEditorClick(int x, int y)
    {
        if (this.saveButton.Contains(x, y))
        {
            this.SaveEdit();
            return;
        }

        if (this.cancelButton.Contains(x, y))
        {
            this.CancelEdit();
            return;
        }

        if (this.matchToggle.Contains(x, y) && this.draft != null)
        {
            this.draft.MatchMode = this.draft.MatchMode == WorldKnowledgeMatchMode.All
                ? WorldKnowledgeMatchMode.Any
                : WorldKnowledgeMatchMode.All;
            this.Sound();
            return;
        }

        if (this.enabledToggle.Contains(x, y) && this.draft != null)
        {
            this.draft.Enabled = !this.draft.Enabled;
            this.Sound();
            return;
        }

        if (this.requiresButton.Contains(x, y) && this.draft != null)
        {
            this.BeginRequiresPicker();
        }
    }

    private void BeginRequiresPicker()
    {
        if (this.draft == null)
            return;

        this.mode = Mode.Requires;
        this.requiresScrollOffset = 0;
        this.status = "";
        this.statusIsError = false;
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void CloseRequiresPicker()
    {
        this.mode = Mode.Edit;
        this.requiresScrollOffset = 0;
        this.status = "";
        this.statusIsError = false;
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private List<WorldKnowledgeEntry> RequiresCandidates()
    {
        string currentId = this.draft?.Id?.Trim() ?? "";
        return this.entries
            .Where(entry => !string.Equals(entry.Id, currentId, StringComparison.OrdinalIgnoreCase))
            .OrderBy(entry => this.DisplayNameFor(entry), StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(entry => entry.Id, StringComparer.Ordinal)
            .ToList();
    }

    private int VisibleRequiresRowCount()
    {
        return Math.Max(1, (this.presetSurface.Height - 86 - 92) / 42);
    }

    private Rectangle RequiresRowBounds(int visibleRow)
    {
        return new Rectangle(
            this.presetSurface.X + 10,
            this.presetSurface.Y + 86 + visibleRow * 42,
            this.presetSurface.Width - 20,
            38);
    }

    private void DrawRequiresPage(SpriteBatch b)
    {
        this.DrawText(
            b,
            this.T("world-knowledge.requires.heading"),
            new Vector2(this.presetSurface.X + 14, this.presetSurface.Y + 12),
            new Color(46, 83, 92),
            1.05f);
        this.DrawWrapped(
            b,
            this.T("world-knowledge.requires.hint"),
            this.presetSurface.X + 14,
            this.presetSurface.Y + 40,
            this.presetSurface.Width - 28,
            new Color(111, 100, 76),
            2);

        List<WorldKnowledgeEntry> candidates = this.RequiresCandidates();
        if (candidates.Count == 0)
        {
            this.DrawWrapped(
                b,
                this.T("world-knowledge.requires.none"),
                this.presetSurface.X + 16,
                this.presetSurface.Y + 92,
                this.presetSurface.Width - 32,
                new Color(91, 99, 89),
                3);
        }
        else
        {
            int visible = this.VisibleRequiresRowCount();
            this.requiresScrollOffset = Math.Clamp(
                this.requiresScrollOffset,
                0,
                Math.Max(0, candidates.Count - visible));
            for (int row = 0; row < visible && this.requiresScrollOffset + row < candidates.Count; row++)
            {
                int index = this.requiresScrollOffset + row;
                WorldKnowledgeEntry candidate = candidates[index];
                Rectangle bounds = this.RequiresRowBounds(row);
                bool selected = (this.draft?.RequiredKnowledgeIds ?? new List<string>()).Any(id =>
                    string.Equals(id, candidate.Id, StringComparison.OrdinalIgnoreCase));
                if (bounds.Contains(Game1.getMouseX(), Game1.getMouseY()))
                    b.Draw(Game1.staminaRect, bounds, new Color(226, 169, 77) * 0.18f);
                else if (selected)
                    b.Draw(Game1.staminaRect, bounds, new Color(112, 193, 208) * 0.25f);

                this.DrawText(
                    b,
                    selected ? "[x]" : "[ ]",
                    new Vector2(bounds.X + 10, bounds.Y + 8),
                    selected ? new Color(43, 103, 86) : new Color(120, 112, 96),
                    0.85f);
                this.DrawText(
                    b,
                    Fit(this.DisplayNameFor(candidate), bounds.Width - 58),
                    new Vector2(bounds.X + 44, bounds.Y + 5),
                    candidate.Enabled ? new Color(43, 73, 72) : new Color(126, 119, 104),
                    0.9f);
                string detail = this.CategoryDisplayName(this.ResolveCategoryId(candidate))
                    + (candidate.Enabled ? "" : " · " + this.T("world-knowledge.disabled"));
                this.DrawText(
                    b,
                    Fit(detail, bounds.Width - 58),
                    new Vector2(bounds.X + 44, bounds.Y + 24),
                    new Color(106, 107, 91),
                    0.70f);
            }
        }

        var knownIds = new HashSet<string>(
            this.entries.Select(entry => entry.Id),
            StringComparer.OrdinalIgnoreCase);
        List<string> missing = (this.draft?.RequiredKnowledgeIds ?? new List<string>())
            .Where(id => !knownIds.Contains(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (missing.Count > 0)
        {
            this.DrawWrapped(
                b,
                this.translation.Get(
                    "world-knowledge.requires.missing-note",
                    new { count = missing.Count, ids = string.Join(", ", missing.Take(3)) }).ToString(),
                this.presetSurface.X + 14,
                this.presetSurface.Bottom - 80,
                this.presetSurface.Width - 154,
                new Color(168, 74, 48),
                2);
        }

        this.DrawButton(b, this.requiresBackButton, this.T("world-knowledge.back"));
    }

    private void HandleRequiresClick(int x, int y)
    {
        if (this.requiresBackButton.Contains(x, y))
        {
            this.CloseRequiresPicker();
            return;
        }

        if (this.draft == null)
            return;

        List<WorldKnowledgeEntry> candidates = this.RequiresCandidates();
        int row = (y - (this.presetSurface.Y + 86)) / 42;
        if (row < 0 || row >= this.VisibleRequiresRowCount())
            return;

        int index = this.requiresScrollOffset + row;
        if (index < 0 || index >= candidates.Count)
            return;

        Rectangle bounds = this.RequiresRowBounds(row);
        if (!bounds.Contains(x, y))
            return;

        WorldKnowledgeEntry candidate = candidates[index];
        this.draft.RequiredKnowledgeIds ??= new List<string>();
        int existingIndex = this.draft.RequiredKnowledgeIds.FindIndex(id =>
            string.Equals(id, candidate.Id, StringComparison.OrdinalIgnoreCase));
        if (existingIndex >= 0)
        {
            this.draft.RequiredKnowledgeIds.RemoveAt(existingIndex);
            this.status = "";
            this.statusIsError = false;
            this.Sound();
            return;
        }

        if (WorldKnowledgeRelationshipRules.WouldCreateCycle(this.entries, this.draft.Id, candidate.Id))
        {
            this.status = this.T("world-knowledge.requires.cycle");
            this.statusIsError = true;
            return;
        }

        this.draft.RequiredKnowledgeIds.Add(candidate.Id);
        this.status = "";
        this.statusIsError = false;
        this.Sound();
    }

    private string RequiredKnowledgeSummary(WorldKnowledgeEntry entry)
    {
        List<string> ids = entry.RequiredKnowledgeIds ?? new List<string>();
        if (ids.Count == 0)
            return "";

        var names = new List<string>();
        foreach (string id in ids)
        {
            WorldKnowledgeEntry? target = this.entries.FirstOrDefault(candidate =>
                string.Equals(candidate.Id, id, StringComparison.OrdinalIgnoreCase));
            names.Add(target is null
                ? this.translation
                    .Get("world-knowledge.requires.missing-entry", new { id }).ToString()
                : this.DisplayNameFor(target));
        }

        return this.translation
            .Get("world-knowledge.requires.detail", new { names = string.Join(", ", names) })
            .ToString();
    }

    private string DisplayNameFor(WorldKnowledgeEntry entry)
    {
        if (!string.IsNullOrWhiteSpace(entry.Title))
            return entry.Title;

        string content = (entry.Content ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (content.Length == 0)
            return entry.Id;

        return content.Length <= 80 ? content : content[..80] + "…";
    }

    private List<(string Id, string Name, bool IsAction)> CategoryOptions(bool forEditor)
    {
        var options = new List<(string Id, string Name, bool IsAction)>();
        if (!forEditor)
            options.Add((WorldKnowledgeCategoryIds.All, this.T("world-knowledge.filter.all"), false));

        options.Add((WorldKnowledgeCategoryIds.Location, this.T("world-knowledge.filter.location"), false));
        options.Add((WorldKnowledgeCategoryIds.Commerce, this.T("world-knowledge.filter.commerce"), false));
        options.Add((WorldKnowledgeCategoryIds.Other, this.T("world-knowledge.filter.other"), false));
        options.AddRange(this.customCategories.Select(category => (category.Id, category.Name, false)));
        options.Add((CreateCategoryAction, this.T("world-knowledge.category.new"), true));
        if (!forEditor)
            options.Add((ManageCategoryAction, this.T("world-knowledge.category.manage"), true));
        return options;
    }

    private string CategoryDisplayName(string? categoryId)
    {
        string id = (categoryId ?? "").Trim();
        if (id.Length == 0)
            return this.T("world-knowledge.filter.all");
        if (string.Equals(id, WorldKnowledgeCategoryIds.Location, StringComparison.OrdinalIgnoreCase))
            return this.T("world-knowledge.filter.location");
        if (string.Equals(id, WorldKnowledgeCategoryIds.Commerce, StringComparison.OrdinalIgnoreCase))
            return this.T("world-knowledge.filter.commerce");
        if (string.Equals(id, WorldKnowledgeCategoryIds.Other, StringComparison.OrdinalIgnoreCase))
            return this.T("world-knowledge.filter.other");

        WorldKnowledgeCategoryDefinition? category = this.customCategories.FirstOrDefault(
            item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
        return category?.Name ?? this.T("world-knowledge.filter.other");
    }

    private string ResolveCategoryId(WorldKnowledgeEntry entry)
    {
        return WorldKnowledgeCategoryService.ResolveCategoryId(this.BuildCategoryData(), entry);
    }

    private int VisibleCategoryDropdownRows() => 7;

    private Rectangle CategoryDropdownBounds(int optionCount, bool atLeft)
    {
        Rectangle button = atLeft ? this.editorCategoryButton : this.filterCategoryButton;
        int visible = Math.Min(optionCount, this.VisibleCategoryDropdownRows());
        int width = Math.Max(button.Width, 220);
        int x = Math.Min(button.X, this.panel.Right - 28 - width);
        int height = Math.Max(1, visible) * 32 + 6;
        int y = button.Bottom + 2;
        if (y + height > this.panel.Bottom - 54)
            y = Math.Max(this.panel.Y + 54, this.panel.Bottom - 54 - height);
        return new Rectangle(x, y, width, height);
    }

    private void DrawCategoryDropdown(SpriteBatch b, bool atLeft)
    {
        List<(string Id, string Name, bool IsAction)> options = this.CategoryOptions(atLeft);
        int offset = atLeft ? this.editorCategoryScrollOffset : this.listCategoryScrollOffset;
        offset = Math.Clamp(offset, 0, Math.Max(0, options.Count - this.VisibleCategoryDropdownRows()));
        if (atLeft)
            this.editorCategoryScrollOffset = offset;
        else
            this.listCategoryScrollOffset = offset;

        Rectangle bounds = this.CategoryDropdownBounds(options.Count, atLeft);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X + 3, bounds.Y + 4, bounds.Width, bounds.Height), Color.Black * 0.2f);
        b.Draw(Game1.staminaRect, bounds, new Color(255, 249, 228));
        int visible = Math.Min(this.VisibleCategoryDropdownRows(), Math.Max(0, options.Count - offset));
        for (int row = 0; row < visible; row++)
        {
            int index = offset + row;
            (string id, string name, bool isAction) = options[index];
            Rectangle rowBounds = new Rectangle(bounds.X + 3, bounds.Y + 3 + row * 32, bounds.Width - 6, 30);
            bool selected = !isAction && string.Equals(
                id,
                atLeft ? (this.draft?.CategoryId ?? WorldKnowledgeCategoryIds.Other) : this.categoryFilterId,
                StringComparison.OrdinalIgnoreCase);
            if (selected)
                b.Draw(Game1.staminaRect, rowBounds, new Color(112, 193, 208) * 0.35f);
            else if (rowBounds.Contains(Game1.getMouseX(), Game1.getMouseY()))
                b.Draw(Game1.staminaRect, rowBounds, new Color(226, 169, 77) * 0.22f);
            this.DrawText(
                b,
                Fit(name, rowBounds.Width - 16),
                new Vector2(rowBounds.X + 8, rowBounds.Y + 5),
                isAction ? new Color(150, 91, 41) : new Color(43, 73, 72),
                0.82f);
        }
    }

    private bool HandleCategoryDropdownClick(int x, int y, bool atLeft)
    {
        List<(string Id, string Name, bool IsAction)> options = this.CategoryOptions(atLeft);
        Rectangle bounds = this.CategoryDropdownBounds(options.Count, atLeft);
        if (!bounds.Contains(x, y))
            return false;

        int offset = atLeft ? this.editorCategoryScrollOffset : this.listCategoryScrollOffset;
        int row = (y - (bounds.Y + 3)) / 32;
        int index = offset + row;
        if (row < 0 || index < 0 || index >= options.Count)
            return true;

        (string id, string name, bool isAction) = options[index];
        if (isAction && string.Equals(id, ManageCategoryAction, StringComparison.Ordinal))
        {
            this.BeginCategoryManager();
            return true;
        }

        if (isAction && string.Equals(id, CreateCategoryAction, StringComparison.Ordinal))
        {
            this.BeginCategoryName(atLeft ? Mode.Edit : Mode.List);
            return true;
        }

        if (atLeft)
        {
            if (this.draft != null)
                this.draft.CategoryId = id;
            this.editorCategoryMenuOpen = false;
        }
        else
        {
            this.SetCategoryFilter(id);
        }

        this.Sound();
        return true;
    }

    private void ScrollCategoryDropdown(bool atLeft, int delta)
    {
        List<(string Id, string Name, bool IsAction)> options = this.CategoryOptions(atLeft);
        int max = Math.Max(0, options.Count - this.VisibleCategoryDropdownRows());
        if (atLeft)
            this.editorCategoryScrollOffset = Math.Clamp(this.editorCategoryScrollOffset + delta, 0, max);
        else
            this.listCategoryScrollOffset = Math.Clamp(this.listCategoryScrollOffset + delta, 0, max);
    }

    private List<(string Id, string Name, bool IsBuiltIn)> ManagedCategories()
    {
        var options = new List<(string Id, string Name, bool IsBuiltIn)>
        {
            (WorldKnowledgeCategoryIds.Location, this.T("world-knowledge.filter.location"), true),
            (WorldKnowledgeCategoryIds.Commerce, this.T("world-knowledge.filter.commerce"), true),
            (WorldKnowledgeCategoryIds.Other, this.T("world-knowledge.filter.other"), true)
        };
        options.AddRange(this.customCategories.Select(category => (category.Id, category.Name, false)));
        return options;
    }

    private int VisibleCategoryManagerRowCount()
    {
        return Math.Max(1, (this.presetSurface.Height - 120) / 50);
    }

    private Rectangle CategoryManagerRowBounds(int row)
    {
        return new Rectangle(
            this.presetSurface.X + 10,
            this.presetSurface.Y + 48 + row * 50,
            this.presetSurface.Width - 20,
            44);
    }

    private void DrawCategoryManagerPage(SpriteBatch b)
    {
        this.DrawText(
            b,
            this.T("world-knowledge.category.manage-heading"),
            new Vector2(this.presetSurface.X + 14, this.presetSurface.Y + 12),
            new Color(46, 83, 92),
            1.05f);
        List<(string Id, string Name, bool IsBuiltIn)> categories = this.ManagedCategories();
        int visible = this.VisibleCategoryManagerRowCount();
        int offset = Math.Clamp(
            this.categoryManagerScrollOffset,
            0,
            Math.Max(0, categories.Count - visible));
        this.categoryManagerScrollOffset = offset;
        if (categories.Count == 0)
        {
            this.DrawWrapped(
                b,
                this.T("world-knowledge.category.none"),
                this.presetSurface.X + 16,
                this.presetSurface.Y + 56,
                this.presetSurface.Width - 32,
                new Color(91, 99, 89),
                3);
        }
        else
        {
            for (int row = 0; row < visible && offset + row < categories.Count; row++)
            {
                (string id, string name, bool isBuiltIn) = categories[offset + row];
                Rectangle bounds = this.CategoryManagerRowBounds(row);
                this.DrawText(
                    b,
                    Fit(name, isBuiltIn ? bounds.Width - 20 : bounds.Width - 176),
                    new Vector2(bounds.X + 10, bounds.Y + 4),
                    new Color(43, 73, 72),
                    0.9f);
                string detail = isBuiltIn
                    ? this.T("world-knowledge.category.built-in")
                    : this.translation.Get(
                        "world-knowledge.category.entry-count",
                        new { count = WorldKnowledgeCategoryService.Filter(this.BuildCategoryData(), this.entries, id).Count }).ToString();
                this.DrawText(
                    b,
                    Fit(detail, isBuiltIn ? bounds.Width - 20 : bounds.Width - 176),
                    new Vector2(bounds.X + 10, bounds.Y + 25),
                    new Color(106, 107, 91),
                    0.72f);
                if (!isBuiltIn)
                {
                    this.DrawButton(b, PresetRenameBounds(bounds), this.T("world-knowledge.category.rename"));
                    this.DrawButton(
                        b,
                        PresetDeleteBounds(bounds),
                        this.categoryDeleteConfirmation.IsPendingFor(id)
                            ? this.T("world-knowledge.category.confirm")
                            : this.T("world-knowledge.category.delete"));
                }
            }
        }

        this.DrawButton(b, this.categoryManagerCreateButton, this.T("world-knowledge.category.new"));
        this.DrawButton(b, this.categoryManagerBackButton, this.T("world-knowledge.back"));
    }

    private void HandleCategoryManagerClick(int x, int y)
    {
        if (this.categoryManagerCreateButton.Contains(x, y))
        {
            this.BeginCategoryName(Mode.CategoryManager);
            return;
        }

        if (this.categoryManagerBackButton.Contains(x, y))
        {
            this.CloseCategoryManager();
            return;
        }

        List<(string Id, string Name, bool IsBuiltIn)> categories = this.ManagedCategories();
        int visible = this.VisibleCategoryManagerRowCount();
        int row = (y - (this.presetSurface.Y + 48)) / 50;
        if (x < this.presetSurface.X + 10
            || x >= this.presetSurface.Right - 10
            || y < this.presetSurface.Y + 48
            || row < 0
            || row >= visible)
        {
            return;
        }

        int index = this.categoryManagerScrollOffset + row;
        if (index < 0 || index >= categories.Count)
            return;

        (string id, string name, bool isBuiltIn) = categories[index];
        Rectangle bounds = this.CategoryManagerRowBounds(row);
        if (!isBuiltIn && PresetRenameBounds(bounds).Contains(x, y))
        {
            this.BeginCategoryName(Mode.CategoryManager, id);
            return;
        }

        if (!isBuiltIn && PresetDeleteBounds(bounds).Contains(x, y))
        {
            this.DeleteCategory(id);
        }
    }

    private void DeleteCategory(string id)
    {
        if (!this.categoryDeleteConfirmation.Request(id))
        {
            this.status = this.T("world-knowledge.category.delete-confirm");
            this.statusIsError = false;
            return;
        }

        WorldKnowledgeCategoryMutationResult result = this.module.DeleteCategory(id);
        this.categoryDeleteConfirmation.Reset();
        if (!result.Success)
        {
            this.status = this.CategoryMutationErrorText(result.Status);
            this.statusIsError = true;
            return;
        }

        if (string.Equals(this.categoryFilterId, id, StringComparison.OrdinalIgnoreCase))
            this.categoryFilterId = WorldKnowledgeCategoryIds.All;
        this.ReloadEntries();
        this.status = this.translation
            .Get("world-knowledge.category.deleted", new { count = result.AffectedEntries })
            .ToString();
        this.statusIsError = false;
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void BeginCategoryManager()
    {
        this.listCategoryMenuOpen = false;
        this.editorCategoryMenuOpen = false;
        this.categoryDeleteConfirmation.Reset();
        this.categoryManagerScrollOffset = 0;
        this.mode = Mode.CategoryManager;
        this.status = "";
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void CloseCategoryManager()
    {
        this.categoryDeleteConfirmation.Reset();
        this.mode = Mode.List;
        this.status = "";
        this.ReloadEntries();
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void BeginCategoryName(Mode returnMode, string? categoryId = null)
    {
        this.listCategoryMenuOpen = false;
        this.editorCategoryMenuOpen = false;
        this.categoryReturnMode = returnMode;
        this.editingCategoryId = (categoryId ?? "").Trim();
        this.categoryName = this.customCategories
            .FirstOrDefault(category => string.Equals(category.Id, this.editingCategoryId, StringComparison.OrdinalIgnoreCase))
            ?.Name ?? "";
        this.mode = Mode.CategoryName;
        this.status = "";
        this.RebuildLayout();
        this.RebuildInputs();
        this.categoryNameInput?.Focus();
        this.Sound();
    }

    private void CancelCategoryName()
    {
        this.CommitInputs();
        this.mode = this.categoryReturnMode;
        this.status = "";
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void SaveCategoryName()
    {
        this.CommitInputs();
        string name = (this.categoryName ?? "").Trim();
        WorldKnowledgeCategoryMutationResult result = this.editingCategoryId.Length == 0
            ? this.module.CreateCategory(name)
            : this.module.RenameCategory(this.editingCategoryId, name);
        if (!result.Success)
        {
            this.status = this.CategoryMutationErrorText(result.Status);
            this.statusIsError = true;
            return;
        }

        string resultId = result.Category?.Id ?? this.editingCategoryId;
        bool created = this.editingCategoryId.Length == 0;
        this.ReloadCategories();
        if (created && this.categoryReturnMode == Mode.Edit && this.draft != null)
            this.draft.CategoryId = resultId;
        if (created && this.categoryReturnMode == Mode.List)
            this.categoryFilterId = resultId;
        this.mode = this.categoryReturnMode;
        this.status = created
            ? this.T("world-knowledge.category.created")
            : this.T("world-knowledge.category.renamed");
        this.statusIsError = false;
        this.RefreshFilteredEntries();
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void DrawCategoryNamePage(SpriteBatch b)
    {
        this.DrawText(
            b,
            this.editingCategoryId.Length == 0
                ? this.T("world-knowledge.category.new-heading")
                : this.T("world-knowledge.category.rename-heading"),
            new Vector2(this.presetSurface.X + 14, this.presetSurface.Y + 12),
            new Color(46, 83, 92),
            1.05f);
        this.DrawText(
            b,
            this.T("world-knowledge.category.name-hint"),
            new Vector2(this.presetSurface.X + 16, this.presetSurface.Y + 48),
            new Color(106, 107, 91),
            0.8f);
        this.DrawButton(b, this.categoryNameSaveButton, this.T("world-knowledge.category.save"));
        this.DrawButton(b, this.categoryNameCancelButton, this.T("world-knowledge.cancel"));
    }

    private void HandleCategoryNameClick(int x, int y)
    {
        if (this.categoryNameSaveButton.Contains(x, y))
        {
            this.SaveCategoryName();
            return;
        }

        if (this.categoryNameCancelButton.Contains(x, y))
            this.CancelCategoryName();
    }

    private string CategoryMutationErrorText(WorldKnowledgeCategoryMutationStatus status)
    {
        return status switch
        {
            WorldKnowledgeCategoryMutationStatus.InvalidName => this.T("world-knowledge.category.name-invalid"),
            WorldKnowledgeCategoryMutationStatus.DuplicateName => this.T("world-knowledge.category.name-duplicate"),
            WorldKnowledgeCategoryMutationStatus.BuiltInReadOnly => this.T("world-knowledge.category.built-in-readonly"),
            WorldKnowledgeCategoryMutationStatus.SaveFailed => this.T("world-knowledge.category.save-failed"),
            _ => this.T("world-knowledge.category.operation-failed")
        };
    }
    private void BeginImport()
    {
        WorldKnowledgePresetLoadResult loaded = this.module.GetPresetChoices();
        this.presetChoices = loaded.Choices.ToList();
        this.presetLocale = loaded.Locale;
        this.selectedPresetIndex = this.presetChoices.Count == 0 ? -1 : 0;
        this.presetScrollOffset = 0;
        this.fileDeleteConfirmation.Reset();
        this.renameChoice = null;
        this.mode = Mode.Import;
        this.status = "";
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void CancelImport()
    {
        this.fileDeleteConfirmation.Reset();
        this.renameChoice = null;
        this.mode = Mode.List;
        this.status = "";
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void ImportSelectedPreset()
    {
        if (this.selectedPresetIndex < 0 || this.selectedPresetIndex >= this.presetChoices.Count)
        {
            this.status = this.T("world-knowledge.presets.none");
            this.statusIsError = true;
            return;
        }

        WorldKnowledgePresetChoice choice = this.presetChoices[this.selectedPresetIndex];
        this.fileDeleteConfirmation.Reset();
        WorldKnowledgePresetImportOutcome outcome =
            this.module.ImportPresetAndSave(choice, this.presetLocale);
        if (!outcome.SaveSucceeded)
        {
            this.status = this.T("world-knowledge.presets.save-failed");
            this.statusIsError = true;
            return;
        }

        this.status = this.translation
            .Get("world-knowledge.presets.imported", new { added = outcome.Added, updated = outcome.Updated, skipped = outcome.Skipped })
            .ToString();
        this.statusIsError = false;
        this.mode = Mode.List;
        this.ReloadEntries();
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void ExportEntries()
    {
        WorldKnowledgeExportOutcome outcome = this.module.ExportEntries();
        if (!outcome.HadEntries)
        {
            this.status = this.T("world-knowledge.presets.export-empty");
            this.statusIsError = true;
            return;
        }

        if (!outcome.Succeeded)
        {
            this.status = this.T("world-knowledge.presets.export-failed");
            this.statusIsError = true;
            return;
        }

        this.status = this.translation
            .Get("world-knowledge.presets.exported", new { file = outcome.FileName })
            .ToString();
        this.statusIsError = false;
        this.Sound();
    }
    private void DrawImportPage(SpriteBatch b)
    {
        this.DrawText(
            b,
            this.T("world-knowledge.presets.heading"),
            new Vector2(this.presetSurface.X + 14, this.presetSurface.Y + 12),
            new Color(46, 83, 92),
            1.05f);

        if (this.presetChoices.Count == 0)
        {
            this.DrawWrapped(
                b,
                this.T("world-knowledge.presets.none"),
                this.presetSurface.X + 16,
                this.presetSurface.Y + 56,
                this.presetSurface.Width - 32,
                new Color(91, 99, 89),
                3);
        }
        else
        {
            int visible = this.VisiblePresetRowCount();
            for (int row = 0; row < visible && this.presetScrollOffset + row < this.presetChoices.Count; row++)
            {
                int index = this.presetScrollOffset + row;
                WorldKnowledgePresetChoice choice = this.presetChoices[index];
                Rectangle bounds = this.PresetRowBounds(row);
                if (index == this.selectedPresetIndex)
                {
                    b.Draw(Game1.staminaRect, bounds, new Color(112, 193, 208) * 0.35f);
                    b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Bottom - 2, bounds.Width, 2), new Color(226, 169, 77));
                }

                int textWidth = choice.IsBuiltIn ? bounds.Width - 20 : bounds.Width - 176;
                this.DrawText(
                    b,
                    Fit(choice.DisplayName, textWidth),
                    new Vector2(bounds.X + 10, bounds.Y + 3),
                    new Color(43, 73, 72),
                    0.9f);
                string source = choice.IsBuiltIn
                    ? this.T("world-knowledge.presets.built-in")
                    : this.T("world-knowledge.presets.shared");
                string detail = this.translation
                    .Get("world-knowledge.presets.entry-count", new { count = choice.EntryCount })
                    .ToString();
                this.DrawText(
                    b,
                    Fit($"{source} · {detail} · {choice.FileName}", textWidth),
                    new Vector2(bounds.X + 10, bounds.Y + 24),
                    new Color(106, 107, 91),
                    0.72f);
                if (!choice.IsBuiltIn)
                {
                    this.DrawButton(b, PresetRenameBounds(bounds), this.T("world-knowledge.presets.rename"));
                    this.DrawButton(
                        b,
                        PresetDeleteBounds(bounds),
                        this.fileDeleteConfirmation.IsPendingFor(choice.FullPath)
                            ? this.T("world-knowledge.presets.confirm-delete-file")
                            : this.T("world-knowledge.presets.delete-file"));
                }
            }
        }

        string hint = this.translation
            .Get(
                "world-knowledge.presets.drop-hint",
                new
                {
                    importPath = this.module.GetSharedImportFolder(),
                    exportPath = this.module.GetSharedExportFolder()
                })
            .ToString();
        this.DrawWrapped(
            b,
            hint,
            this.presetSurface.X + 14,
            this.presetSurface.Bottom - 118,
            this.presetSurface.Width - 280,
            new Color(111, 100, 76),
            3);
        this.DrawButton(b, this.importSelectedButton, this.T("world-knowledge.presets.import-selected"));
        this.DrawButton(b, this.importCancelButton, this.T("world-knowledge.cancel"));
    }

    private void HandleImportClick(int x, int y)
    {
        if (this.importCancelButton.Contains(x, y))
        {
            this.CancelImport();
            return;
        }

        if (this.importSelectedButton.Contains(x, y))
        {
            this.ImportSelectedPreset();
            return;
        }

        int row = (y - (this.presetSurface.Y + 48)) / 50;
        if (x >= this.presetSurface.X + 10
            && x < this.presetSurface.Right - 10
            && row >= 0
            && row < this.VisiblePresetRowCount())
        {
            int index = this.presetScrollOffset + row;
            if (index < this.presetChoices.Count)
            {
                WorldKnowledgePresetChoice choice = this.presetChoices[index];
                Rectangle bounds = this.PresetRowBounds(row);
                if (!choice.IsBuiltIn && PresetRenameBounds(bounds).Contains(x, y))
                {
                    this.BeginRename(choice);
                    return;
                }

                if (!choice.IsBuiltIn && PresetDeleteBounds(bounds).Contains(x, y))
                {
                    this.DeletePresetFile(choice);
                    return;
                }

                this.selectedPresetIndex = index;
                this.fileDeleteConfirmation.Reset();
                this.status = "";
                this.Sound();
            }
        }
    }
    private void BeginRename(WorldKnowledgePresetChoice choice)
    {
        if (choice.IsBuiltIn)
            return;

        this.renameChoice = choice;
        this.renameName = choice.Pack.Name;
        this.fileDeleteConfirmation.Reset();
        this.mode = Mode.RenameFile;
        this.status = "";
        this.RebuildLayout();
        this.RebuildInputs();
        this.inputs.FirstOrDefault()?.Focus();
        this.Sound();
    }

    private void CancelRename()
    {
        this.CommitInputs();
        this.mode = Mode.Import;
        this.renameChoice = null;
        this.status = "";
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void SaveRename()
    {
        this.CommitInputs();
        if (this.renameChoice == null)
        {
            this.CancelRename();
            return;
        }

        if (string.IsNullOrWhiteSpace(this.renameName))
        {
            this.status = this.T("world-knowledge.presets.rename-empty");
            this.statusIsError = true;
            return;
        }

        string path = this.renameChoice.FullPath;
        if (!this.module.RenameSharedPreset(this.renameChoice, this.renameName))
        {
            this.status = this.T("world-knowledge.presets.rename-failed");
            this.statusIsError = true;
            return;
        }

        string renamedTo = this.renameName.Trim();
        this.mode = Mode.Import;
        this.renameChoice = null;
        this.status = this.translation
            .Get("world-knowledge.presets.renamed", new { name = renamedTo })
            .ToString();
        this.statusIsError = false;
        this.ReloadPresetChoices(path);
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void DeletePresetFile(WorldKnowledgePresetChoice choice)
    {
        if (choice.IsBuiltIn)
            return;

        if (!this.fileDeleteConfirmation.Request(choice.FullPath))
        {
            this.status = this.T("world-knowledge.presets.confirm-delete-file-status");
            this.statusIsError = false;
            return;
        }

        bool deleted = this.module.DeleteSharedPreset(choice);
        this.fileDeleteConfirmation.Reset();
        if (!deleted)
        {
            this.status = this.T("world-knowledge.presets.delete-file-failed");
            this.statusIsError = true;
            return;
        }

        this.status = this.translation
            .Get("world-knowledge.presets.deleted-file", new { file = choice.FileName })
            .ToString();
        this.statusIsError = false;
        this.ReloadPresetChoices();
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void ReloadPresetChoices(string? selectPath = null)
    {
        WorldKnowledgePresetLoadResult loaded = this.module.GetPresetChoices();
        this.presetChoices = loaded.Choices.ToList();
        this.presetLocale = loaded.Locale;
        this.selectedPresetIndex = -1;
        if (this.presetChoices.Count > 0)
        {
            int index = selectPath == null
                ? -1
                : this.presetChoices.FindIndex(
                    choice => string.Equals(choice.FullPath, selectPath, StringComparison.OrdinalIgnoreCase));
            this.selectedPresetIndex = index < 0 ? 0 : index;
        }

        this.presetScrollOffset = Math.Clamp(
            this.presetScrollOffset,
            0,
            Math.Max(0, this.presetChoices.Count - this.VisiblePresetRowCount()));
    }

    private Rectangle PresetRowBounds(int row)
    {
        return new Rectangle(
            this.presetSurface.X + 10,
            this.presetSurface.Y + 48 + row * 50,
            this.presetSurface.Width - 20,
            44);
    }

    private static Rectangle PresetRenameBounds(Rectangle row)
    {
        return new Rectangle(row.Right - 154, row.Y + 6, 76, 32);
    }

    private static Rectangle PresetDeleteBounds(Rectangle row)
    {
        return new Rectangle(row.Right - 72, row.Y + 6, 62, 32);
    }

    private void DrawRenameFilePage(SpriteBatch b)
    {
        this.DrawText(
            b,
            this.T("world-knowledge.presets.rename-heading"),
            new Vector2(this.presetSurface.X + 14, this.presetSurface.Y + 12),
            new Color(46, 83, 92),
            1.05f);
        string fileName = this.renameChoice?.FileName ?? "";
        this.DrawText(
            b,
            Fit(fileName, this.presetSurface.Width - 28),
            new Vector2(this.presetSurface.X + 16, this.presetSurface.Y + 48),
            new Color(106, 107, 91),
            0.8f);
        this.DrawButton(b, this.renameSaveButton, this.T("world-knowledge.presets.save-rename"));
        this.DrawButton(b, this.renameCancelButton, this.T("world-knowledge.cancel"));
    }

    private void HandleRenameClick(int x, int y)
    {
        if (this.renameSaveButton.Contains(x, y))
        {
            this.SaveRename();
            return;
        }

        if (this.renameCancelButton.Contains(x, y))
            this.CancelRename();
    }
    private void BeginNew()
    {
        this.draft = new WorldKnowledgeEditorDraft
        {
            CategoryId = WorldKnowledgeCategoryIds.Other
        };
        this.mode = Mode.Edit;
        this.status = "";
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void BeginEdit(WorldKnowledgeEntry entry)
    {
        this.draft = WorldKnowledgeEditorDraft.FromEntry(entry);
        if (string.IsNullOrWhiteSpace(this.draft.CategoryId))
            this.draft.CategoryId = this.ResolveCategoryId(entry);
        this.mode = Mode.Edit;
        this.status = "";
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void SaveEdit()
    {
        this.CommitInputs();
        WorldKnowledgeDraftError draftError =
            this.draft?.Validate() ?? WorldKnowledgeDraftError.MissingContent;
        if (this.draft == null || !this.draft.TryCreateEntry(out WorldKnowledgeEntry? entry))
        {
            this.status = draftError switch
            {
                WorldKnowledgeDraftError.MissingKeywords => this.T("world-knowledge.validation.keywords"),
                WorldKnowledgeDraftError.ContentTooLong => this.translation
                    .Get(
                        "world-knowledge.validation.content-too-long",
                        new { max = WorldKnowledgeEntry.DefaultMaxChars })
                    .ToString(),
                _ => this.T("world-knowledge.validation.content")
            };
            this.statusIsError = true;
            return;
        }

        List<WorldKnowledgeEntry> updated = this.entries
            .Where(existing => !string.Equals(existing.Id, entry!.Id, StringComparison.OrdinalIgnoreCase))
            .ToList();
        updated.Add(entry!);
        if (!this.module.ReplaceAndSaveEntries(updated))
        {
            this.status = this.T("world-knowledge.save-failed");
            this.statusIsError = true;
            return;
        }

        if (this.categoryFilterId.Length > 0
            && !string.Equals(this.ResolveCategoryId(entry!), this.categoryFilterId, StringComparison.OrdinalIgnoreCase))
        {
            this.categoryFilterId = WorldKnowledgeCategoryIds.All;
        }

        this.mode = Mode.List;
        this.draft = null;
        this.status = this.T("world-knowledge.saved");
        this.statusIsError = false;
        this.ReloadEntries(entry!.Id);
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void CancelEdit()
    {
        this.CommitInputs();
        this.mode = Mode.List;
        this.draft = null;
        this.status = "";
        this.RebuildLayout();
        this.RebuildInputs();
        this.Sound();
    }

    private void Close()
    {
        this.CommitInputs();
        this.Sound();
        this.exitThisMenu();
    }

    private void FocusInput(WorldKnowledgeTextInput target, int x, int y)
    {
        foreach (WorldKnowledgeTextInput input in this.inputs)
        {
            if (!ReferenceEquals(input, target))
                input.Blur();
        }

        target.Focus(x, y);
    }

    private void CommitInputs()
    {
        foreach (WorldKnowledgeTextInput input in this.inputs)
            input.Blur();
    }

    private void BlurInputs()
    {
        foreach (WorldKnowledgeTextInput input in this.inputs)
            input.Blur();
    }

    private WorldKnowledgeEntry? SelectedEntry =>
        this.selectedIndex >= 0 && this.selectedIndex < this.filteredEntries.Count
            ? this.filteredEntries[this.selectedIndex]
            : null;

    private int VisibleRowCount()
    {
        return Math.Max(1, (this.listSurface.Height - ListRowsTop) / RowHeight);
    }

    private int VisiblePresetRowCount()
    {
        return Math.Max(1, (this.presetSurface.Height - 140) / 50);
    }
    private void ClampScroll()
    {
        this.scrollOffset = Math.Clamp(this.scrollOffset, 0, Math.Max(0, this.filteredEntries.Count - this.VisibleRowCount()));
    }
    private void DrawButton(SpriteBatch b, Rectangle bounds, string text)
    {
        bool hovered = bounds.Contains(Game1.getMouseX(), Game1.getMouseY());
        Color outer = new Color(61, 133, 148);
        Color fill = hovered ? new Color(229, 247, 249) : new Color(255, 249, 228);
        Color gold = new Color(226, 169, 77);
        b.Draw(Game1.staminaRect, bounds, outer);
        Rectangle inner = new Rectangle(bounds.X + 2, bounds.Y + 2, Math.Max(1, bounds.Width - 4), Math.Max(1, bounds.Height - 4));
        b.Draw(Game1.staminaRect, inner, fill);
        b.Draw(Game1.staminaRect, new Rectangle(inner.X, inner.Y, inner.Width, 2), gold);
        b.Draw(Game1.staminaRect, new Rectangle(inner.X, inner.Bottom - 2, inner.Width, 2), new Color(177, 126, 55));
        float scale = FitScale(text, bounds.Width - 14, bounds.Height - 10, 0.9f);
        Vector2 size = Game1.smallFont.MeasureString(text) * scale;
        this.DrawText(b, text, new Vector2(bounds.Center.X - size.X / 2f, bounds.Center.Y - size.Y / 2f - 1f), new Color(36, 83, 93), scale);
    }

    private void DrawSurface(SpriteBatch b, Rectangle bounds, Color color)
    {
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X + 3, bounds.Y + 4, bounds.Width, bounds.Height), Color.Black * 0.12f);
        b.Draw(Game1.staminaRect, bounds, color);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Y, bounds.Width, 2), new Color(110, 190, 199) * 0.8f);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Bottom - 2, bounds.Width, 2), new Color(226, 169, 77) * 0.7f);
    }

    private void DrawText(SpriteBatch b, string text, Vector2 position, Color color, float scale)
    {
        b.DrawString(Game1.smallFont, text, position + new Vector2(1f, 2f), Color.Black * 0.18f, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }

    private int DrawWrapped(SpriteBatch b, string? text, int x, int y, int width, Color color, int maxLines)
    {
        int lineHeight = 20;
        int drawn = 0;
        foreach (string line in Wrap(text ?? "", width, 0.82f))
        {
            if (drawn >= maxLines)
                break;
            this.DrawText(b, line, new Vector2(x, y), color, 0.82f);
            y += lineHeight;
            drawn++;
        }

        return y;
    }

    private static IEnumerable<string> Wrap(string text, int width, float scale)
    {
        return WorldKnowledgeTextWrap.Wrap(
            text,
            value => Game1.smallFont.MeasureString(value).X * scale,
            width);
    }

    private static float FitScale(string text, int width, int height, float preferred)
    {
        Vector2 size = Game1.smallFont.MeasureString(text);
        float horizontal = size.X <= 0 ? preferred : width / size.X;
        float vertical = size.Y <= 0 ? preferred : height / size.Y;
        return Math.Max(0.55f, Math.Min(preferred, Math.Min(horizontal, vertical)));
    }

    private static string Fit(string text, int width)
    {
        if (Game1.smallFont.MeasureString(text).X * 0.9f <= width)
            return text;

        string result = text;
        while (result.Length > 1 && Game1.smallFont.MeasureString(result + "…").X * 0.9f > width)
            result = result[..^1];
        return result + "…";
    }

    private string SourceLabel(WorldKnowledgeEntry entry)
    {
        string source = (entry.SourcePresetId ?? "").Trim();
        string id = (entry.Id ?? "").Trim();
        if (IsSource(source, "world-channel-locations"))
            return this.T("world-knowledge.source.channel-locations");
        if (IsSource(source, "world-map")
            || (source.Length == 0 && id.StartsWith("world-map.location.", StringComparison.OrdinalIgnoreCase)))
        {
            return this.T("world-knowledge.source.world-map");
        }

        if (IsSource(source, "world-commerce")
            || (source.Length == 0 && id.StartsWith("world-commerce.product.", StringComparison.OrdinalIgnoreCase)))
        {
            return this.T("world-knowledge.source.world-commerce");
        }

        return this.T("world-knowledge.source.other");
    }

    private static bool IsSource(string source, string root)
    {
        return string.Equals(source, root, StringComparison.OrdinalIgnoreCase)
            || source.StartsWith(root + ".", StringComparison.OrdinalIgnoreCase);
    }

    private string T(string key)
    {
        return this.translation.Get(key).ToString();
    }

    private void Sound()
    {
        Game1.playSound("smallSelect");
    }
}