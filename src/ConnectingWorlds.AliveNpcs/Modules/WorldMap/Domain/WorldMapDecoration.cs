using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public enum WorldMapDecorationKind
{
    Route = 0,
    District = 1
}

public readonly record struct WorldMapDecoration(WorldMapDecorationKind Kind, string ColorId);

public static class WorldMapDecorationIds
{
    public const string Route = "route";
    public const string District = "district";

    public static string ToId(WorldMapDecorationKind kind) => kind == WorldMapDecorationKind.District
        ? District
        : Route;

    public static bool TryParse(string? value, out WorldMapDecorationKind kind)
    {
        string normalized = (value ?? "").Trim();
        if (string.Equals(normalized, Route, StringComparison.OrdinalIgnoreCase))
        {
            kind = WorldMapDecorationKind.Route;
            return true;
        }
        if (string.Equals(normalized, District, StringComparison.OrdinalIgnoreCase))
        {
            kind = WorldMapDecorationKind.District;
            return true;
        }
        kind = WorldMapDecorationKind.Route;
        return false;
    }
}