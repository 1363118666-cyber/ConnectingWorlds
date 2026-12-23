using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed record WorldTravelPurchaseDialogLayout(
    WorldTravelRect Panel,
    WorldTravelRect Destination,
    WorldTravelRect DateRow,
    WorldTravelRect PreviousDayButton,
    WorldTravelRect DateValue,
    WorldTravelRect NextDayButton,
    WorldTravelRect TimeRow,
    WorldTravelRect PreviousTimeButton,
    WorldTravelRect TimeValue,
    WorldTravelRect NextTimeButton,
    WorldTravelRect Companions,
    WorldTravelRect Price,
    WorldTravelRect Warning,
    WorldTravelRect Status,
    WorldTravelRect CancelButton,
    WorldTravelRect ConfirmButton);

public static class WorldTravelPurchaseDialogGeometry
{
    public static WorldTravelPurchaseDialogLayout Calculate(WorldTravelRect frame)
    {
        int width = Math.Min(620, Math.Max(1, frame.Width - 24));
        int height = Math.Min(340, Math.Max(300, frame.Height - 24));
        var panel = new WorldTravelRect(
            frame.X + (frame.Width - width) / 2,
            frame.Y + (frame.Height - height) / 2,
            width,
            height);
        int contentX = panel.X + 16;
        int contentWidth = Math.Max(1, panel.Width - 32);

        var destination = new WorldTravelRect(contentX, panel.Y + 42, contentWidth, 22);
        WorldTravelRect dateRow = StepRow(panel, contentX, contentWidth, panel.Y + 72, out WorldTravelRect previousDay, out WorldTravelRect dateValue, out WorldTravelRect nextDay);
        WorldTravelRect timeRow = StepRow(panel, contentX, contentWidth, panel.Y + 106, out WorldTravelRect previousTime, out WorldTravelRect timeValue, out WorldTravelRect nextTime);
        var companions = new WorldTravelRect(contentX, panel.Y + 140, contentWidth, 20);
        var price = new WorldTravelRect(contentX, panel.Y + 166, contentWidth, 20);
        int buttonY = panel.Bottom - 42;
        var status = new WorldTravelRect(contentX, buttonY - 38, contentWidth, 22);
        var warning = new WorldTravelRect(
            contentX,
            panel.Y + 192,
            contentWidth,
            Math.Clamp(status.Y - (panel.Y + 192) - 6, 38, 48));

        int maxButtonWidth = Math.Max(1, (panel.Width - 40) / 2);
        int buttonWidth = Math.Min(128, maxButtonWidth);
        var confirm = new WorldTravelRect(panel.Right - buttonWidth - 16, buttonY, buttonWidth, 30);
        var cancel = new WorldTravelRect(confirm.X - buttonWidth - 8, buttonY, buttonWidth, 30);

        return new WorldTravelPurchaseDialogLayout(
            panel,
            destination,
            dateRow,
            previousDay,
            dateValue,
            nextDay,
            timeRow,
            previousTime,
            timeValue,
            nextTime,
            companions,
            price,
            warning,
            status,
            cancel,
            confirm);
    }

    private static WorldTravelRect StepRow(
        WorldTravelRect panel,
        int x,
        int width,
        int y,
        out WorldTravelRect previous,
        out WorldTravelRect value,
        out WorldTravelRect next)
    {
        var row = new WorldTravelRect(x, y, width, 28);
        previous = new WorldTravelRect(row.X + 104, row.Y, 32, row.Height);
        next = new WorldTravelRect(row.Right - 32, row.Y, 32, row.Height);
        value = new WorldTravelRect(
            previous.Right + 4,
            row.Y,
            Math.Max(1, next.X - previous.Right - 8),
            row.Height);
        return row;
    }
}