using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public readonly record struct WorldTravelRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;

    public bool Contains(int x, int y) => x >= X && y >= Y && x < Right && y < Bottom;

    public bool IntersectsWith(WorldTravelRect other) =>
        X < other.Right && Right > other.X && Y < other.Bottom && Bottom > other.Y;
}

public sealed record WorldTravelMenuLayout(
    WorldTravelRect Frame,
    WorldTravelRect Header,
    WorldTravelRect DestinationsTab,
    WorldTravelRect TicketsTab,
    WorldTravelRect PlacesTab,
    WorldTravelRect LeftList,
    WorldTravelRect Details,
    WorldTravelRect BottomBar,
    WorldTravelRect RecordButton,
    WorldTravelRect BuyButton,
    WorldTravelRect CancelButton,
    WorldTravelRect DestinationStatus,
    WorldTravelRect TicketStatus,
    WorldTravelRect RenameButton,
    WorldTravelRect KnowledgeButton,
    WorldTravelRect CompanionSearch,
    WorldTravelRect CompanionList,
    bool Compact);

public static class WorldTravelMenuGeometry
{
    public static WorldTravelMenuLayout Calculate(int viewportWidth, int viewportHeight)
    {
        int width = Math.Min(980, Math.Max(1, viewportWidth - 16));
        int height = Math.Min(640, Math.Max(1, viewportHeight - 16));
        var frame = new WorldTravelRect(
            Math.Max(0, (viewportWidth - width) / 2),
            Math.Max(0, (viewportHeight - height) / 2),
            width,
            height);
        bool compact = width < 800 || height < 560;
        int side = compact ? 12 : 24;
        int margin = compact ? 8 : 16;
        int headerHeight = compact ? 40 : 54;
        var header = new WorldTravelRect(
            frame.X + margin,
            frame.Y + margin,
            Math.Max(1, frame.Width - margin * 2),
            headerHeight);

        int tabY = frame.Y + (compact ? 52 : 76);
        int tabHeight = compact ? 28 : 34;
        int tabWidth = compact ? 150 : 170;
        var destinationsTab = new WorldTravelRect(frame.X + side, tabY, tabWidth, tabHeight);
        var ticketsTab = new WorldTravelRect(destinationsTab.Right + 8, tabY, tabWidth, tabHeight);
        var placesTab = new WorldTravelRect(ticketsTab.Right + 8, tabY, tabWidth, tabHeight);

        int contentTop = frame.Y + (compact ? 84 : 126);
        int bottomHeight = 38;
        var bottomBar = new WorldTravelRect(
            frame.X + side,
            frame.Bottom - (compact ? 46 : 54),
            Math.Max(1, frame.Width - side * 2),
            bottomHeight);
        int contentBottom = Math.Max(contentTop + 1, bottomBar.Y - 8);
        int contentHeight = Math.Max(1, contentBottom - contentTop);
        int leftWidth = compact
            ? Math.Clamp((frame.Width * 36) / 100, 150, 260)
            : 410;
        var leftList = new WorldTravelRect(frame.X + side, contentTop, leftWidth, contentHeight);
        int detailsX = leftList.Right + (compact ? 8 : 20);
        var details = new WorldTravelRect(
            detailsX,
            contentTop,
            Math.Max(1, frame.Right - side - detailsX),
            contentHeight);

        int gap = 8;
        int recordWidth = compact ? 110 : 210;
        int buyWidth = compact ? 100 : 160;
        int cancelWidth = compact ? 110 : 160;
        var record = new WorldTravelRect(bottomBar.X, bottomBar.Y, recordWidth, bottomBar.Height);
        var buy = new WorldTravelRect(record.Right + gap, bottomBar.Y, buyWidth, bottomBar.Height);
        var cancel = new WorldTravelRect(bottomBar.X, bottomBar.Y, cancelWidth, bottomBar.Height);
        int destinationStatusX = buy.Right + gap;
        var destinationStatus = new WorldTravelRect(
            destinationStatusX,
            bottomBar.Y,
            Math.Max(1, bottomBar.Right - destinationStatusX),
            bottomBar.Height);
        int ticketStatusX = cancel.Right + gap;
        var ticketStatus = new WorldTravelRect(
            ticketStatusX,
            bottomBar.Y,
            Math.Max(1, bottomBar.Right - ticketStatusX),
            bottomBar.Height);

        var renameButton = new WorldTravelRect(
            details.Right - (compact ? 76 : 96) - 14,
            details.Y + (compact ? 4 : 8),
            compact ? 76 : 96,
            compact ? 24 : 28);
        var knowledgeButton = new WorldTravelRect(
            details.Right - (compact ? 92 : 104) - 14,
            details.Y + (compact ? 62 : 98),
            compact ? 92 : 104,
            24);
        var companionSearch = new WorldTravelRect(
            details.X + 14,
            details.Y + (compact ? 112 : 204),
            Math.Max(1, details.Width - 28),
            compact ? 30 : 32);
        var companionList = new WorldTravelRect(
            companionSearch.X,
            companionSearch.Bottom + 4,
            companionSearch.Width,
            Math.Max(1, details.Bottom - companionSearch.Bottom - 8));

        return new WorldTravelMenuLayout(
            frame,
            header,
            destinationsTab,
            ticketsTab,
            placesTab,
            leftList,
            details,
            bottomBar,
            record,
            buy,
            cancel,
            destinationStatus,
            ticketStatus,
            renameButton,
            knowledgeButton,
            companionSearch,
            companionList,
            compact);
    }

    public static int CompanionColumns(WorldTravelRect list) => list.Width >= 260 ? 2 : 1;

    public static int CompanionCapacity(WorldTravelRect details, bool compact)
    {
        var list = new WorldTravelRect(
            details.X + 14,
            details.Y + (compact ? 146 : 240),
            Math.Max(1, details.Width - 28),
            Math.Max(1, details.Bottom - (details.Y + (compact ? 146 : 240)) - 4));
        int rowHeight = compact ? 24 : 32;
        int rows = Math.Max(1, list.Height / rowHeight);
        return Math.Clamp(rows * CompanionColumns(list), 1, TravelCompanionPaging.PageSize);
    }

    public static WorldTravelRect CompanionRect(WorldTravelRect details, int index, bool compact)
    {
        var list = new WorldTravelRect(
            details.X + 14,
            details.Y + (compact ? 146 : 240),
            Math.Max(1, details.Width - 28),
            Math.Max(1, details.Bottom - (details.Y + (compact ? 146 : 240)) - 4));
        int columns = CompanionColumns(list);
        int gap = 8;
        int width = Math.Max(1, (list.Width - (columns - 1) * gap) / columns);
        int rowHeight = compact ? 24 : 32;
        int column = index % columns;
        int row = index / columns;
        return new WorldTravelRect(
            list.X + column * (width + gap),
            list.Y + row * rowHeight,
            width,
            Math.Max(1, rowHeight - 4));
    }
}