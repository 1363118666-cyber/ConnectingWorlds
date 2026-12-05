using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class TvImportanceMath
{
    public static int Roll(int lowWeight, int mediumWeight, int highWeight, Random random)
    {
        lowWeight = Math.Clamp(lowWeight, 0, 1000);
        mediumWeight = Math.Clamp(mediumWeight, 0, 1000);
        highWeight = Math.Clamp(highWeight, 0, 1000);

        if (lowWeight + mediumWeight + highWeight <= 0)
        {
            lowWeight = 60;
            mediumWeight = 30;
            highWeight = 10;
        }

        int total = lowWeight + mediumWeight + highWeight;
        int roll = random.Next(total);
        if (roll < lowWeight)
            return random.Next(2) == 0 ? 1 : 2;
        if (roll < lowWeight + mediumWeight)
            return 3;
        return random.Next(100) < 80 ? 4 : 5;
    }
}