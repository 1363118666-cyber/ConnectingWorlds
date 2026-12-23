using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

internal enum WorldMapTool { Brush = 0, Eraser = 1, Fill = 2, Line = 3, Rectangle = 4 }
internal enum WorldMapMode { Map = 0, NameDialog = 1, RecolorDialog = 2, ConfirmDelete = 3, KnowledgeDialog = 4 }

/// <summary>Independent travel-journal style map editor app.</summary>
internal sealed partial class WorldMapMenu : IClickableMenu
{
    private static readonly Color Ink = new(72, 51, 33);
    private static readonly Color MutedInk = new(105, 85, 61);
    private static readonly Color Paper = new(250, 242, 219);
    private static readonly Color PaperDark = new(238, 224, 190);
    private static readonly Color Panel = new(246, 232, 201);
    private static readonly Color Highlight = new(224, 188, 111);
    private static readonly Color Accent = new(114, 85, 55);
    private static readonly Color Disabled = new(203, 192, 169);

    private readonly ITranslationHelper translation;
    private readonly WorldMapModule module;
    private readonly WorldMapCamera camera = new();
    private WorldMapLayout layout;
    private WorldMapMode mode;
    private WorldMapTool tool = WorldMapTool.Brush;
    private WorldMapLayer layer = WorldMapLayer.Places;
    private WorldMapDecorationKind decorationKind = WorldMapDecorationKind.Route;
    private string backgroundColor = "bead-20";
    private string decorationColor = "bead-16";
    private WorldMapCell? shapeStart;
    private WorldMapCell? shapeEnd;
    private int selectedPlaceIndex = -1;
    private int placeScroll;
    private int hoverCellX = -1;
    private int hoverCellY = -1;
    private string status = "";
    private bool statusIsError;

    private bool nameDialogCreates;
    private string nameDraft = "";
    private string colorDraft = "bead-01";
    private WorldMapTextInput? nameInput;
    private WorldMapKnowledgeEditorState? knowledgeDraft;
    private WorldKnowledgeBridgeEntry? knowledgeTemplate;
    private WorldMapTextInput? knowledgeTitleInput;
    private WorldMapTextInput? knowledgeKeywordsInput;
    private WorldMapMultilineTextInput? knowledgeContentInput;
    private bool knowledgeEnabled;
    private WorldKnowledgeBridgeMatchMode knowledgeMatchMode;
    private bool knowledgeIsNew;
    private bool knowledgeLinksExisting;

    private bool painting;
    private WorldMapCell? lastPaintCell;
    private bool panning;
    private bool middlePanning;
    private int lastPointerX;
    private int lastPointerY;
    private bool spaceDown;
    private readonly Dictionary<string, WorldMapKnowledgeSnapshot> knowledgeCache = new(StringComparer.Ordinal);
    private bool knowledgeCacheDirty = true;
    private bool closeWithoutSavingConfirmed;

    public WorldMapMenu(ITranslationHelper translation, WorldMapModule module)
        : base(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height, showUpperRightCloseButton: false)
    {
        this.translation = translation;
        this.module = module;
        this.layout = WorldMapLayout.Calculate(Game1.uiViewport.Width, Game1.uiViewport.Height);
        this.camera.Fit(ToScreenRect(this.layout.Canvas));
        if (this.mode == WorldMapMode.KnowledgeDialog && !this.layout.CanShowKnowledgeDialog)
        {
            this.CancelDialog();
            this.SetStatus(this.T("world-map.status.too-small"), true);
            return;
        }
        if (!module.CanPersist)
        {
            this.status = this.T("world-map.status.load-failed");
            this.statusIsError = true;
        }
        else if (module.SaveStatus == WorldMapSaveStatus.SaveFailed)
        {
            this.status = this.T("world-map.status.save-failed");
            this.statusIsError = true;
        }
    }

