using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class TvScrollMath
{
    public static int GetWheelLineDelta(int direction)
    {
        return -Math.Sign(direction);
    }
}