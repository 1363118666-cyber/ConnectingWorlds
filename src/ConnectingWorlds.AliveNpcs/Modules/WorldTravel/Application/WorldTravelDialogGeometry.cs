using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed record WorldTravelDialogLayout(
    WorldTravelRect Panel,
    WorldTravelRect Input,
    WorldTravelRect List,
    WorldTravelRect CancelButton,
    WorldTravelRect SaveButton,
    WorldTravelRect Status,
    int VisibleRows);

public static class WorldTravelDialogGeometry
{
    public static WorldTravelDialogLayout Rename(WorldTravelRect frame)
    {
        WorldTravelRect panel = CenteredPanel(frame, 560, 164, 128);
        var input = new WorldTravelRect(
            panel.X + 16,
            panel.Y + 64,
            Math.Max(1, panel.Width - 32),
            32);
        int maxButtonWidth = Math.Max(1, (panel.Width - 40) / 2);
        int buttonWidth = Math.Min(128, maxButtonWidth);
        int buttonY = panel.Bottom - 42;
        var save = new WorldTravelRect(panel.Right - buttonWidth - 16, buttonY, buttonWidth, 30);
        var cancel = new WorldTravelRect(save.X - buttonWidth - 8, buttonY, buttonWidth, 30);
        var status = new WorldTravelRect(
            panel.X + 16,
            panel.Bottom - 38,
            Math.Max(1, cancel.X - panel.X - 24),
            22);
        return new WorldTravelDialogLayout(
            panel, input, default, cancel, save, status, 0);
    }

    public static WorldTravelDialogLayout Knowledge(WorldTravelRect frame)
    {
        WorldTravelRect panel = CenteredPanel(frame, 660, 360, 140);
        var list = new WorldTravelRect(
            panel.X + 16,
            panel.Y + 58,
            Math.Max(1, panel.Width - 32),
            Math.Max(28, panel.Height - 108));
        int buttonWidth = Math.Min(120, Math.Max(1, panel.Width - 32));
        var cancel = new WorldTravelRect(
            panel.Right - buttonWidth - 16,
            panel.Bottom - 42,
            buttonWidth,
            30);
        var status = new WorldTravelRect(
            panel.X + 16,
            panel.Bottom - 36,
            Math.Max(1, cancel.X - panel.X - 24),
            22);
        int visibleRows = Math.Max(1, list.Height / 28);
        return new WorldTravelDialogLayout(
            panel, default, list, cancel, default, status, visibleRows);
    }

    public static WorldTravelRect Row(WorldTravelRect list, int row) =>
        new(list.X, list.Y + row * 28, list.Width, 26);

    private static WorldTravelRect CenteredPanel(
        WorldTravelRect frame,
        int maxWidth,
        int maxHeight,
        int minHeight)
    {
        int width = Math.Min(maxWidth, Math.Max(1, frame.Width - 24));
        int height = Math.Min(maxHeight, Math.Max(minHeight, frame.Height - 24));
        return new WorldTravelRect(
            frame.X + (frame.Width - width) / 2,
            frame.Y + (frame.Height - height) / 2,
            width,
            height);
    }
}