    public override void draw(SpriteBatch b)
    {
        this.layout = WorldMapLayout.Calculate(Game1.uiViewport.Width, Game1.uiViewport.Height);
        this.UpdatePointerState();
        this.RefreshKnowledgeCache();
        this.DrawBackground(b);
        this.DrawFrame(b);
        this.DrawHeader(b);
        this.DrawLayerBar(b);
        this.DrawToolbar(b);
        this.DrawCanvas(b);
        this.DrawPlaceList(b);
        this.DrawDetails(b);
        this.DrawStatusBar(b);
        this.DrawDialogs(b);

        foreach (WorldMapTextInput input in this.ActiveSingleLineInputs())
            input.Draw(b);
        this.knowledgeContentInput?.Draw(b);

        base.draw(b);
        this.drawMouse(b);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.CommitInputs();
        base.gameWindowSizeChanged(oldBounds, newBounds);
        this.layout = WorldMapLayout.Calculate(newBounds.Width, newBounds.Height);
        this.camera.Fit(ToScreenRect(this.layout.Canvas));
        if (this.mode == WorldMapMode.KnowledgeDialog && !this.layout.CanShowKnowledgeDialog)
        {
            this.CancelDialog();
            this.SetStatus(this.T("world-map.status.too-small"), true);
            return;
        }
        this.RebuildDialogInputs();
    }

    public override void emergencyShutDown()
    {
        this.FinishStroke();
        this.SaveMap();
        this.CommitInputs();
        base.emergencyShutDown();
    }

    private WorldMapPlace? SelectedPlace =>
        this.selectedPlaceIndex >= 0 && this.selectedPlaceIndex < this.module.Map.Places.Count
            ? this.module.Map.Places[this.selectedPlaceIndex]
            : null;

    private void RefreshKnowledgeCache()
    {
        if (!this.knowledgeCacheDirty)
            return;

        this.knowledgeCache.Clear();
        foreach (WorldMapPlace place in this.module.Map.Places)
            this.knowledgeCache[place.PlaceId] = this.module.GetKnowledgeSnapshot(place);
        this.knowledgeCacheDirty = false;
    }
    private WorldMapKnowledgeSnapshot KnowledgeSnapshot(WorldMapPlace place)
    {
        return this.knowledgeCache.TryGetValue(place.PlaceId, out WorldMapKnowledgeSnapshot? snapshot)
            ? snapshot
            : this.module.GetKnowledgeSnapshot(place);
    }

    private bool HasKnowledgeLink => !string.IsNullOrWhiteSpace(this.SelectedPlace?.KnowledgeId);

    private void CloseMenu()
    {
        this.CommitInputs();
        this.FinishStroke();
        if (!this.SaveMap())
        {
            if (!this.closeWithoutSavingConfirmed)
            {
                this.closeWithoutSavingConfirmed = true;
                this.SetStatus(this.T("world-map.status.close-again"), true);
                Game1.playSound("cancel");
                return;
            }

            if (!this.module.DiscardUnsavedChanges())
            {
                this.SetStatus(this.T("world-map.status.save-failed"), true);
                return;
            }
            Game1.playSound("bigDeSelect");
            this.exitThisMenu();
            return;
        }

        Game1.playSound("bigDeSelect");
        this.exitThisMenu();
    }

    private bool SaveMap()
    {
        bool saved = this.module.SaveMap();
        this.status = saved ? this.T("world-map.status.saved") : this.T("world-map.status.save-failed");
        this.statusIsError = !saved;
        return saved;
    }
    private void SetStatus(string text, bool error = false)
    {
        this.status = text ?? "";
        this.statusIsError = error;
    }

    private void SelectPlace(int index)
    {
        if (index < 0 || index >= this.module.Map.Places.Count) return;
        this.knowledgeCacheDirty = true;
        this.selectedPlaceIndex = index;
        this.layer = WorldMapLayer.Places;
        this.EnsureSelectedVisible();
        if (this.statusIsError) this.SetStatus("");
        Game1.playSound("smallSelect");
    }

    private void SelectPlace(string placeId)
    {
        int index = this.module.Map.Places
            .Select((place, i) => (place, i))
            .Where(item => string.Equals(item.place.PlaceId, placeId, StringComparison.Ordinal))
            .Select(item => item.i)
            .FirstOrDefault(-1);
        this.SelectPlace(index);
    }

