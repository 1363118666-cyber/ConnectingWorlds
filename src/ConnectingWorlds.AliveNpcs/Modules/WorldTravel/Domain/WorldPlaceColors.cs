using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed record WorldPlaceColorOption(string Id, uint Rgb);

/// <summary>Stable color keys for player-linked places. Rendering maps RGB values to the game color type.</summary>
public static class WorldPlaceColors
{
    public const string DefaultId = "teal";
    public const string Teal = "teal";
    public const string Blue = "blue";
    public const string Gold = "gold";
    public const string Rose = "rose";
    public const string Violet = "violet";
    public const string Orange = "orange";

    private static readonly WorldPlaceColorOption[] Options =
    {
        new(Teal, 0x30A07E),
        new(Blue, 0x3F82D6),
        new(Gold, 0xD7A13A),
        new(Rose, 0xCF6A82),
        new(Violet, 0x8466BC),
        new(Orange, 0xD96E3F)
    };

    public static IReadOnlyList<WorldPlaceColorOption> All { get; } = Array.AsReadOnly(Options);

    public static string Normalize(string? colorId)
    {
        string value = (colorId ?? "").Trim();
        foreach (WorldPlaceColorOption option in Options)
        {
            if (string.Equals(option.Id, value, StringComparison.OrdinalIgnoreCase))
                return option.Id;
        }
        return DefaultId;
    }

    public static WorldPlaceColorOption Get(string? colorId)
    {
        string normalized = Normalize(colorId);
        foreach (WorldPlaceColorOption option in Options)
        {
            if (string.Equals(option.Id, normalized, StringComparison.Ordinal))
                return option;
        }
        return Options[0];
    }
}