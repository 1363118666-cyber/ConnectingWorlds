using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal readonly record struct TvHeroRect(int X, int Y, int Width, int Height);

internal static class TvHeroLayout
{
    public static TvHeroRect Fit(
        int left,
        int top,
        int availableWidth,
        int sourceWidth,
        int sourceHeight,
        int maxHeight)
    {
        int widthLimit = Math.Max(1, availableWidth);
        int sourceW = Math.Max(1, sourceWidth);
        int sourceH = Math.Max(1, sourceHeight);
        int heightLimit = Math.Max(1, maxHeight);
        double aspect = sourceW / (double)sourceH;

        int height = Math.Min(heightLimit, Math.Max(1, (int)Math.Round(widthLimit / aspect)));
        int width = Math.Min(widthLimit, Math.Max(1, (int)Math.Round(height * aspect)));
        int x = left + Math.Max(0, (widthLimit - width) / 2);
        return new TvHeroRect(x, top, width, height);
    }
}