    private void BeginNameDialogForCreate()
    {
        if (this.module.Map.Places.Count >= WorldMapDocument.MaxPlaces)
        {
            this.SetStatus(this.T("world-map.place.limit"), true);
            return;
        }
        this.nameDialogCreates = true;
        this.nameDraft = "";
        this.colorDraft = FirstFreeColor();
        this.mode = WorldMapMode.NameDialog;
        this.RebuildDialogInputs();
        this.nameInput?.Focus();
        Game1.playSound("smallSelect");
    }

    private void BeginRenameDialog()
    {
        WorldMapPlace? place = this.SelectedPlace;
        if (place is null) return;
        this.nameDialogCreates = false;
        this.nameDraft = place.DisplayName;
        this.mode = WorldMapMode.NameDialog;
        this.RebuildDialogInputs();
        this.nameInput?.Focus();
        Game1.playSound("smallSelect");
    }

    private void BeginRecolorDialog()
    {
        WorldMapPlace? place = this.SelectedPlace;
        if (place is null) return;
        this.colorDraft = place.ColorId;
        this.mode = WorldMapMode.RecolorDialog;
        this.RebuildDialogInputs();
        Game1.playSound("smallSelect");
    }

    private void BeginDeleteDialog()
    {
        if (this.SelectedPlace is null) return;
        this.mode = WorldMapMode.ConfirmDelete;
        this.RebuildDialogInputs();
        Game1.playSound("bigDeSelect");
    }

    private void BeginKnowledgeDialog()
    {
        WorldMapPlace? place = this.SelectedPlace;
        if (place is null)
        {
            this.SetStatus(this.T("world-map.place.select"), true);
            return;
        }
        if (!this.module.IsKnowledgeAvailable)
        {
            this.SetStatus(this.T("world-map.knowledge.unavailable"), true);
            return;
        }

        WorldMapKnowledgeSnapshot current = this.module.GetKnowledgeSnapshot(place);
        if (current.CanRestorePresetLink)
        {
            this.RestorePresetKnowledge(place);
            return;
        }

        if (!this.layout.CanShowKnowledgeDialog)
        {
            this.SetStatus(this.T("world-map.status.too-small"), true);
            return;
        }

        WorldKnowledgeBridgeEntry? existing = this.module.GetKnowledgeEntry(place);
        this.knowledgeLinksExisting = false;
        if (existing is null && string.IsNullOrWhiteSpace(place.KnowledgeId))
        {
            existing = this.module.GetSuggestedKnowledgeEntry(place);
            this.knowledgeLinksExisting = existing is not null;
        }        this.knowledgeIsNew = existing is null;
        this.knowledgeTemplate = existing?.Clone() ?? this.module.BuildNewKnowledge(place);
        this.knowledgeDraft = WorldMapKnowledgeEditorState.FromEntry(this.knowledgeTemplate);
        this.knowledgeEnabled = this.knowledgeTemplate.Enabled;
        this.knowledgeMatchMode = this.knowledgeTemplate.MatchMode;
        this.mode = WorldMapMode.KnowledgeDialog;
        this.RebuildDialogInputs();
        this.knowledgeContentInput?.Focus();
        Game1.playSound("smallSelect");
    }

    private void RestorePresetKnowledge(WorldMapPlace place)
    {
        if (!this.module.TryRestorePresetKnowledge(place))
        {
            this.SetStatus(this.T("world-map.status.save-failed"), true);
            Game1.playSound("cancel");
            return;
        }

        this.knowledgeCacheDirty = true;
        WorldMapKnowledgeSnapshot snapshot = this.module.GetKnowledgeSnapshot(place);
        if (snapshot.Status == WorldMapKnowledgeStatus.Missing)
            this.SetStatus(this.T("world-map.knowledge.missing"), true);
        else
            this.SetStatus(this.T("world-map.status.saved"));
        Game1.playSound("smallSelect");
    }

    private void CancelDialog()
    {
        this.CommitInputs();
        this.mode = WorldMapMode.Map;
        this.nameInput = null;
        this.knowledgeTitleInput = null;
        this.knowledgeKeywordsInput = null;
        this.knowledgeContentInput = null;
        Game1.playSound("bigDeSelect");
    }

