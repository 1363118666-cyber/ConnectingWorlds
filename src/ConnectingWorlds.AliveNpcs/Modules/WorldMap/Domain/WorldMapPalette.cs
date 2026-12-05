using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public readonly record struct WorldMapPaletteColor(string Id, byte Red, byte Green, byte Blue);

public static class WorldMapPalette
{
    private static readonly WorldMapPaletteColor[] Palette =
    {
        new("bead-01", 184, 92, 74), new("bead-02", 199, 123, 88),
        new("bead-03", 211, 161, 74), new("bead-04", 216, 194, 138),
        new("bead-05", 143, 155, 90), new("bead-06", 111, 143, 91),
        new("bead-07", 79, 116, 89), new("bead-08", 79, 134, 134),
        new("bead-09", 93, 124, 138), new("bead-10", 97, 126, 168),
        new("bead-11", 132, 121, 157), new("bead-12", 141, 96, 120),
        new("bead-13", 184, 111, 123), new("bead-14", 164, 78, 71),
        new("bead-15", 154, 98, 61), new("bead-16", 125, 90, 68),
        new("bead-17", 106, 75, 58), new("bead-18", 133, 126, 116),
        new("bead-19", 108, 113, 115), new("bead-20", 131, 167, 182),
        new("bead-21", 114, 164, 137), new("bead-22", 164, 179, 93),
        new("bead-23", 212, 146, 98), new("bead-24", 203, 181, 143)
    };

    public static IReadOnlyList<WorldMapPaletteColor> All => Palette;

    public static bool IsValid(string? colorId)
    {
        return !string.IsNullOrWhiteSpace(colorId)
            && Palette.Any(color => string.Equals(color.Id, colorId, StringComparison.Ordinal));
    }

    public static WorldMapPaletteColor? Find(string? colorId)
    {
        foreach (WorldMapPaletteColor color in Palette)
        {
            if (string.Equals(color.Id, colorId, StringComparison.Ordinal))
                return color;
        }
        return null;
    }
}