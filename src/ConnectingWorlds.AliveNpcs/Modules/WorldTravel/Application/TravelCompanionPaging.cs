using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelCompanionPaging
{
    public const int PageSize = 8;

    public static int ClampScroll(int scroll, int count) =>
        ClampScroll(scroll, count, PageSize);

    public static int ClampScroll(int scroll, int count, int capacity) =>
        Math.Clamp(scroll, 0, Math.Max(0, count - Math.Max(1, capacity)));

    public static int VisibleCount(int scroll, int count) =>
        VisibleCount(scroll, count, PageSize);

    public static int VisibleCount(int scroll, int count, int capacity) =>
        Math.Clamp(count - Math.Max(0, scroll), 0, Math.Max(0, capacity));
}