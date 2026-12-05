using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public sealed record WorldMapBuiltinPlace(
    string PlaceId,
    string ColorId,
    string KnowledgeId,
    string DisplayNameKey);

public static class WorldMapBuiltinCatalog
{
    public const string SourcePresetId = "world-map";
    public const int SourcePresetVersion = 1;

    private static readonly WorldMapBuiltinPlace[] Places =
    {
        new("zuzu_city", "bead-08", "world-location-zuzu-city", "world-map.preset.zuzu-city"),
        new("calico_desert", "bead-02", "world-location-calico-desert", "world-map.preset.calico-desert"),
        new("ginger_island", "bead-03", "world-location-ginger-island", "world-map.preset.ginger-island"),
        new("fern_islands", "bead-05", "world-location-fern-islands", "world-map.preset.fern-islands"),
        new("grampleton", "bead-22", "world-location-grampleton", "world-map.preset.grampleton")
    };

    public static IReadOnlyList<WorldMapBuiltinPlace> All { get; } = Array.AsReadOnly(Places);

    public static bool TryFind(string? placeId, out WorldMapBuiltinPlace place)
    {
        string id = (placeId ?? "").Trim();
        place = Places.FirstOrDefault(candidate =>
            string.Equals(candidate.PlaceId, id, StringComparison.Ordinal))!;
        return place is not null;
    }
}