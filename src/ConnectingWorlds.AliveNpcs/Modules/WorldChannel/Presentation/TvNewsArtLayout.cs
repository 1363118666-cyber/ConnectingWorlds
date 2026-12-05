using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal readonly record struct TvNewsRect(int X, int Y, int Width, int Height);

internal static class TvNewsArtLayout
{
    private const int HeaderWidthPercent = 54;
    private const int HeaderMaxWidth = 320;
    private const int HeaderTopInset = 6;

    public static TvNewsRect FitHeader(
        int left,
        int top,
        int availableWidth,
        int sourceWidth,
        int sourceHeight)
    {
        int widthLimit = Math.Max(1, availableWidth);
        int targetWidth = Math.Min(
            HeaderMaxWidth,
            Math.Max(1, widthLimit * HeaderWidthPercent / 100));
        int targetHeight = Math.Max(
            1,
            (int)Math.Round(targetWidth * Math.Max(1, sourceHeight) / (double)Math.Max(1, sourceWidth)));
        int x = left + Math.Max(0, (widthLimit - targetWidth) / 2);
        return new TvNewsRect(x, top + HeaderTopInset, targetWidth, targetHeight);
    }

    public static int GetHeroTopAfterHeader(TvNewsRect header, int gap)
    {
        return header.Y + header.Height + Math.Max(0, gap);
    }

    public static TvNewsRect GetFrameBackgroundBounds(TvNewsRect panel)
    {
        // The generated frame has transparent padding inside its opaque edges.
        // Painting the background under the whole panel prevents the dark game
        // backdrop from showing through that padding.
        return panel;
    }

    public static TvNewsRect GetTitleBounds(TvNewsRect header)
    {
        int horizontalInset = Math.Max(1, header.Width * 4 / 25);
        int titleWidth = Math.Max(1, header.Width - horizontalInset * 2);
        int titleY = header.Y + header.Height * 27 / 100;
        int titleHeight = Math.Max(1, header.Height * 36 / 100);
        return new TvNewsRect(
            header.X + horizontalInset,
            titleY,
            titleWidth,
            titleHeight);
    }
}
