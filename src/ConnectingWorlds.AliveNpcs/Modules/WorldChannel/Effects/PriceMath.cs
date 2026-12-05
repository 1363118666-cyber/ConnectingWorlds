using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class PriceMath
{
    public static int Apply(int original, double multiplier)
    {
        if (original <= 0 || multiplier <= 0)
            return original;

        return Math.Max(1, (int)Math.Round(original * multiplier, MidpointRounding.AwayFromZero));
    }
}