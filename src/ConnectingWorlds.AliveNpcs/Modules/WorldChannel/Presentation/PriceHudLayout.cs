namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class PriceHudLayout
{
    private const int ScreenMargin = 16;

    // RenderedHud draws in UI screen space. Game1.uiViewport can have a negative
    // world-space origin when zoom and UI scale differ, so adding it moves the
    // icon off-screen.
    public static (int X, int Y) GetIconTopLeft(int viewportX, int viewportY)
    {
        _ = viewportX;
        _ = viewportY;
        return (ScreenMargin, ScreenMargin);
    }
}
