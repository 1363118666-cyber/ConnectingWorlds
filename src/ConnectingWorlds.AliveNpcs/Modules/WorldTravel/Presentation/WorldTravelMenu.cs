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

internal enum WorldTravelTab
{
    Destinations = 0,
    Tickets = 1,
    Places = 2
}

internal enum WorldTravelDialogMode
{
    None = 0,
    Rename = 1,
    Knowledge = 2,
    PurchaseConfirmation = 3
}

internal sealed class WorldTravelMenu : IClickableMenu
{
    private static readonly Color Ink = new(63, 43, 29);
    private static readonly Color MutedInk = new(108, 83, 61);
    private static readonly Color Paper = new(250, 241, 218);
    private static readonly Color Panel = new(241, 226, 196);
    private static readonly Color Highlight = new(225, 190, 117);
    private static readonly Color Accent = new(38, 126, 123);
    private static readonly Color AccentDark = new(25, 82, 82);
    private static readonly Color Danger = new(157, 67, 48);
    private static readonly Color Disabled = new(205, 194, 172);

    private readonly ITranslationHelper translation;
    private readonly WorldTravelModule module;
    private readonly HashSet<string> selectedCompanions = new(StringComparer.OrdinalIgnoreCase);
    private WorldTravelTab tab;
    private int selectedDestinationIndex = -1;
    private int selectedTicketIndex = -1;
    private int selectedPlaceIndex = -1;
    private int destinationScroll;
    private int ticketScroll;
    private int placeScroll;
    private int placeKnowledgeScroll;
    private readonly PlaceDeleteConfirmation placeDeleteConfirmation = new();
    private string placeStatus = "";
    private bool placeStatusIsError;
    private int companionScroll;
    private string status = "";
    private bool statusIsError;
    private WorldTravelDialogMode dialogMode;
    private WorldTravelTextInput? companionSearchInput;
    private string companionSearch = "";
    private string companionSearchInputKey = "";
    private WorldTravelTextInput? renameInput;
    private string renameDraft = "";
    private string renameInputKey = "";
    private string dialogStatus = "";
    private int knowledgeScroll;
    private IReadOnlyList<WorldKnowledgeBridgeEntry> knowledgeOptions = Array.Empty<WorldKnowledgeBridgeEntry>();
    private TravelDepartureSelection? purchaseSelection;

    public WorldTravelMenu(ITranslationHelper translation, WorldTravelModule module)
        : base(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height, showUpperRightCloseButton: false)
    {
        this.translation = translation;
        this.module = module;
        this.selectedDestinationIndex = this.module.Catalog.Destinations.Count > 0 ? 0 : -1;
        this.selectedTicketIndex = this.module.SaveData.Orders.Count > 0 ? 0 : -1;
        this.selectedPlaceIndex = this.Places.Count > 0 ? 0 : -1;
        if (this.module.LoadError.Length > 0)
            this.SetStatus(this.T("world-travel.status.load-failed"), true);
        else if (this.module.Catalog.Destinations.Count == 0)
            this.SetStatus(this.T("world-travel.status.no-destinations"));
    }

