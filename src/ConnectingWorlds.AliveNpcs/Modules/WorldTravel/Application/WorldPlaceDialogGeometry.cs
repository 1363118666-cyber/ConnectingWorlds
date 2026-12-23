using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed record WorldPlaceDialogLayout(
    WorldTravelRect Panel,
    WorldTravelRect NameInput,
    WorldTravelRect KnowledgeList,
    WorldTravelRect SelectedSummary,
    WorldTravelRect CategorySelector,
    WorldTravelRect ColorSelector,
    WorldTravelRect AdjustButton,
    WorldTravelRect DeleteButton,
    WorldTravelRect CancelButton,
    WorldTravelRect SaveButton,
    WorldTravelRect Status,
    int VisibleRows);

public static class WorldPlaceDialogGeometry
{
    public static WorldPlaceDialogLayout Calculate(WorldTravelRect frame)
    {
        int width = Math.Min(640, Math.Max(1, frame.Width - 24));
        int height = Math.Min(360, Math.Max(280, frame.Height - 24));
        var panel = new WorldTravelRect(
            frame.X + (frame.Width - width) / 2,
            frame.Y + (frame.Height - height) / 2,
            width,
            height);
        int contentX = panel.X + 16;
        int contentWidth = Math.Max(1, panel.Width - 32);
        var name = new WorldTravelRect(contentX, panel.Y + 54, contentWidth, 32);
        var summary = new WorldTravelRect(contentX, panel.Y + 90, contentWidth, 20);

        int selectorGap = contentWidth >= 24 ? 10 : 0;
        int colorWidth = contentWidth >= 24 ? Math.Min(180, Math.Max(1, contentWidth / 3)) : 0;
        int categoryWidth = colorWidth > 0
            ? Math.Max(1, contentWidth - colorWidth - selectorGap)
            : contentWidth;
        var category = new WorldTravelRect(contentX, panel.Y + 112, categoryWidth, 26);
        var color = new WorldTravelRect(
            category.Right + selectorGap,
            panel.Y + 112,
            colorWidth,
            26);

        int buttonY = panel.Bottom - 40;
        var listTop = panel.Y + 144;
        var listHeight = Math.Max(28, buttonY - 36 - listTop);
        var list = new WorldTravelRect(contentX, listTop, contentWidth, listHeight);
        int buttonWidth = Math.Min(128, Math.Max(1, (panel.Width - 40) / 2));
        var save = new WorldTravelRect(panel.Right - buttonWidth - 16, buttonY, buttonWidth, 30);
        var cancel = new WorldTravelRect(save.X - buttonWidth - 8, buttonY, buttonWidth, 30);
        var delete = new WorldTravelRect(contentX, buttonY, 96, 30);
        var adjust = new WorldTravelRect(delete.Right + 8, buttonY, 96, 30);
        var status = new WorldTravelRect(contentX, buttonY - 26, Math.Max(1, panel.Right - contentX - 16), 22);
        int visibleRows = Math.Max(1, list.Height / 28);
        return new WorldPlaceDialogLayout(
            panel,
            name,
            list,
            summary,
            category,
            color,
            adjust,
            delete,
            cancel,
            save,
            status,
            visibleRows);
    }

    public static WorldTravelRect Row(WorldTravelRect list, int row) =>
        new(list.X, list.Y + row * 28, list.Width, 26);

    public static WorldTravelRect ColorSwatch(WorldTravelRect selector, int index, int count)
    {
        if (count <= 0)
            return new WorldTravelRect(selector.X, selector.Y, 1, 1);
        int clampedIndex = Math.Clamp(index, 0, count - 1);
        int labelWidth = Math.Min(42, Math.Max(0, selector.Width / 4));
        const int gap = 4;
        int available = Math.Max(1, selector.Width - labelWidth - gap * 2);
        int width = Math.Max(1, (available - (count - 1) * gap) / count);
        int height = Math.Max(1, Math.Min(18, selector.Height - 8));
        int totalWidth = count * width + (count - 1) * gap;
        int startX = selector.X + labelWidth + Math.Max(0, (available - totalWidth) / 2);
        return new WorldTravelRect(
            startX + clampedIndex * (width + gap),
            selector.Y + (selector.Height - height) / 2,
            width,
            height);
    }

    public static int CategoryDropdownRows(WorldPlaceDialogLayout dialog)
    {
        int available = Math.Max(0, dialog.Status.Y - dialog.CategorySelector.Bottom - 6);
        return Math.Clamp(available / 26, 1, 7);
    }

    public static WorldTravelRect CategoryDropdown(WorldPlaceDialogLayout dialog, int optionCount)
    {
        int rows = Math.Clamp(optionCount, 0, CategoryDropdownRows(dialog));
        int height = Math.Max(1, rows) * 26 + 6;
        return new WorldTravelRect(
            dialog.CategorySelector.X,
            dialog.CategorySelector.Bottom + 2,
            dialog.CategorySelector.Width,
            height);
    }

    public static WorldTravelRect CategoryDropdownRow(WorldTravelRect dropdown, int row) =>
        new(dropdown.X + 3, dropdown.Y + 3 + row * 26, Math.Max(1, dropdown.Width - 6), 24);
}