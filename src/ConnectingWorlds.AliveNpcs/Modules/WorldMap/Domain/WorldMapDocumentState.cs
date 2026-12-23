using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

internal sealed class WorldMapDocumentState
{
    public WorldMapDocumentState(
        string?[] backgroundColors,
        WorldMapDecoration?[] decorations,
        string?[] placeIds)
    {
        this.BackgroundColors = backgroundColors;
        this.Decorations = decorations;
        this.PlaceIds = placeIds;
    }

    public string?[] BackgroundColors { get; }
    public WorldMapDecoration?[] Decorations { get; }
    public string?[] PlaceIds { get; }

    public bool Matches(WorldMapDocumentState other)
    {
        return this.BackgroundColors.SequenceEqual(other.BackgroundColors)
            && this.Decorations.SequenceEqual(other.Decorations)
            && this.PlaceIds.SequenceEqual(other.PlaceIds);
    }
}