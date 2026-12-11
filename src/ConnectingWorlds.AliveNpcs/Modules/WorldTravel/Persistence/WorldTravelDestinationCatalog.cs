using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed class WorldTravelDestinationCatalog
{
    public int SchemaVersion { get; set; } = 1;
    public List<TravelDestination> Destinations { get; set; } = new();

    public void Normalize()
    {
        SchemaVersion = 1;
        Destinations ??= new List<TravelDestination>();
        Destinations = Destinations
            .Where(destination => destination is not null && !string.IsNullOrWhiteSpace(destination.DestinationId))
            .GroupBy(destination => destination.DestinationId.Trim(), StringComparer.Ordinal)
            .Select(group => group.First())
            .ToList();
        foreach (TravelDestination destination in Destinations)
            destination.Normalize();
    }
}