    private void RebuildDialogInputs()
    {
        this.CommitInputs();
        this.nameInput = null;
        this.knowledgeTitleInput = null;
        this.knowledgeKeywordsInput = null;
        this.knowledgeContentInput = null;
        if (this.mode == WorldMapMode.NameDialog)
        {
            Rectangle input = ToXna(this.NameDialogInputRect());
            this.nameInput = new WorldMapTextInput(
                this.T("world-map.place.name"), input, this.nameDraft,
                value => this.nameDraft = value,
                WorldMapPlace.MaxDisplayNameLength);
        }
        else if (this.mode == WorldMapMode.KnowledgeDialog)
        {
            Rectangle panel = ToXna(this.KnowledgeDialogPanel());
            this.knowledgeTitleInput = new WorldMapTextInput(
                this.T("world-map.knowledge.field-title"),
                new Rectangle(panel.X + 20, panel.Y + 50, panel.Width - 40, 56),
                this.knowledgeDraft?.Title ?? "",
                value => { if (this.knowledgeDraft != null) this.knowledgeDraft.Title = value; },
                80);
            this.knowledgeContentInput = new WorldMapMultilineTextInput(
                this.T("world-map.knowledge.field-content"),
                new Rectangle(panel.X + 20, panel.Y + 122, panel.Width - 40, 210),
                this.knowledgeDraft?.Content ?? "",
                value => { if (this.knowledgeDraft != null) this.knowledgeDraft.Content = value; },
                Math.Max(WorldKnowledgeBridgeEntry.DefaultMaxChars, (this.knowledgeDraft?.Content ?? "").Length));
            this.knowledgeKeywordsInput = new WorldMapTextInput(
                this.T("world-map.knowledge.field-keywords"),
                new Rectangle(panel.X + 20, panel.Y + 360, panel.Width - 40, 56),
                this.knowledgeDraft?.KeywordsText ?? "",
                value => { if (this.knowledgeDraft != null) this.knowledgeDraft.KeywordsText = value; },
                500);
            this.knowledgeEnabled = this.knowledgeDraft?.Enabled ?? true;
            this.knowledgeMatchMode = this.knowledgeDraft?.MatchMode ?? WorldKnowledgeBridgeMatchMode.Any;
        }
    }

    private IEnumerable<WorldMapTextInput> ActiveSingleLineInputs()
    {
        if (this.nameInput != null) yield return this.nameInput;
        if (this.knowledgeTitleInput != null) yield return this.knowledgeTitleInput;
        if (this.knowledgeKeywordsInput != null) yield return this.knowledgeKeywordsInput;
    }

    private void CommitInputs()
    {
        this.nameInput?.Blur();
        this.knowledgeTitleInput?.Blur();
        this.knowledgeKeywordsInput?.Blur();
        this.knowledgeContentInput?.Blur();
    }

    private bool HasFocusedInput =>
        this.nameInput?.IsFocused == true
        || this.knowledgeTitleInput?.IsFocused == true
        || this.knowledgeKeywordsInput?.IsFocused == true
        || this.knowledgeContentInput?.IsFocused == true;

    private string FirstFreeColor()
    {
        HashSet<string> used = this.module.Map.Places
            .Select(place => place.ColorId)
            .ToHashSet(StringComparer.Ordinal);
        return WorldMapPalette.All.First(color => !used.Contains(color.Id)).Id;
    }

    private string PlaceErrorText(WorldMapPlaceError error)
    {
        return error switch
        {
            WorldMapPlaceError.InvalidName => this.T("world-map.place.name-invalid"),
            WorldMapPlaceError.NameTooLong => this.T("world-map.place.name-too-long"),
            WorldMapPlaceError.DuplicateName => this.T("world-map.place.name-duplicate"),
            WorldMapPlaceError.ColorInUse => this.T("world-map.place.color-in-use"),
            WorldMapPlaceError.PlaceLimit => this.T("world-map.place.limit"),
            _ => this.T("world-map.status.save-failed")
        };
    }

    private string T(string key) => this.translation.Get(key).ToString();
    private string Format(string key, string token, string value) =>
        this.T(key).Replace("{{" + token + "}}", value ?? "", StringComparison.Ordinal);

    private static Rectangle ToXna(WorldMapRect rect) => new(rect.X, rect.Y, Math.Max(0, rect.Width), Math.Max(0, rect.Height));
    private static WorldMapScreenRect ToScreenRect(WorldMapRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);
}