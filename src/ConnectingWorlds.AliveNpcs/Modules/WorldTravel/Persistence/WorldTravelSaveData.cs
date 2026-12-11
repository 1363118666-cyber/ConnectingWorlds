using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed class WorldTravelSaveData
{
    public int SchemaVersion { get; set; } = 1;
    public List<TravelOrder> Orders { get; set; } = new();
    public TravelSession? ActiveSession { get; set; }

    public void Normalize()
    {
        SchemaVersion = 1;
        Orders ??= new List<TravelOrder>();
        Orders = Orders
            .Where(order => order is not null && !string.IsNullOrWhiteSpace(order.OrderId))
            .GroupBy(order => order.OrderId.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
        foreach (TravelOrder order in Orders)
            order.Normalize();

        if (ActiveSession is null)
            return;
        ActiveSession.Normalize();
        if (!ActiveSession.IsActive
            || string.IsNullOrWhiteSpace(ActiveSession.OrderId)
            || string.IsNullOrWhiteSpace(ActiveSession.DestinationId))
        {
            ActiveSession = null;
        }
    }
}