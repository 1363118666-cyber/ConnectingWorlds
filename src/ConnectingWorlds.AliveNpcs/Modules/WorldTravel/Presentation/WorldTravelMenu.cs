using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

internal enum WorldTravelTab
{
    Destinations = 0,
    Tickets = 1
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
    private int destinationScroll;
    private int ticketScroll;
    private int companionScroll;
    private string status = "";
    private bool statusIsError;

    public WorldTravelMenu(ITranslationHelper translation, WorldTravelModule module)
        : base(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height, showUpperRightCloseButton: false)
    {
        this.translation = translation;
        this.module = module;
        this.selectedDestinationIndex = this.module.Catalog.Destinations.Count > 0 ? 0 : -1;
        this.selectedTicketIndex = this.module.SaveData.Orders.Count > 0 ? 0 : -1;
        if (this.module.LoadError.Length > 0)
            this.SetStatus(this.T("world-travel.status.load-failed"), true);
        else if (this.module.Catalog.Destinations.Count == 0)
            this.SetStatus(this.T("world-travel.status.no-destinations"));
    }

    public override void draw(SpriteBatch b)
    {
        Rectangle frame = this.Frame;
        this.DrawBackground(b);
        IClickableMenu.drawTextureBox(b, frame.X, frame.Y, frame.Width, frame.Height, Color.White);
        this.DrawHeader(b, frame);
        this.DrawTabs(b, frame);
        if (this.tab == WorldTravelTab.Destinations)
            this.DrawDestinationsTab(b, frame);
        else
            this.DrawTicketsTab(b, frame);
        this.DrawBottomBar(b, frame);
        base.draw(b);
        this.drawMouse(b);
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        Rectangle frame = this.Frame;
        if (this.CloseButton(frame).Contains(x, y))
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu();
            return;
        }

        if (this.DestinationsTab(frame).Contains(x, y))
        {
            this.tab = WorldTravelTab.Destinations;
            Game1.playSound("smallSelect");
            return;
        }
        if (this.TicketsTab(frame).Contains(x, y))
        {
            this.tab = WorldTravelTab.Tickets;
            Game1.playSound("smallSelect");
            return;
        }

