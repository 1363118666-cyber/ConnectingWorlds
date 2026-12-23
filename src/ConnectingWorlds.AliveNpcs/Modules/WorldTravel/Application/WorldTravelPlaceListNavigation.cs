using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class WorldTravelPlaceListNavigation
{
    public static int IndexAfterRemoval(int selectedIndex, int remainingCount)
    {
        if (remainingCount <= 0)
            return -1;
        return Math.Clamp(selectedIndex, 0, remainingCount - 1);
    }

    public static int ScrollAfterRemoval(int scroll, int remainingCount, int visibleRows)
    {
        int max = Math.Max(0, remainingCount - Math.Max(1, visibleRows));
        return Math.Clamp(scroll, 0, max);
    }
}