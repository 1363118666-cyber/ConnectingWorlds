using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed class TravelOrder
{
    public string OrderId { get; set; } = "";
    public string DestinationId { get; set; } = "";
    public string DestinationNameSnapshot { get; set; } = "";
    public string LocationUniqueNameSnapshot { get; set; } = "";
    public int TileX { get; set; }
    public int TileY { get; set; }
    public string KnowledgeEntryIdSnapshot { get; set; } = "";
    public string KnowledgeTitleSnapshot { get; set; } = "";
    public string KnowledgeTextSnapshot { get; set; } = "";
    public List<string> KeywordSnapshots { get; set; } = new();
    public int DepartureDay { get; set; }
    public int DepartureTime { get; set; }
    public List<string> CompanionNpcNames { get; set; } = new();
    public List<TravelCompanionState> Companions { get; set; } = new();
    public int PricePaid { get; set; }
    public TravelOrderStatus Status { get; set; } = TravelOrderStatus.Scheduled;
    public int RescheduleCount { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime PaidUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedUtc { get; set; }
    public int CompletedTotalDay { get; set; }

    public bool IsIncomplete => TravelRules.IsIncomplete(Status);

    public void Normalize()
    {
        OrderId = (OrderId ?? "").Trim();
        DestinationId = (DestinationId ?? "").Trim();
        DestinationNameSnapshot = (DestinationNameSnapshot ?? "").Trim();
        LocationUniqueNameSnapshot = (LocationUniqueNameSnapshot ?? "").Trim();
        KnowledgeEntryIdSnapshot = (KnowledgeEntryIdSnapshot ?? "").Trim();
        KnowledgeTitleSnapshot = (KnowledgeTitleSnapshot ?? "").Trim();
        KnowledgeTextSnapshot = (KnowledgeTextSnapshot ?? "").Trim();
        KeywordSnapshots = (KeywordSnapshots ?? new List<string>())
            .Select(keyword => (keyword ?? "").Trim())
            .Where(keyword => keyword.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        CompanionNpcNames = TravelRules.NormalizeCompanions(CompanionNpcNames).ToList();
        Companions = (Companions ?? new List<TravelCompanionState>())
            .Where(companion => companion is not null)
            .ToList();
        foreach (TravelCompanionState companion in Companions)
            companion.Normalize(OrderId);
        Companions = Companions
            .Where(companion => !string.IsNullOrWhiteSpace(companion.NpcName))
            .GroupBy(companion => companion.NpcName, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
        foreach (string name in CompanionNpcNames)
        {
            if (Companions.All(companion => !string.Equals(companion.NpcName, name, StringComparison.OrdinalIgnoreCase)))
                Companions.Add(new TravelCompanionState { NpcName = name, MemoryId = TravelMemoryIds.Trip(OrderId, name) });
        }
        foreach (TravelCompanionState companion in Companions)
            companion.Normalize(OrderId);
        if (CreatedUtc == default)
            CreatedUtc = DateTime.UtcNow;
        if (PaidUtc == default)
            PaidUtc = CreatedUtc;
        RescheduleCount = Math.Max(0, RescheduleCount);
        CompletedTotalDay = Math.Max(0, CompletedTotalDay);
    }
}