        if (this.tab == WorldTravelTab.Destinations)
        {
            if (this.TryClickDestinationRow(x, y, frame))
                return;
            if (this.KnowledgeButton(frame).Contains(x, y))
            {
                this.CycleKnowledge();
                return;
            }
            if (this.BuyButton(frame).Contains(x, y))
            {
                this.BuySelectedDestination();
                return;
            }
            if (this.TryClickCompanion(x, y, frame))
                return;
        }
        else
        {
            if (this.TryClickTicketRow(x, y, frame))
                return;
            if (this.CancelButton(frame).Contains(x, y))
            {
                this.CancelSelectedTicket();
                return;
            }
        }
    }

    public override void receiveScrollWheelAction(int direction)
    {
        Rectangle frame = this.Frame;
        if (this.tab == WorldTravelTab.Destinations)
        {
            if (this.CompanionArea(frame).Contains(Game1.getMouseX(), Game1.getMouseY()))
            {
                int count = this.module.AvailableNpcs.Count;
                this.companionScroll = TravelCompanionPaging.ClampScroll(
                    this.companionScroll - Math.Sign(direction),
                    count);
                return;
            }

            this.destinationScroll = Math.Clamp(
                this.destinationScroll - Math.Sign(direction) * 2,
                0,
                Math.Max(0, this.module.Catalog.Destinations.Count - this.VisibleRows(frame)));
        }
        else
        {
            this.ticketScroll = Math.Clamp(
                this.ticketScroll - Math.Sign(direction) * 2,
                0,
                Math.Max(0, this.module.SaveData.Orders.Count - this.VisibleRows(frame)));
        }
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape)
        {
            Game1.playSound("bigDeSelect");
            this.exitThisMenu();
        }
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
    private Rectangle LeftList(Rectangle frame) => ToRectangle(this.Layout.LeftList);
    private Rectangle Details(Rectangle frame) => ToRectangle(this.Layout.Details);
    private Rectangle RecordButton(Rectangle frame) => ToRectangle(this.Layout.RecordButton);
    private Rectangle BuyButton(Rectangle frame) => ToRectangle(this.Layout.BuyButton);
    private Rectangle CancelButton(Rectangle frame) => ToRectangle(this.Layout.CancelButton);
    private Rectangle BottomBar(Rectangle frame) => ToRectangle(this.Layout.BottomBar);

    private static Rectangle ToRectangle(WorldTravelRect rect) =>
        new(rect.X, rect.Y, rect.Width, rect.Height);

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
        int companionLabelOffset = this.Compact ? 98 : 186;
        this.DrawText(b, selectedDestination.DisplayName, new Vector2(details.X + 14, details.Y + titleOffset), Ink, 0.92f);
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
        IReadOnlyList<string> names = this.module.AvailableNpcs;
        if (names.Count == 0)
        {
            this.DrawText(b, this.T("world-travel.label.none"),
                new Vector2(details.X + 14, details.Y + (this.Compact ? 114 : 214)), MutedInk, 0.70f);
            return;
        }

        this.companionScroll = TravelCompanionPaging.ClampScroll(this.companionScroll, names.Count);
        int visible = TravelCompanionPaging.VisibleCount(this.companionScroll, names.Count);
        for (int slot = 0; slot < visible; slot++)
        {
            int index = this.companionScroll + slot;
            Rectangle rect = this.CompanionRect(details, slot);
            string name = names[index];
            bool selected = this.selectedCompanions.Contains(name);
            b.Draw(Game1.staminaRect, rect, selected ? new Color(204, 229, 218) : new Color(245, 233, 206));
            this.DrawOutline(b, rect, selected ? Accent : new Color(180, 151, 105), 1);
            this.DrawFitText(b, name, new Rectangle(rect.X + 6, rect.Y + 4, rect.Width - 12, 20), Ink, 0.68f);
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
            : string.Join(", ", selectedOrder.CompanionNpcNames);
        this.DrawWrappedText(b, this.T("world-travel.label.companions") + ": " + companions,
            new Rectangle(details.X + 14, details.Y + companionsOffset, details.Width - 28, companionsHeight),
            Ink, 0.70f, 2);
        this.DrawFitText(b, this.T(this.StatusKey(selectedOrder.Status)),
            new Rectangle(details.X + 14, details.Y + statusOffset, details.Width - 28, 22), AccentDark, 0.74f);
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

    private void DrawButton(SpriteBatch b, Rectangle rect, string label, bool enabled, bool accent)
    {
        bool hover = rect.Contains(Game1.getMouseX(), Game1.getMouseY());
        Color fill = !enabled ? Disabled : accent ? Accent : hover ? new Color(252, 245, 225) : Panel;
        b.Draw(Game1.staminaRect, rect, fill);
        this.DrawOutline(b, rect, enabled ? (accent ? AccentDark : new Color(170, 140, 93)) : new Color(185, 175, 155), 1);
        this.DrawCenteredText(b, label, rect, enabled ? (accent ? Color.White : Ink) : MutedInk, 0.72f);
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
        IReadOnlyList<string> names = this.module.AvailableNpcs;
        this.companionScroll = TravelCompanionPaging.ClampScroll(this.companionScroll, names.Count);
        int visible = TravelCompanionPaging.VisibleCount(this.companionScroll, names.Count);
        for (int slot = 0; slot < visible; slot++)
        {
            if (!this.CompanionRect(details, slot).Contains(x, y))
                continue;
            string name = names[this.companionScroll + slot];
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


    private void CycleKnowledge()
    {
        TravelDestination? destination = this.SelectedDestination;
        if (destination is null)
        {
            this.SetStatus(this.T("world-travel.status.select-destination"), true);
            return;
        }

        TravelKnowledgeSelectionResult result = this.module.CycleDestinationKnowledge(destination.DestinationId);
        if (result.Status == TravelKnowledgeSelectionStatus.Success)
        {
            string title = result.Entry?.Title ?? destination.LocationUniqueName;
            this.SetStatus(this.T("world-travel.status.knowledge-linked")
                .ToString()
                .Replace("{title}", title, StringComparison.Ordinal));
            Game1.playSound("smallSelect");
            return;
        }

        string key = result.Status == TravelKnowledgeSelectionStatus.NoKnowledge
            ? "world-travel.status.knowledge-none"
            : "world-travel.status.knowledge-failed";
        this.SetStatus(this.T(key), true);
        Game1.playSound("cancel");
    }

    private void BuySelectedDestination()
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

        TravelPurchaseResult result = this.module.TryPurchase(destination.DestinationId, this.selectedCompanions.ToList());
        if (result.Status == TravelPurchaseStatus.Success)
        {
            this.tab = WorldTravelTab.Tickets;
            this.selectedTicketIndex = this.module.SaveData.Orders.Count - 1;
            this.SetStatus(this.T("world-travel.status.purchase-success"));
            Game1.playSound("purchase");
        }
        else if (result.Status == TravelPurchaseStatus.HostUnavailable)
        {
            this.SetStatus(this.T("world-travel.status.host-unavailable"), true);
            Game1.playSound("cancel");
        }
        else
        {
            this.SetStatus(this.T("world-travel.status.purchase-failed"), true);
            Game1.playSound("cancel");
        }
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
        this.module.IsKnowledgeAvailable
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

    private Rectangle KnowledgeButton(Rectangle frame)
    {
        Rectangle details = this.Details(frame);
        int width = this.Compact ? 92 : 104;
        return new Rectangle(
            details.Right - width - 14,
            details.Y + (this.Compact ? 68 : 102),
            width,
            24);
    }

    private Rectangle CompanionArea(Rectangle frame)
    {
        Rectangle details = this.Details(frame);
        int start = details.Y + (this.Compact ? 98 : 186);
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