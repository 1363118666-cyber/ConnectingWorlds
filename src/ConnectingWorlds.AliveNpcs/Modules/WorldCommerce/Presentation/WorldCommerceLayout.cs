using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

public readonly record struct WorldCommerceRect(int X, int Y, int Width, int Height)
{
    public int Left => this.X;
    public int Top => this.Y;
    public int Right => this.X + this.Width;
    public int Bottom => this.Y + this.Height;
}

public sealed class WorldCommerceLayout
{
    public WorldCommerceRect Frame { get; init; }
    public WorldCommerceRect Header { get; init; }
    public WorldCommerceRect Wallet { get; init; }
    public WorldCommerceRect Close { get; init; }
    public WorldCommerceRect CategoryRail { get; init; }
    public WorldCommerceRect Content { get; init; }
    public WorldCommerceRect Detail { get; init; }
    public WorldCommerceRect OrdersButton { get; init; }
    public WorldCommerceRect EmptyIcon { get; init; }

    public static WorldCommerceLayout Calculate(WorldCommerceRect viewport)
    {
        int viewWidth = Math.Max(1, viewport.Width);
        int viewHeight = Math.Max(1, viewport.Height);
        int margin = Math.Clamp(Math.Min(viewWidth, viewHeight) / 24, 8, 24);
        // IClickableMenu draws in UI-screen space. Game1.uiViewport can carry a
        // negative world-space origin, so anchoring the frame to it clips the app.
        var frame = new WorldCommerceRect(
            margin,
            margin,
            Math.Max(1, viewWidth - margin * 2),
            Math.Max(1, viewHeight - margin * 2));

        int pad = Math.Clamp(Math.Min(frame.Width, frame.Height) / 50, 4, 10);
        int closeSize = Math.Clamp(frame.Height / 10, 24, 36);
        int headerHeight = Math.Clamp(frame.Height / 7, 40, 64);
        var header = new WorldCommerceRect(
            frame.X + pad,
            frame.Y + pad,
            Math.Max(1, frame.Width - pad * 2),
            headerHeight);
        var close = new WorldCommerceRect(
            header.Right - pad - closeSize,
            header.Y + Math.Max(0, (header.Height - closeSize) / 2),
            closeSize,
            closeSize);

        int walletWidth = Math.Clamp(header.Width / 4, 88, 180);
        int walletHeight = Math.Clamp(closeSize - 8, 20, 28);
        var wallet = new WorldCommerceRect(
            close.X - pad - walletWidth,
            header.Y + Math.Max(0, (header.Height - walletHeight) / 2),
            walletWidth,
            walletHeight);

        int bottomBarHeight = Math.Clamp(frame.Height / 14, 28, 40);
        int bodyTop = header.Bottom + pad;
        int bodyBottom = frame.Bottom - pad - bottomBarHeight - pad;
        int bodyHeight = Math.Max(1, bodyBottom - bodyTop);
        int categoryWidth = frame.Width >= 800 ? 88 : 56;
        int gap = Math.Max(4, pad);
        int detailWidth = frame.Width >= 1000 ? Math.Min(300, frame.Width / 3) : 0;
        int availableForMain = Math.Max(
            1,
            frame.Width - pad * 2 - categoryWidth - gap - (detailWidth > 0 ? detailWidth + gap : 0));
        var category = new WorldCommerceRect(
            frame.X + pad,
            bodyTop,
            categoryWidth,
            bodyHeight);
        var content = new WorldCommerceRect(
            category.Right + gap,
            bodyTop,
            availableForMain,
            bodyHeight);
        var detail = detailWidth > 0
            ? new WorldCommerceRect(content.Right + gap, bodyTop, detailWidth, bodyHeight)
            : new WorldCommerceRect(content.Right, bodyTop, 0, bodyHeight);
        var orders = new WorldCommerceRect(
            category.X,
            frame.Bottom - pad - bottomBarHeight,
            Math.Max(1, category.Width),
            bottomBarHeight);

        int iconSize = Math.Clamp(Math.Min(content.Width, content.Height) / 3, 40, 92);
        var emptyIcon = new WorldCommerceRect(
            content.X + Math.Max(0, (content.Width - iconSize) / 2),
            content.Y + Math.Max(0, (content.Height - iconSize) / 2),
            iconSize,
            iconSize);

        return new WorldCommerceLayout
        {
            Frame = frame,
            Header = header,
            Wallet = wallet,
            Close = close,
            CategoryRail = category,
            Content = content,
            Detail = detail,
            OrdersButton = orders,
            EmptyIcon = emptyIcon
        };
    }
}