using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed class TravelSession
{
    public bool IsActive { get; set; }
    public bool ReturnPending { get; set; }
    public string OrderId { get; set; } = "";
    public string DestinationId { get; set; } = "";
    public string DestinationNameSnapshot { get; set; } = "";
    public string LocationUniqueName { get; set; } = "";
    public int TileX { get; set; }
    public int TileY { get; set; }
    public int StartedDay { get; set; }
    public int StartedTime { get; set; }
    public List<string> CompanionNpcNames { get; set; } = new();

    public void Normalize()
    {
        OrderId = (OrderId ?? "").Trim();
        DestinationId = (DestinationId ?? "").Trim();
        DestinationNameSnapshot = (DestinationNameSnapshot ?? "").Trim();
        LocationUniqueName = (LocationUniqueName ?? "").Trim();
        CompanionNpcNames = TravelRules.NormalizeCompanions(CompanionNpcNames).ToList();
    }
}