    public override void draw(SpriteBatch b)
    {
        Rectangle frame = this.Frame;
        this.EnsureCompanionSearchInput();
        this.companionSearchInput?.Update();
        this.EnsureRenameInput();

        this.DrawBackground(b);
        IClickableMenu.drawTextureBox(b, frame.X, frame.Y, frame.Width, frame.Height, Color.White);
        this.DrawHeader(b, frame);
        this.DrawTabs(b, frame);
        if (this.tab == WorldTravelTab.Destinations)
            this.DrawDestinationsTab(b, frame);
        else if (this.tab == WorldTravelTab.Tickets)
            this.DrawTicketsTab(b, frame);
        else
            this.DrawPlacesTab(b, frame);
        this.DrawBottomBar(b, frame);
        base.draw(b);
        this.DrawDialog(b, frame);
        this.drawMouse(b);
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        Rectangle frame = this.Frame;
        if (this.dialogMode != WorldTravelDialogMode.None)
        {
            this.HandleDialogClick(x, y, frame);
            return;
        }

        if (this.tab == WorldTravelTab.Places
            && this.placeDeleteConfirmation.IsPending
            && !this.PlaceDeleteButton(frame).Contains(x, y))
        {
            this.placeDeleteConfirmation.Click(onDeleteButton: false);
            this.placeStatus = "";
            this.placeStatusIsError = false;
        }

        if (this.CloseButton(frame).Contains(x, y))
        {
            this.CloseMenu();
            return;
        }

        if (this.DestinationsTab(frame).Contains(x, y))
        {
            this.BlurCompanionSearch();
            this.tab = WorldTravelTab.Destinations;
            Game1.playSound("smallSelect");
            return;
        }
        if (this.TicketsTab(frame).Contains(x, y))
        {
            this.BlurCompanionSearch();
            this.tab = WorldTravelTab.Tickets;
            Game1.playSound("smallSelect");
            return;
        }
        if (this.PlacesTab(frame).Contains(x, y))
        {
            this.BlurCompanionSearch();
            this.tab = WorldTravelTab.Places;
            this.placeKnowledgeScroll = 0;
            Game1.playSound("smallSelect");
            return;
        }

        if (this.tab == WorldTravelTab.Destinations)
        {
            if (this.TryFocusCompanionSearch(x, y))
                return;
            if (this.companionSearchInput?.IsFocused == true)
                this.BlurCompanionSearch();

            if (this.TryClickDestinationRow(x, y, frame))
                return;
            if (this.RenameButton(frame).Contains(x, y))
            {
                this.OpenRenameDialog();
                return;
            }
            if (this.KnowledgeButton(frame).Contains(x, y))
            {
                this.OpenKnowledgeDialog();
                return;
            }
            if (this.BuyButton(frame).Contains(x, y))
            {
                this.OpenPurchaseDialog();
                return;
            }
            if (this.TryClickCompanion(x, y, frame))
                return;
        }
        else if (this.tab == WorldTravelTab.Tickets)
        {
            if (this.TryClickTicketRow(x, y, frame))
                return;
            if (this.CancelButton(frame).Contains(x, y))
            {
                this.CancelSelectedTicket();
                return;
            }
        }
        else
        {
            if (this.PlaceDeleteButton(frame).Contains(x, y))
            {
                this.HandlePlaceDeleteClick();
                return;
            }
            if (this.TryClickPlaceRow(x, y, frame))
            {
                this.placeStatus = "";
                this.placeStatusIsError = false;
                return;
            }
        }
    }
    public override void receiveScrollWheelAction(int direction)
    {
        if (this.dialogMode == WorldTravelDialogMode.Knowledge)
        {
            int rowCount = this.knowledgeOptions.Count;
            int visible = this.KnowledgeRowsVisible();
            this.knowledgeScroll = Math.Clamp(
                this.knowledgeScroll - Math.Sign(direction),
                0,
                Math.Max(0, rowCount - visible));
            return;
        }
        if (this.dialogMode is WorldTravelDialogMode.Rename or WorldTravelDialogMode.PurchaseConfirmation)
            return;

        Rectangle frame = this.Frame;
        if (this.tab == WorldTravelTab.Destinations)
        {
            IReadOnlyList<TravelCompanionOption> companions = this.FilteredCompanions;
            int capacity = WorldTravelMenuGeometry.CompanionCapacity(this.Layout.Details, this.Compact);
            if (this.CompanionArea(frame).Contains(Game1.getMouseX(), Game1.getMouseY()))
            {
                this.companionScroll = TravelCompanionPaging.ClampScroll(
                    this.companionScroll - Math.Sign(direction),
                    companions.Count,
                    capacity);
                return;
            }

            this.destinationScroll = Math.Clamp(
                this.destinationScroll - Math.Sign(direction) * 2,
                0,
                Math.Max(0, this.module.Catalog.Destinations.Count - this.VisibleRows(frame)));
        }
        else if (this.tab == WorldTravelTab.Tickets)
        {
            this.ticketScroll = Math.Clamp(
                this.ticketScroll - Math.Sign(direction) * 2,
                0,
                Math.Max(0, this.module.SaveData.Orders.Count - this.VisibleRows(frame)));
        }
        else
        {
            if (this.placeDeleteConfirmation.IsPending)
            {
                this.placeDeleteConfirmation.Click(onDeleteButton: false);
                this.placeStatus = "";
                this.placeStatusIsError = false;
            }
            this.ScrollPlacesTab(direction);
        }
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape)
        {
            if (this.tab == WorldTravelTab.Places && this.placeDeleteConfirmation.IsPending)
            {
                this.placeDeleteConfirmation.Click(onDeleteButton: false);
                this.placeStatus = "";
                this.placeStatusIsError = false;
                Game1.playSound("bigDeSelect");
                return;
            }
            if (this.dialogMode != WorldTravelDialogMode.None)
            {
                this.CloseDialog();
                Game1.playSound("bigDeSelect");
                return;
            }

            this.CloseMenu();
        }
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.BlurAllInputs();
        this.companionSearchInput = null;
        this.companionSearchInputKey = "";
        this.renameInput = null;
        this.renameInputKey = "";
        base.gameWindowSizeChanged(oldBounds, newBounds);
    }

    public override void emergencyShutDown()
    {
        this.BlurAllInputs();
        base.emergencyShutDown();
    }
    private WorldTravelMenuLayout Layout =>
        WorldTravelMenuGeometry.Calculate(Game1.uiViewport.Width, Game1.uiViewport.Height);

    private bool Compact => this.Layout.Compact;

    private Rectangle Frame => ToRectangle(this.Layout.Frame);

    private Rectangle CloseButton(Rectangle frame)
    {
        WorldTravelRect header = this.Layout.Header;
        return new Rectangle(header.Right - 44, header.Y + (header.Height - 32) / 2, 32, 32);
    }
    private Rectangle DestinationsTab(Rectangle frame) => ToRectangle(this.Layout.DestinationsTab);
    private Rectangle TicketsTab(Rectangle frame) => ToRectangle(this.Layout.TicketsTab);
    private Rectangle PlacesTab(Rectangle frame) => ToRectangle(this.Layout.PlacesTab);
    private Rectangle LeftList(Rectangle frame) => ToRectangle(this.Layout.LeftList);
    private Rectangle Details(Rectangle frame) => ToRectangle(this.Layout.Details);
    private Rectangle RecordButton(Rectangle frame) => ToRectangle(this.Layout.RecordButton);
    private Rectangle BuyButton(Rectangle frame) => ToRectangle(this.Layout.BuyButton);
    private Rectangle PlaceDeleteButton(Rectangle frame) => this.BuyButton(frame);
    private Rectangle CancelButton(Rectangle frame) => ToRectangle(this.Layout.CancelButton);
    private Rectangle BottomBar(Rectangle frame) => ToRectangle(this.Layout.BottomBar);
    private Rectangle RenameButton(Rectangle frame) => ToRectangle(this.Layout.RenameButton);
    private Rectangle KnowledgeButton(Rectangle frame) => ToRectangle(this.Layout.KnowledgeButton);
    private Rectangle CompanionSearch(Rectangle frame) => ToRectangle(this.Layout.CompanionSearch);

    private static Rectangle ToRectangle(WorldTravelRect rect) =>
        new(rect.X, rect.Y, rect.Width, rect.Height);

    private static WorldTravelRect ToWorldTravelRect(Rectangle rect) =>
        new(rect.X, rect.Y, rect.Width, rect.Height);

    private static Color ToXnaColor(uint rgb) => new(
        (byte)((rgb >> 16) & 0xFF),
        (byte)((rgb >> 8) & 0xFF),
        (byte)(rgb & 0xFF));

    private WorldTravelDialogLayout RenameDialogLayout(Rectangle frame) =>
        WorldTravelDialogGeometry.Rename(ToWorldTravelRect(frame));

    private WorldTravelDialogLayout KnowledgeDialogLayout(Rectangle frame) =>
        WorldTravelDialogGeometry.Knowledge(ToWorldTravelRect(frame));

    private WorldTravelPurchaseDialogLayout PurchaseDialogLayout(Rectangle frame) =>
        WorldTravelPurchaseDialogGeometry.Calculate(ToWorldTravelRect(frame));

    private void DrawBackground(SpriteBatch b)
    {
        b.Draw(Game1.staminaRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.56f);
    }

    private void DrawHeader(SpriteBatch b, Rectangle frame)
    {
        Rectangle header = ToRectangle(this.Layout.Header);
        b.Draw(Game1.staminaRect, header, new Color(232, 211, 167));
        b.Draw(Game1.staminaRect, new Rectangle(header.X, header.Bottom - 3, header.Width, 3), new Color(153, 112, 63));
        this.DrawText(b, this.T("world-travel.title"),
            new Vector2(header.X + 14, header.Y + (this.Compact ? 7 : 12)),
            Ink, this.Compact ? 0.92f : 1.05f);
        Rectangle close = this.CloseButton(frame);
        b.Draw(Game1.staminaRect, close, Danger);
        this.DrawText(b, "X", new Vector2(close.Center.X - 7, close.Center.Y - 13), Color.White, 0.95f);
    }

    private void DrawTabs(SpriteBatch b, Rectangle frame)
    {
        this.DrawTab(b, this.DestinationsTab(frame), this.T("world-travel.tab.destinations"), this.tab == WorldTravelTab.Destinations);
        this.DrawTab(b, this.TicketsTab(frame), this.T("world-travel.tab.tickets"), this.tab == WorldTravelTab.Tickets);
        this.DrawTab(b, this.PlacesTab(frame), this.T("world-travel.tab.places"), this.tab == WorldTravelTab.Places);
    }

    private void DrawTab(SpriteBatch b, Rectangle rect, string text, bool active)
    {
        b.Draw(Game1.staminaRect, rect, active ? Highlight : Panel);
        this.DrawOutline(b, rect, active ? AccentDark : new Color(170, 140, 93), 1);
        this.DrawCenteredText(b, text, rect, active ? Ink : MutedInk, 0.78f);
    }

    private void DrawDestinationsTab(SpriteBatch b, Rectangle frame)
    {
        Rectangle list = this.LeftList(frame);
        Rectangle details = this.Details(frame);
        b.Draw(Game1.staminaRect, list, new Color(249, 238, 211));
        b.Draw(Game1.staminaRect, details, new Color(249, 238, 211));
        this.DrawOutline(b, list, new Color(170, 140, 93), 1);
        this.DrawOutline(b, details, new Color(170, 140, 93), 1);

        this.DrawText(b, this.T("world-travel.tab.destinations"), new Vector2(list.X + 12, list.Y + 8), Ink, 0.76f);

        int visible = this.VisibleRows(frame);
        this.destinationScroll = Math.Clamp(this.destinationScroll, 0, Math.Max(0, this.module.Catalog.Destinations.Count - visible));
        if (this.module.Catalog.Destinations.Count == 0)
        {
            this.DrawWrappedText(b, this.T("world-travel.status.no-destinations"),
                new Rectangle(list.X + 12, list.Y + 44, list.Width - 24, 80), MutedInk, 0.74f, 3);
        }
        else
        {
            for (int row = 0; row < visible; row++)
            {
                int index = this.destinationScroll + row;
                if (index >= this.module.Catalog.Destinations.Count)
                    break;
                TravelDestination destination = this.module.Catalog.Destinations[index];
                Rectangle rowRect = this.RowRect(list, row);
                bool selected = index == this.selectedDestinationIndex;
                b.Draw(Game1.staminaRect, rowRect, selected ? new Color(243, 215, 153) : new Color(252, 244, 224));
                this.DrawFitText(b, destination.DisplayName,
                    new Rectangle(rowRect.X + 8, rowRect.Y + 4, rowRect.Width - 112, 22), Ink, 0.76f);
                this.DrawFitText(b, destination.TicketPrice.ToString(),
                    new Rectangle(rowRect.Right - 96, rowRect.Y + 4, 84, 22), MutedInk, 0.72f);
            }
        }

        TravelDestination? selectedDestination = this.SelectedDestination;
        if (selectedDestination is null)
        {
            this.DrawWrappedText(b, this.T("world-travel.status.select-destination"),
                new Rectangle(details.X + 14, details.Y + 18, details.Width - 28, 80), MutedInk, 0.76f, 3);
            return;
        }

        int titleOffset = this.Compact ? 8 : 12;
        int locationOffset = this.Compact ? 30 : 44;
        int priceOffset = this.Compact ? 48 : 70;
        int knowledgeOffset = this.Compact ? 68 : 102;
        int knowledgeHeight = this.Compact ? 28 : 74;
        int companionLabelOffset = this.Compact ? 96 : 186;
        Rectangle rename = this.RenameButton(frame);
        this.DrawFitText(b, selectedDestination.DisplayName,
            new Rectangle(details.X + 14, details.Y + titleOffset, Math.Max(1, rename.X - details.X - 22), 24),
            Ink, 0.92f);
        this.DrawButton(b, rename, this.T("world-travel.button.rename"), enabled: this.module.CanModifyTravel, accent: false);
        this.DrawFitText(b, this.T("world-travel.label.location") + ": " + selectedDestination.LocationUniqueName,
            new Rectangle(details.X + 14, details.Y + locationOffset, details.Width - 28, 22), MutedInk, 0.72f);
        this.DrawFitText(b, this.T("world-travel.label.price") + ": " + selectedDestination.TicketPrice,
            new Rectangle(details.X + 14, details.Y + priceOffset, details.Width - 28, 22), MutedInk, 0.72f);
        int knowledgeWidth = Math.Max(1, details.Width - 28 - (this.Compact ? 104 : 120));
        this.DrawWrappedText(b, selectedDestination.KnowledgeText,
            new Rectangle(details.X + 14, details.Y + knowledgeOffset, knowledgeWidth, knowledgeHeight),
            Ink, 0.70f, this.Compact ? 2 : 4);
        this.DrawButton(b, this.KnowledgeButton(frame), this.T("world-travel.button.knowledge"),
            enabled: this.CanChangeKnowledge, accent: false);
        this.DrawText(b, this.T("world-travel.label.companions"),
            new Vector2(details.X + 14, details.Y + companionLabelOffset), Ink, 0.76f);
        this.DrawCompanions(b, details);
    }

    private void DrawCompanions(SpriteBatch b, Rectangle details)
    {
        this.companionSearchInput?.Draw(b, this.T("world-travel.search.npcs"));

        IReadOnlyList<TravelCompanionOption> options = this.FilteredCompanions;
        if (options.Count == 0)
        {
            string key = this.companionSearch.Trim().Length > 0
                ? "world-travel.search.no-companions"
                : "world-travel.label.none";
            Rectangle list = ToRectangle(this.Layout.CompanionList);
            this.DrawFitText(b, this.T(key),
                new Rectangle(list.X, list.Y + 4, list.Width, 22), MutedInk, 0.70f);
            return;
        }

        int capacity = WorldTravelMenuGeometry.CompanionCapacity(this.Layout.Details, this.Compact);
        this.companionScroll = TravelCompanionPaging.ClampScroll(this.companionScroll, options.Count, capacity);
        int visible = TravelCompanionPaging.VisibleCount(this.companionScroll, options.Count, capacity);
        for (int slot = 0; slot < visible; slot++)
        {
            int index = this.companionScroll + slot;
            Rectangle rect = this.CompanionRect(details, slot);
            TravelCompanionOption option = options[index];
            bool selected = this.selectedCompanions.Contains(option.NpcName);
            b.Draw(Game1.staminaRect, rect, selected ? new Color(204, 229, 218) : new Color(245, 233, 206));
            this.DrawOutline(b, rect, selected ? Accent : new Color(180, 151, 105), 1);
            this.DrawFitText(b, option.DisplayName,
                new Rectangle(rect.X + 6, rect.Y + 4, rect.Width - 12, 20), Ink, 0.68f);
        }
    }
    private void DrawTicketsTab(SpriteBatch b, Rectangle frame)
    {
        Rectangle list = this.LeftList(frame);
        Rectangle details = this.Details(frame);
        b.Draw(Game1.staminaRect, list, new Color(249, 238, 211));
        b.Draw(Game1.staminaRect, details, new Color(249, 238, 211));
        this.DrawOutline(b, list, new Color(170, 140, 93), 1);
        this.DrawOutline(b, details, new Color(170, 140, 93), 1);
        this.DrawText(b, this.T("world-travel.tab.tickets"), new Vector2(list.X + 12, list.Y + 8), Ink, 0.76f);

        int visible = this.VisibleRows(frame);
        this.ticketScroll = Math.Clamp(this.ticketScroll, 0, Math.Max(0, this.module.SaveData.Orders.Count - visible));
        if (this.module.SaveData.Orders.Count == 0)
        {
            this.DrawWrappedText(b, this.T("world-travel.ticket.none"),
                new Rectangle(list.X + 12, list.Y + 44, list.Width - 24, 80), MutedInk, 0.74f, 3);
            return;
        }

        for (int row = 0; row < visible; row++)
        {
            int index = this.ticketScroll + row;
            if (index >= this.module.SaveData.Orders.Count)
                break;
            TravelOrder order = this.module.SaveData.Orders[index];
            Rectangle rowRect = this.RowRect(list, row);
            bool selected = index == this.selectedTicketIndex;
            b.Draw(Game1.staminaRect, rowRect, selected ? new Color(243, 215, 153) : new Color(252, 244, 224));
            this.DrawFitText(b, order.DestinationNameSnapshot,
                new Rectangle(rowRect.X + 8, rowRect.Y + 4, rowRect.Width - 152, 22), Ink, 0.74f);
            this.DrawFitText(b, this.T(this.StatusKey(order.Status)),
                new Rectangle(rowRect.Right - 140, rowRect.Y + 4, 128, 22), MutedInk, 0.66f);
        }

        TravelOrder? selectedOrder = this.SelectedOrder;
        if (selectedOrder is null)
            return;

        int titleOffset = this.Compact ? 8 : 12;
        int locationOffset = this.Compact ? 30 : 44;
        int priceOffset = this.Compact ? 50 : 70;
        int nextDayOffset = this.Compact ? 70 : 96;
        int companionsOffset = this.Compact ? 92 : 128;
        int companionsHeight = this.Compact ? 44 : 52;
        int statusOffset = this.Compact ? 146 : 190;
        this.DrawText(b, selectedOrder.DestinationNameSnapshot, new Vector2(details.X + 14, details.Y + titleOffset), Ink, 0.90f);
        this.DrawFitText(b, this.T("world-travel.label.location") + ": " + selectedOrder.LocationUniqueNameSnapshot,
            new Rectangle(details.X + 14, details.Y + locationOffset, details.Width - 28, 22), MutedInk, 0.72f);
        this.DrawFitText(b, this.T("world-travel.label.price") + ": " + selectedOrder.PricePaid,
            new Rectangle(details.X + 14, details.Y + priceOffset, details.Width - 28, 22), MutedInk, 0.72f);
        string departure = this.T("world-travel.label.departure") + ": "
            + new WorldDate { TotalDays = selectedOrder.DepartureDay }.Localize() + " "
            + Game1.getTimeOfDayString(selectedOrder.DepartureTime);
        this.DrawFitText(b, departure,
            new Rectangle(details.X + 14, details.Y + nextDayOffset, details.Width - 28, 22), MutedInk, 0.70f);
        string companions = selectedOrder.CompanionNpcNames.Count == 0
            ? this.T("world-travel.label.none")
            : string.Join(", ", selectedOrder.CompanionNpcNames.Select(this.module.GetNpcDisplayName));
        this.DrawWrappedText(b, this.T("world-travel.label.companions") + ": " + companions,
            new Rectangle(details.X + 14, details.Y + companionsOffset, details.Width - 28, companionsHeight),
            Ink, 0.70f, 2);
        this.DrawFitText(b, this.T(this.StatusKey(selectedOrder.Status)),
            new Rectangle(details.X + 14, details.Y + statusOffset, details.Width - 28, 22), AccentDark, 0.74f);
    }

    private void DrawPlacesTab(SpriteBatch b, Rectangle frame)
    {
        Rectangle list = this.LeftList(frame);
        Rectangle details = this.Details(frame);
        b.Draw(Game1.staminaRect, list, new Color(249, 238, 211));
        b.Draw(Game1.staminaRect, details, new Color(249, 238, 211));
        this.DrawOutline(b, list, new Color(170, 140, 93), 1);
        this.DrawOutline(b, details, new Color(170, 140, 93), 1);
        this.DrawText(b, this.T("world-travel.places.heading"), new Vector2(list.X + 12, list.Y + 8), Ink, 0.76f);

        IReadOnlyList<WorldPlaceBinding> places = this.Places;
        int visible = this.VisibleRows(frame);
        this.placeScroll = Math.Clamp(this.placeScroll, 0, Math.Max(0, places.Count - visible));
        if (places.Count == 0)
        {
            this.DrawWrappedText(
                b,
                this.T("world-travel.places.empty"),
                new Rectangle(list.X + 12, list.Y + 44, list.Width - 24, 90),
                MutedInk,
                0.74f,
                4);
            return;
        }

        for (int row = 0; row < visible; row++)
        {
            int index = this.placeScroll + row;
            if (index >= places.Count)
                break;
            WorldPlaceBinding place = places[index];
            Rectangle rowRect = this.RowRect(list, row);
            bool selected = index == this.selectedPlaceIndex;
            b.Draw(Game1.staminaRect, rowRect, selected ? new Color(243, 215, 153) : new Color(252, 244, 224));
            Rectangle swatch = new Rectangle(rowRect.X + 8, rowRect.Y + 8, 10, 10);
            Color swatchColor = ToXnaColor(WorldPlaceColors.Get(place.ColorId).Rgb);
            b.Draw(Game1.staminaRect, swatch, swatchColor);
            this.DrawOutline(b, swatch, Ink, 1);
            this.DrawFitText(
                b,
                place.DisplayName,
                new Rectangle(rowRect.X + 24, rowRect.Y + 4, rowRect.Width - 32, 22),
                Ink,
                0.76f);
        }

        WorldPlaceBinding? selectedPlace = this.SelectedPlace;
        if (selectedPlace is null)
        {
            this.DrawWrappedText(
                b,
                this.T("world-travel.places.select"),
                new Rectangle(details.X + 14, details.Y + 18, details.Width - 28, 80),
                MutedInk,
                0.76f,
                3);
            return;
        }

        int titleOffset = this.Compact ? 8 : 12;
        int mapOffset = this.Compact ? 31 : 44;
        int knowledgeLabelOffset = this.Compact ? 54 : 74;
        this.DrawFitText(
            b,
            selectedPlace.DisplayName,
            new Rectangle(details.X + 14, details.Y + titleOffset, details.Width - 28, 24),
            Ink,
            0.90f);
        string mapName = this.module.GetPlaceLocationDisplayName(selectedPlace);
        this.DrawFitText(
            b,
            this.T("world-travel.places.map") + ": " + mapName,
            new Rectangle(details.X + 14, details.Y + mapOffset, details.Width - 28, 22),
            MutedInk,
            0.70f);
        this.DrawFitText(
            b,
            this.T("world-travel.places.knowledge") + ":",
            new Rectangle(details.X + 14, details.Y + knowledgeLabelOffset, details.Width - 28, 22),
            Ink,
            0.72f);

        IReadOnlyList<WorldKnowledgeBridgeEntry> catalog = this.module.GetKnowledgeOptionsForPlaces();
        string[] knowledgeNames = selectedPlace.KnowledgeEntryIds
            .Select(id => catalog.FirstOrDefault(entry =>
                string.Equals(entry.Id, id, StringComparison.OrdinalIgnoreCase)))
            .Select(entry =>
            {
                if (entry is null)
                    return this.T("world-travel.places.missing-knowledge");
                return string.IsNullOrWhiteSpace(entry.Title) ? entry.Content : entry.Title;
            })
            .ToArray();
        int namesTop = details.Y + knowledgeLabelOffset + 22;
        int namesHeight = Math.Max(20, details.Bottom - namesTop - 6);
        int visibleNames = Math.Max(1, namesHeight / 20);
        this.placeKnowledgeScroll = Math.Clamp(
            this.placeKnowledgeScroll,
            0,
            Math.Max(0, knowledgeNames.Length - visibleNames));
        for (int row = 0; row < visibleNames; row++)
        {
            int index = this.placeKnowledgeScroll + row;
            if (index >= knowledgeNames.Length)
                break;
            this.DrawFitText(
                b,
                knowledgeNames[index],
                new Rectangle(details.X + 18, namesTop + row * 20, details.Width - 36, 20),
                MutedInk,
                0.68f);
        }
    }

    private IReadOnlyList<WorldPlaceBinding> Places => this.module.PlaceBindings
        .OrderBy(place => place.DisplayName, StringComparer.CurrentCultureIgnoreCase)
        .ThenBy(place => place.PlaceId, StringComparer.OrdinalIgnoreCase)
        .ToArray();

    private WorldPlaceBinding? SelectedPlace =>
        this.selectedPlaceIndex >= 0 && this.selectedPlaceIndex < this.Places.Count
            ? this.Places[this.selectedPlaceIndex]
            : null;

    private bool TryClickPlaceRow(int x, int y, Rectangle frame)
    {
        Rectangle list = this.LeftList(frame);
        IReadOnlyList<WorldPlaceBinding> places = this.Places;
        int visible = this.VisibleRows(frame);
        for (int row = 0; row < visible; row++)
        {
            int index = this.placeScroll + row;
            if (index >= places.Count)
                break;
            if (!this.RowRect(list, row).Contains(x, y))
                continue;
            this.selectedPlaceIndex = index;
            this.placeKnowledgeScroll = 0;
            Game1.playSound("smallSelect");
            return true;
        }
        return false;
    }

    private void HandlePlaceDeleteClick()
    {
        if (this.SelectedPlace is null)
            return;
        PlaceDeleteClickResult result = this.placeDeleteConfirmation.Click(onDeleteButton: true);
        if (result == PlaceDeleteClickResult.Confirmed)
        {
            this.DeleteSelectedPlace();
            return;
        }
        if (result == PlaceDeleteClickResult.RequestConfirmation)
        {
            this.placeStatus = "";
            this.placeStatusIsError = false;
            Game1.playSound("smallSelect");
        }
    }

    private void DeleteSelectedPlace()
    {
        WorldPlaceBinding? selected = this.SelectedPlace;
        if (selected is null)
            return;
        if (!this.module.TryRemovePlace(selected.PlaceId))
        {
            this.placeStatus = this.T("world-travel.place.delete-failed");
            this.placeStatusIsError = true;
            Game1.playSound("cancel");
            return;
        }

        int remaining = this.module.PlaceBindings.Count;
        this.selectedPlaceIndex = WorldTravelPlaceListNavigation.IndexAfterRemoval(
            this.selectedPlaceIndex,
            remaining);
        this.placeScroll = WorldTravelPlaceListNavigation.ScrollAfterRemoval(
            this.placeScroll,
            remaining,
            this.VisibleRows(this.Frame));
        this.placeKnowledgeScroll = 0;
        this.placeStatus = this.T("world-travel.place.deleted");
        this.placeStatusIsError = false;
        Game1.playSound("trashcan");
    }

    private void ScrollPlacesTab(int direction)
    {
        Rectangle frame = this.Frame;
        int delta = Math.Sign(direction);
        if (this.Details(frame).Contains(Game1.getMouseX(), Game1.getMouseY()))
        {
            WorldPlaceBinding? selected = this.SelectedPlace;
            int total = selected?.KnowledgeEntryIds.Count ?? 0;
            int top = this.Details(frame).Y + (this.Compact ? 76 : 96);
            int visible = Math.Max(1, Math.Max(20, this.Details(frame).Bottom - top - 6) / 20);
            this.placeKnowledgeScroll = Math.Clamp(
                this.placeKnowledgeScroll - delta,
                0,
                Math.Max(0, total - visible));
            return;
        }

        this.placeScroll = Math.Clamp(
            this.placeScroll - delta * 2,
            0,
            Math.Max(0, this.Places.Count - this.VisibleRows(frame)));
    }

    private void DrawBottomBar(SpriteBatch b, Rectangle frame)
    {
        WorldTravelMenuLayout layout = this.Layout;
        if (this.tab == WorldTravelTab.Destinations)
        {
            Rectangle recordHint = this.RecordButton(frame);
            string hint = this.T("world-travel.hint.record").ToString()
                .Replace("{key}", this.module.RecordDestinationKeyName, StringComparison.Ordinal);
            this.DrawFitText(b, hint,
                new Rectangle(recordHint.X + 6, recordHint.Y + 9, recordHint.Width - 12, 22),
                MutedInk, 0.64f);
            this.DrawButton(b, this.BuyButton(frame), this.T("world-travel.button.buy"),
                enabled: this.CanBuySelectedDestination, accent: true);
            this.DrawStatus(b, layout.DestinationStatus);
            return;
        }
        if (this.tab == WorldTravelTab.Places)
        {
            this.DrawButton(
                b,
                this.PlaceDeleteButton(frame),
                this.T("world-travel.place.delete"),
                enabled: this.SelectedPlace is not null,
                accent: false,
                danger: true);
            Rectangle status = ToRectangle(layout.DestinationStatus);
            b.Draw(Game1.staminaRect, status, new Color(245, 232, 203));
            this.DrawOutline(b, status, new Color(170, 140, 93), 1);
            string text;
            Color textColor;
            if (this.placeDeleteConfirmation.IsPending)
            {
                text = this.T("world-travel.place.confirm-delete");
                textColor = Danger;
            }
            else if (this.placeStatus.Length > 0)
            {
                text = this.placeStatus;
                textColor = this.placeStatusIsError ? Danger : AccentDark;
            }
            else
            {
                text = this.T("world-travel.places.hint")
                    .Replace("{key}", this.module.SelectPlaceAreaKeyName, StringComparison.Ordinal);
                textColor = MutedInk;
            }
            this.DrawFitText(
                b,
                text,
                new Rectangle(status.X + 10, status.Y + 9, status.Width - 20, 22),
                textColor,
                0.68f);
            return;
        }
        TravelOrder? selectedOrder = this.SelectedOrder;
        bool canCancel = selectedOrder?.Status is TravelOrderStatus.Scheduled or TravelOrderStatus.WaitingForDeparture;
        this.DrawButton(b, this.CancelButton(frame), this.T("world-travel.button.cancel"),
            enabled: canCancel, accent: false);
        this.DrawStatus(b, layout.TicketStatus);
    }

    private void DrawStatus(SpriteBatch b, WorldTravelRect status)
    {
        Rectangle statusRect = ToRectangle(status);
        b.Draw(Game1.staminaRect, statusRect, new Color(245, 232, 203));
        this.DrawOutline(b, statusRect, new Color(170, 140, 93), 1);
        this.DrawFitText(b, this.status, new Rectangle(statusRect.X + 10, statusRect.Y + 9, statusRect.Width - 20, 22),
            this.statusIsError ? Danger : MutedInk, 0.70f);
    }

    private void DrawButton(
        SpriteBatch b,
        Rectangle rect,
        string label,
        bool enabled,
        bool accent,
        bool danger = false)
    {
        bool hover = rect.Contains(Game1.getMouseX(), Game1.getMouseY());
        Color fill = !enabled
            ? Disabled
            : danger
                ? (hover ? new Color(184, 78, 58) : Danger)
                : accent
                    ? Accent
                    : hover
                        ? new Color(252, 245, 225)
                        : Panel;
        b.Draw(Game1.staminaRect, rect, fill);
        this.DrawOutline(
            b,
            rect,
            enabled
                ? (danger
                    ? new Color(116, 41, 30)
                    : accent
                        ? AccentDark
                        : new Color(170, 140, 93))
                : new Color(185, 175, 155),
            1);
        this.DrawCenteredText(
            b,
            label,
            rect,
            enabled ? ((accent || danger) ? Color.White : Ink) : MutedInk,
            0.72f);
    }
    private bool TryClickDestinationRow(int x, int y, Rectangle frame)
    {
        Rectangle list = this.LeftList(frame);
        int visible = this.VisibleRows(frame);
        for (int row = 0; row < visible; row++)
        {
            int index = this.destinationScroll + row;
            if (index >= this.module.Catalog.Destinations.Count)
                break;
            if (!this.RowRect(list, row).Contains(x, y))
                continue;
            this.selectedDestinationIndex = index;
            this.selectedCompanions.Clear();
            this.companionScroll = 0;
            this.SetStatus("");
            Game1.playSound("smallSelect");
            return true;
        }
        return false;
    }

    private bool TryClickTicketRow(int x, int y, Rectangle frame)
    {
        Rectangle list = this.LeftList(frame);
        int visible = this.VisibleRows(frame);
        for (int row = 0; row < visible; row++)
        {
            int index = this.ticketScroll + row;
            if (index >= this.module.SaveData.Orders.Count)
                break;
            if (!this.RowRect(list, row).Contains(x, y))
                continue;
            this.selectedTicketIndex = index;
            this.SetStatus("");
            Game1.playSound("smallSelect");
            return true;
        }
        return false;
    }

    private bool TryClickCompanion(int x, int y, Rectangle frame)
    {
        Rectangle details = this.Details(frame);
        IReadOnlyList<TravelCompanionOption> options = this.FilteredCompanions;
        int capacity = WorldTravelMenuGeometry.CompanionCapacity(this.Layout.Details, this.Compact);
        this.companionScroll = TravelCompanionPaging.ClampScroll(this.companionScroll, options.Count, capacity);
        int visible = TravelCompanionPaging.VisibleCount(this.companionScroll, options.Count, capacity);
        for (int slot = 0; slot < visible; slot++)
        {
            if (!this.CompanionRect(details, slot).Contains(x, y))
                continue;
            string name = options[this.companionScroll + slot].NpcName;
            if (this.selectedCompanions.Contains(name))
            {
                this.selectedCompanions.Remove(name);
            }
            else if (this.selectedCompanions.Count < TravelRules.MaxCompanions)
            {
                this.selectedCompanions.Add(name);
            }
            else
            {
                this.SetStatus(this.T("world-travel.status.max-companions"), true);
                return true;
            }
            this.SetStatus("");
            Game1.playSound("smallSelect");
            return true;
        }
        return false;
    }
    private void OpenRenameDialog()
    {
        TravelDestination? destination = this.SelectedDestination;
        if (destination is null)
        {
            this.SetStatus(this.T("world-travel.status.select-destination"), true);
            return;
        }
        if (!this.module.CanModifyTravel)
        {
            this.SetStatus(this.T("world-travel.status.multiplayer-unavailable"), true);
            return;
        }

        this.BlurCompanionSearch();
        this.renameDraft = destination.DisplayName;
        this.dialogStatus = "";
        this.dialogMode = WorldTravelDialogMode.Rename;
        this.EnsureRenameInput();
        this.renameInput?.Focus();
        Game1.playSound("smallSelect");
    }

    private void EnsureRenameInput()
    {
        if (this.dialogMode != WorldTravelDialogMode.Rename)
        {
            this.renameInput = null;
            this.renameInputKey = "";
            return;
        }

        Rectangle bounds = this.RenameDialogInput(this.Frame);
        string key = bounds.X + "," + bounds.Y + "," + bounds.Width + "," + bounds.Height;
        if (this.renameInput is not null && string.Equals(this.renameInputKey, key, StringComparison.Ordinal))
            return;

        this.renameInput?.Blur();
        this.renameInput = new WorldTravelTextInput(
            bounds,
            this.renameDraft,
            value => this.renameDraft = value,
            TravelDestinationRenameService.MaxDisplayNameLength);
        this.renameInputKey = key;
        this.renameInput.Focus();
    }

    private void SaveRename()
    {
        TravelDestination? destination = this.SelectedDestination;
        if (destination is null)
        {
            this.dialogStatus = this.T("world-travel.status.select-destination");
            return;
        }
        if (!this.module.CanModifyTravel)
        {
            this.dialogStatus = this.T("world-travel.status.multiplayer-unavailable");
            return;
        }

        this.renameInput?.Blur();
        TravelDestinationRenameResult result = this.module.RenameDestination(destination.DestinationId, this.renameDraft);
        switch (result.Status)
        {
            case TravelDestinationRenameStatus.Success:
                this.SetStatus(this.T("world-travel.status.renamed")
                    .Replace("{title}", destination.DisplayName, StringComparison.Ordinal));
                this.CloseDialog();
                Game1.playSound("smallSelect");
                break;
            case TravelDestinationRenameStatus.EmptyName:
                this.dialogStatus = this.T("world-travel.rename.empty");
                Game1.playSound("cancel");
                break;
            case TravelDestinationRenameStatus.NameTooLong:
                this.dialogStatus = this.T("world-travel.rename.too-long");
                Game1.playSound("cancel");
                break;
            default:
                this.dialogStatus = this.T("world-travel.status.rename-failed");
                Game1.playSound("cancel");
                break;
        }
    }

    private void OpenKnowledgeDialog()
    {
        TravelDestination? destination = this.SelectedDestination;
        if (destination is null)
        {
            this.SetStatus(this.T("world-travel.status.select-destination"), true);
            return;
        }
        if (!this.module.CanModifyTravel)
        {
            this.SetStatus(this.T("world-travel.status.multiplayer-unavailable"), true);
            return;
        }
        if (!this.CanChangeKnowledge)
        {
            this.SetStatus(this.T("world-travel.status.knowledge-none"), true);
            return;
        }

        this.BlurCompanionSearch();
        this.knowledgeOptions = this.module.GetKnowledgeOptions();
        this.knowledgeScroll = 0;
        this.dialogStatus = "";
        this.dialogMode = WorldTravelDialogMode.Knowledge;
        Game1.playSound("smallSelect");
    }

    private void HandleDialogClick(int x, int y, Rectangle frame)
    {
        if (this.dialogMode == WorldTravelDialogMode.Rename)
        {
            WorldTravelDialogLayout dialog = this.RenameDialogLayout(frame);
            if (ToRectangle(dialog.Input).Contains(x, y))
            {
                this.renameInput?.Focus();
                return;
            }
            if (ToRectangle(dialog.CancelButton).Contains(x, y))
            {
                this.CloseDialog();
                Game1.playSound("bigDeSelect");
                return;
            }
            if (ToRectangle(dialog.SaveButton).Contains(x, y))
                this.SaveRename();
            return;
        }

        if (this.dialogMode == WorldTravelDialogMode.PurchaseConfirmation)
        {
            WorldTravelPurchaseDialogLayout dialog = this.PurchaseDialogLayout(frame);
            if (ToRectangle(dialog.CancelButton).Contains(x, y))
            {
                this.CloseDialog();
                Game1.playSound("bigDeSelect");
                return;
            }
            if (ToRectangle(dialog.ConfirmButton).Contains(x, y))
            {
                this.ConfirmPurchase();
                return;
            }

            TravelDepartureSelection? selection = this.purchaseSelection;
            if (selection is null)
                return;

            if (ToRectangle(dialog.PreviousDayButton).Contains(x, y))
            {
                selection.PreviousDay();
                this.ClearPurchaseDialogStatus();
                Game1.playSound("smallSelect");
                return;
            }
            if (ToRectangle(dialog.NextDayButton).Contains(x, y))
            {
                selection.NextDay();
                this.ClearPurchaseDialogStatus();
                Game1.playSound("smallSelect");
                return;
            }
            if (ToRectangle(dialog.PreviousTimeButton).Contains(x, y))
            {
                selection.PreviousTime();
                this.ClearPurchaseDialogStatus();
                Game1.playSound("smallSelect");
                return;
            }
            if (ToRectangle(dialog.NextTimeButton).Contains(x, y))
            {
                selection.NextTime();
                this.ClearPurchaseDialogStatus();
                Game1.playSound("smallSelect");
            }
            return;
        }
        if (this.dialogMode == WorldTravelDialogMode.Knowledge)
        {
            WorldTravelDialogLayout dialog = this.KnowledgeDialogLayout(frame);
            if (ToRectangle(dialog.CancelButton).Contains(x, y))
            {
                this.CloseDialog();
                Game1.playSound("bigDeSelect");
                return;
            }

            Rectangle list = ToRectangle(dialog.List);
            int visible = dialog.VisibleRows;
            for (int row = 0; row < visible; row++)
            {
                int index = this.knowledgeScroll + row;
                if (index >= this.knowledgeOptions.Count)
                    break;
                if (!this.KnowledgeRow(list, row).Contains(x, y))
                    continue;
                this.SelectKnowledge(this.knowledgeOptions[index]);
                return;
            }
        }
    }

    private void SelectKnowledge(WorldKnowledgeBridgeEntry entry)
    {
        TravelDestination? destination = this.SelectedDestination;
        if (destination is null)
            return;
        if (!this.module.CanModifyTravel)
        {
            this.dialogStatus = this.T("world-travel.status.multiplayer-unavailable");
            return;
        }

        TravelKnowledgeSelectionResult result = this.module.SelectDestinationKnowledge(
            destination.DestinationId,
            entry.Id);
        if (result.Status == TravelKnowledgeSelectionStatus.Success)
        {
            string title = (result.Entry?.Title ?? "").Trim();
            if (title.Length == 0)
                title = (result.Entry?.Content ?? "").Trim();
            if (title.Length == 0)
                title = destination.KnowledgeTitle.Trim();
            if (title.Length == 0)
                title = destination.LocationUniqueName;

            this.SetStatus(this.T("world-travel.status.knowledge-linked")
                .Replace("{title}", title, StringComparison.Ordinal));
            this.CloseDialog();
            Game1.playSound("smallSelect");
            return;
        }

        this.dialogStatus = result.Status == TravelKnowledgeSelectionStatus.NoKnowledge
            ? this.T("world-travel.status.knowledge-none")
            : this.T("world-travel.status.knowledge-failed");
        Game1.playSound("cancel");
    }

    private void DrawDialog(SpriteBatch b, Rectangle frame)
    {
        if (this.dialogMode == WorldTravelDialogMode.None)
            return;

        b.Draw(Game1.staminaRect,
            new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height),
            Color.Black * 0.52f);
        if (this.dialogMode == WorldTravelDialogMode.Rename)
            this.DrawRenameDialog(b, frame);
        else if (this.dialogMode == WorldTravelDialogMode.Knowledge)
            this.DrawKnowledgeDialog(b, frame);
        else
            this.DrawPurchaseDialog(b, frame);
    }

    private void DrawRenameDialog(SpriteBatch b, Rectangle frame)
    {
        WorldTravelDialogLayout dialog = this.RenameDialogLayout(frame);
        Rectangle panel = ToRectangle(dialog.Panel);
        IClickableMenu.drawTextureBox(b, panel.X, panel.Y, panel.Width, panel.Height, Color.White);
        this.DrawText(b, this.T("world-travel.rename.heading"),
            new Vector2(panel.X + 16, panel.Y + 12), Ink, 0.92f);
        this.DrawText(b, this.T("world-travel.rename.label"),
            new Vector2(panel.X + 16, panel.Y + 42), MutedInk, 0.72f);
        this.renameInput?.Draw(b, this.T("world-travel.rename.label"));
        this.DrawButton(b, ToRectangle(dialog.CancelButton), this.T("world-travel.dialog.cancel"),
            enabled: true, accent: false);
        this.DrawButton(b, ToRectangle(dialog.SaveButton), this.T("world-travel.dialog.save"),
            enabled: true, accent: true);
        if (this.dialogStatus.Length > 0)
        {
            this.DrawFitText(b, this.dialogStatus,
                ToRectangle(this.RenameDialogLayout(frame).Status), Danger, 0.68f);
        }
    }

    private void DrawKnowledgeDialog(SpriteBatch b, Rectangle frame)
    {
        WorldTravelDialogLayout dialog = this.KnowledgeDialogLayout(frame);
        Rectangle panel = ToRectangle(dialog.Panel);
        IClickableMenu.drawTextureBox(b, panel.X, panel.Y, panel.Width, panel.Height, Color.White);
        this.DrawText(b, this.T("world-travel.knowledge.heading"),
            new Vector2(panel.X + 16, panel.Y + 12), Ink, 0.92f);
        TravelDestination? destination = this.SelectedDestination;
        string current = destination?.KnowledgeTitle.Length > 0
            ? destination.KnowledgeTitle
            : destination?.LocationUniqueName ?? "";
        this.DrawFitText(b, this.T("world-travel.knowledge.current").Replace("{title}", current, StringComparison.Ordinal),
            new Rectangle(panel.X + 16, panel.Y + 34, panel.Width - 32, 20), MutedInk, 0.68f);

        Rectangle list = ToRectangle(dialog.List);
        if (this.knowledgeOptions.Count == 0)
        {
            this.DrawFitText(b, this.T("world-travel.status.knowledge-none"),
                new Rectangle(list.X, list.Y + 4, list.Width, 22), MutedInk, 0.72f);
        }
        else
        {
            int visible = this.KnowledgeRowsVisible();
            this.knowledgeScroll = Math.Clamp(
                this.knowledgeScroll,
                0,
                Math.Max(0, this.knowledgeOptions.Count - visible));
            for (int row = 0; row < visible; row++)
            {
                int index = this.knowledgeScroll + row;
                if (index >= this.knowledgeOptions.Count)
                    break;
                WorldKnowledgeBridgeEntry entry = this.knowledgeOptions[index];
                Rectangle rowRect = this.KnowledgeRow(list, row);
                bool selected = destination is not null
                    && string.Equals(entry.Id, destination.KnowledgeEntryId, StringComparison.OrdinalIgnoreCase);
                b.Draw(Game1.staminaRect, rowRect,
                    selected ? new Color(204, 229, 218) : new Color(249, 238, 211));
                this.DrawOutline(b, rowRect, selected ? Accent : new Color(180, 151, 105), 1);
                string title = string.IsNullOrWhiteSpace(entry.Title) ? entry.Content : entry.Title;
                this.DrawFitText(b, title,
                    new Rectangle(rowRect.X + 8, rowRect.Y + 3, rowRect.Width - 16, 20), Ink, 0.70f);
            }
        }

        this.DrawButton(b, ToRectangle(dialog.CancelButton), this.T("world-travel.dialog.cancel"),
            enabled: true, accent: false);
        if (this.dialogStatus.Length > 0)
        {
            this.DrawFitText(b, this.dialogStatus,
                ToRectangle(this.KnowledgeDialogLayout(frame).Status), Danger, 0.68f);
        }
    }

    private Rectangle RenameDialogInput(Rectangle frame) =>
        ToRectangle(this.RenameDialogLayout(frame).Input);

    private Rectangle KnowledgeRow(Rectangle list, int row) =>
        ToRectangle(WorldTravelDialogGeometry.Row(ToWorldTravelRect(list), row));

    private int KnowledgeRowsVisible() =>
        this.KnowledgeDialogLayout(this.Frame).VisibleRows;
    private void OpenPurchaseDialog()
    {
        TravelDestination? destination = this.SelectedDestination;
        if (destination is null)
        {
            this.SetStatus(this.T("world-travel.status.select-destination"), true);
            return;
        }
        if (!this.module.CanModifyTravel)
        {
            this.SetStatus(this.T("world-travel.status.multiplayer-unavailable"), true);
            return;
        }
        if (!this.module.IsTravelMemoryAvailable)
        {
            this.SetStatus(this.T("world-travel.status.host-unavailable"), true);
            return;
        }
        if (!this.module.IsDestinationAvailable(destination))
        {
            this.SetStatus(this.T("world-travel.status.trip-invalid"), true);
            return;
        }

        this.BlurCompanionSearch();
        this.purchaseSelection = new TravelDepartureSelection(Game1.Date.TotalDays);
        this.dialogStatus = "";
        this.dialogMode = WorldTravelDialogMode.PurchaseConfirmation;
        Game1.playSound("smallSelect");
    }

    private void ConfirmPurchase()
    {
        TravelDestination? destination = this.SelectedDestination;
        TravelDepartureSelection? selection = this.purchaseSelection;
        if (destination is null || selection is null)
            return;
        if (!this.module.CanModifyTravel)
        {
            this.dialogStatus = this.T("world-travel.status.multiplayer-unavailable");
            Game1.playSound("cancel");
            return;
        }
        if (!this.module.IsTravelMemoryAvailable)
        {
            this.dialogStatus = this.T("world-travel.status.host-unavailable");
            Game1.playSound("cancel");
            return;
        }
        if (!this.module.IsDestinationAvailable(destination))
        {
            this.dialogStatus = this.T("world-travel.status.trip-invalid");
            Game1.playSound("cancel");
            return;
        }
        if (!selection.IsValidForCurrentDay(Game1.Date.TotalDays))
        {
            this.dialogStatus = this.T("world-travel.status.departure-expired");
            Game1.playSound("cancel");
            return;
        }

        TravelPurchaseResult result = this.module.TryPurchase(
            destination.DestinationId,
            this.selectedCompanions.ToList(),
            selection.DepartureDay,
            selection.DepartureTime);
        if (result.Status == TravelPurchaseStatus.Success)
        {
            this.tab = WorldTravelTab.Tickets;
            this.selectedTicketIndex = this.module.SaveData.Orders.Count - 1;
            this.SetStatus(this.T("world-travel.status.purchase-success"));
            this.CloseDialog();
            Game1.playSound("purchase");
            return;
        }

        this.dialogStatus = this.PurchaseFailureMessage(result.Status);
        Game1.playSound("cancel");
    }

    private string PurchaseFailureMessage(TravelPurchaseStatus status) => status switch
    {
        TravelPurchaseStatus.DuplicateDeparture => this.T("world-travel.status.departure-conflict"),
        TravelPurchaseStatus.TooManyIncomplete => this.T("world-travel.status.too-many-tickets"),
        TravelPurchaseStatus.InsufficientFunds => this.T("world-travel.status.insufficient-funds"),
        TravelPurchaseStatus.DestinationUnavailable => this.T("world-travel.status.trip-invalid"),
        TravelPurchaseStatus.HostUnavailable => this.T("world-travel.status.host-unavailable"),
        TravelPurchaseStatus.MultiplayerUnavailable => this.T("world-travel.status.multiplayer-unavailable"),
        TravelPurchaseStatus.InvalidRequest => this.T("world-travel.status.purchase-failed"),
        _ => this.T("world-travel.status.purchase-failed")
    };

    private string SelectedCompanionSummary()
    {
        string[] names = this.selectedCompanions
            .Select(this.module.GetNpcDisplayName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
        return names.Length == 0
            ? this.T("world-travel.label.none")
            : string.Join(", ", names);
    }

    private void ClearPurchaseDialogStatus()
    {
        if (this.dialogMode == WorldTravelDialogMode.PurchaseConfirmation)
            this.dialogStatus = "";
    }

    private void DrawPurchaseDialog(SpriteBatch b, Rectangle frame)
    {
        TravelDestination? destination = this.SelectedDestination;
        if (destination is null)
            return;
        TravelDepartureSelection selection = this.purchaseSelection
            ??= new TravelDepartureSelection(Game1.Date.TotalDays);
        WorldTravelPurchaseDialogLayout dialog = this.PurchaseDialogLayout(frame);
        Rectangle panel = ToRectangle(dialog.Panel);
        IClickableMenu.drawTextureBox(b, panel.X, panel.Y, panel.Width, panel.Height, Color.White);

        this.DrawText(b, this.T("world-travel.purchase.heading"),
            new Vector2(panel.X + 16, panel.Y + 12), Ink, 0.92f);
        this.DrawFitText(b,
            this.T("world-travel.purchase.destination") + ": " + destination.DisplayName,
            ToRectangle(dialog.Destination), Ink, 0.72f);

        this.DrawDepartureStepRow(
            b,
            dialog.DateRow,
            dialog.PreviousDayButton,
            dialog.DateValue,
            dialog.NextDayButton,
            this.T("world-travel.purchase.date-label"),
            new WorldDate { TotalDays = selection.DepartureDay }.Localize());
        this.DrawDepartureStepRow(
            b,
            dialog.TimeRow,
            dialog.PreviousTimeButton,
            dialog.TimeValue,
            dialog.NextTimeButton,
            this.T("world-travel.purchase.time-label"),
            Game1.getTimeOfDayString(selection.DepartureTime));

        this.DrawFitText(b,
            this.T("world-travel.label.companions") + ": " + this.SelectedCompanionSummary(),
            ToRectangle(dialog.Companions), Ink, 0.70f);
        string priceSummary = this.T("world-travel.label.price") + ": " + destination.TicketPrice
            + "    " + this.T("world-travel.purchase.current-gold") + ": " + (Game1.player?.Money ?? 0);
        this.DrawFitText(b, priceSummary, ToRectangle(dialog.Price), Ink, 0.70f);

        Rectangle warning = ToRectangle(dialog.Warning);
        b.Draw(Game1.staminaRect, warning, new Color(252, 232, 198));
        this.DrawOutline(b, warning, Danger, 1);
        this.DrawWrappedText(b, this.T("world-travel.purchase.warning"),
            new Rectangle(warning.X + 8, warning.Y + 6, Math.Max(1, warning.Width - 16), Math.Max(1, warning.Height - 12)),
            Danger, 0.66f, 3);

        if (this.dialogStatus.Length > 0)
        {
            this.DrawFitText(b, this.dialogStatus,
                ToRectangle(dialog.Status), Danger, 0.68f);
        }

        this.DrawButton(b, ToRectangle(dialog.CancelButton), this.T("world-travel.dialog.cancel"),
            enabled: true, accent: false);
        this.DrawButton(b, ToRectangle(dialog.ConfirmButton), this.T("world-travel.button.confirm-purchase"),
            enabled: true, accent: true);
    }

    private void DrawDepartureStepRow(
        SpriteBatch b,
        WorldTravelRect row,
        WorldTravelRect previousButton,
        WorldTravelRect value,
        WorldTravelRect nextButton,
        string label,
        string valueText)
    {
        Rectangle rowRect = ToRectangle(row);
        Rectangle previous = ToRectangle(previousButton);
        this.DrawFitText(b, label,
            new Rectangle(rowRect.X, rowRect.Y + 6, Math.Max(1, previous.X - rowRect.X - 4), 20),
            MutedInk, 0.68f);
        this.DrawButton(b, previous, "<", enabled: true, accent: false);
        this.DrawCenteredText(b, valueText, ToRectangle(value), Ink, 0.72f);
        this.DrawButton(b, ToRectangle(nextButton), ">", enabled: true, accent: false);
    }
    private void CancelSelectedTicket()
    {
        TravelOrder? order = this.SelectedOrder;
        if (order is null)
            return;
        TravelCancelResult result = this.module.TryCancel(order.OrderId);
        if (result.Status == TravelCancelStatus.Success)
        {
            this.SetStatus(this.T("world-travel.status.cancel-success"));
            Game1.playSound("cancel");
        }
        else
        {
            this.SetStatus(this.T("world-travel.status.cancel-failed"), true);
            Game1.playSound("cancel");
        }
    }

    private bool CanBuySelectedDestination =>
        this.module.CanModifyTravel
        && this.module.IsTravelMemoryAvailable
        && this.module.IsDestinationAvailable(this.SelectedDestination);

    private bool CanChangeKnowledge =>
        this.module.CanModifyTravel
        && this.module.IsKnowledgeAvailable
        && this.module.GetKnowledgeOptions().Count > 0;

    private TravelDestination? SelectedDestination =>
        this.selectedDestinationIndex >= 0 && this.selectedDestinationIndex < this.module.Catalog.Destinations.Count
            ? this.module.Catalog.Destinations[this.selectedDestinationIndex]
            : null;

    private TravelOrder? SelectedOrder =>
        this.selectedTicketIndex >= 0 && this.selectedTicketIndex < this.module.SaveData.Orders.Count
            ? this.module.SaveData.Orders[this.selectedTicketIndex]
            : null;

    private int VisibleRows(Rectangle frame) => Math.Max(1, (this.LeftList(frame).Height - 42) / 34);

    private Rectangle RowRect(Rectangle list, int row) =>
        new(list.X + 8, list.Y + 38 + row * 34, list.Width - 16, 30);

    private IReadOnlyList<TravelCompanionOption> FilteredCompanions =>
        TravelCompanionSearch.Filter(this.module.AvailableNpcs, this.companionSearch);

    private void EnsureCompanionSearchInput()
    {
        Rectangle bounds = this.CompanionSearch(this.Frame);
        string key = bounds.X + "," + bounds.Y + "," + bounds.Width + "," + bounds.Height;
        if (this.companionSearchInput is not null
            && string.Equals(this.companionSearchInputKey, key, StringComparison.Ordinal))
        {
            return;
        }

        this.companionSearchInput?.Blur();
        this.companionSearchInput = new WorldTravelTextInput(
            bounds,
            this.companionSearch,
            value => this.companionSearch = value,
            maxLength: 100,
            onChanged: value =>
            {
                this.companionSearch = value;
                this.companionScroll = 0;
            });
        this.companionSearchInputKey = key;
    }

    private bool TryFocusCompanionSearch(int x, int y)
    {
        if (this.companionSearchInput?.Contains(x, y) != true)
            return false;

        if (this.companionSearchInput.IsFocused)
            return true;
        this.BlurAllInputs();
        this.companionSearchInput.Focus();
        return true;
    }

    private void BlurCompanionSearch()
    {
        this.companionSearchInput?.Blur();
    }

    private void BlurAllInputs()
    {
        this.companionSearchInput?.Blur();
        this.renameInput?.Blur();
    }

    private void CloseDialog()
    {
        this.renameInput?.Blur();
        this.renameInput = null;
        this.renameInputKey = "";
        this.purchaseSelection = null;
        this.dialogMode = WorldTravelDialogMode.None;
        this.dialogStatus = "";
    }

    private void CloseMenu()
    {
        this.BlurAllInputs();
        Game1.playSound("bigDeSelect");
        this.exitThisMenu();
    }

    private Rectangle CompanionArea(Rectangle frame)
    {
        Rectangle details = this.Details(frame);
        int start = this.CompanionSearch(frame).Y;
        return new Rectangle(details.X, start, details.Width, Math.Max(1, details.Bottom - start));
    }

    private Rectangle CompanionRect(Rectangle details, int index)
    {
        var rect = new WorldTravelRect(details.X, details.Y, details.Width, details.Height);
        return ToRectangle(WorldTravelMenuGeometry.CompanionRect(rect, index, this.Compact));
    }
    private string StatusKey(TravelOrderStatus status) => status switch
    {
        TravelOrderStatus.Scheduled => "world-travel.ticket.status.scheduled",
        TravelOrderStatus.WaitingForDeparture => "world-travel.ticket.status.waiting",
        TravelOrderStatus.Active => "world-travel.ticket.status.active",
        TravelOrderStatus.Completed => "world-travel.ticket.status.completed",
        TravelOrderStatus.CancelledRefunded => "world-travel.ticket.status.cancelled",
        TravelOrderStatus.NoShow => "world-travel.ticket.status.no-show",
        TravelOrderStatus.ReturnPending => "world-travel.ticket.status.returning",
        _ => "world-travel.ticket.status.invalid"
    };

    private string T(string key) => this.translation.Get(key).ToString();

    private void SetStatus(string text, bool error = false)
    {
        this.status = text ?? "";
        this.statusIsError = error;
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

    private void DrawCenteredText(SpriteBatch b, string text, Rectangle rect, Color color, float scale)
    {
        Vector2 size = Game1.smallFont.MeasureString(text) * scale;
        this.DrawText(b, text,
            new Vector2(rect.Center.X - size.X / 2f, rect.Center.Y - size.Y / 2f),
            color, scale);
    }

    private void DrawWrappedText(SpriteBatch b, string? text, Rectangle bounds, Color color, float scale, int maxLines)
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
            var current = new System.Text.StringBuilder();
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
            if (current.Length > 0)
                yield return current.ToString();
        }
    }
}
