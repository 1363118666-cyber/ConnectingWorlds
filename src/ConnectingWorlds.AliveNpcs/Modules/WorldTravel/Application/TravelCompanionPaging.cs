using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelCompanionPaging
{
    public const int PageSize = 8;

    public static int ClampScroll(int scroll, int count) =>
        Math.Clamp(scroll, 0, Math.Max(0, count - PageSize));

    public static int VisibleCount(int scroll, int count) =>
        Math.Clamp(count - Math.Max(0, scroll), 0, PageSize);
}