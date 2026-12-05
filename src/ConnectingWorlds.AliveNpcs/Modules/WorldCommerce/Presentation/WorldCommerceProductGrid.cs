using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

public readonly record struct WorldCommerceProductGridMetrics(
    int Columns,
    int CardWidth,
    int CardHeight,
    int Gap,
    int VisibleRows);

/// <summary>Adaptive product-card grid geometry independent of SpriteBatch drawing.</summary>
public static class WorldCommerceProductGridLayout
{
    private const int MinimumColumns = 2;
    private const int MaximumColumns = 5;
    private const int TargetCardWidth = 170;

    public static WorldCommerceProductGridMetrics Calculate(WorldCommerceRect area, int itemCount)
    {
        int width = Math.Max(1, area.Width);
        int height = Math.Max(1, area.Height);
        int gap = Math.Clamp(width / 80, 6, 10);
        int columns = Math.Clamp(
            (width + gap) / (TargetCardWidth + gap),
            MinimumColumns,
            MaximumColumns);
        int cardWidth = Math.Max(1, (width - gap * (columns - 1)) / columns);
        int preferredHeight = (int)Math.Round(cardWidth * 0.8);
        int cardHeight = Math.Clamp(preferredHeight, 84, 148);
        cardHeight = Math.Min(cardHeight, Math.Max(1, height));
        int visibleRows = Math.Max(1, (height + gap) / (cardHeight + gap));
        return new WorldCommerceProductGridMetrics(
            columns,
            cardWidth,
            cardHeight,
            gap,
            visibleRows);
    }

    public static WorldCommerceRect CardRect(
        WorldCommerceRect area,
        WorldCommerceProductGridMetrics grid,
        int visibleIndex)
    {
        int safeIndex = Math.Max(0, visibleIndex);
        int column = safeIndex % Math.Max(1, grid.Columns);
        int row = safeIndex / Math.Max(1, grid.Columns);
        return new WorldCommerceRect(
            area.X + column * (grid.CardWidth + grid.Gap),
            area.Y + row * (grid.CardHeight + grid.Gap),
            grid.CardWidth,
            grid.CardHeight);
    }

    public static int VisibleItemCount(WorldCommerceProductGridMetrics grid, int itemCount)
    {
        return Math.Min(
            Math.Max(0, itemCount),
            Math.Max(1, grid.Columns) * Math.Max(1, grid.VisibleRows));
    }
}