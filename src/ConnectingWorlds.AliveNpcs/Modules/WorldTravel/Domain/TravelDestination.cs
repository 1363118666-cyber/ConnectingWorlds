using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed class TravelDestination
{
    public string DestinationId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string LocationUniqueName { get; set; } = "";
    public int TileX { get; set; }
    public int TileY { get; set; }
    public int FacingDirection { get; set; } = 2;
    public string KnowledgeEntryId { get; set; } = "";
    public string KnowledgeTitle { get; set; } = "";
    public string KnowledgeText { get; set; } = "";
    public List<string> Keywords { get; set; } = new();
    public int TicketPrice { get; set; } = 1000;
    public bool IsConfirmed { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;

    public bool IsUsable =>
        IsConfirmed
        && !string.IsNullOrWhiteSpace(DestinationId)
        && !string.IsNullOrWhiteSpace(DisplayName)
        && !string.IsNullOrWhiteSpace(LocationUniqueName)
        && TileX >= 0
        && TileY >= 0
        && TravelRules.IsValidPrice(TicketPrice);

    public void Normalize()
    {
        DestinationId = (DestinationId ?? "").Trim();
        DisplayName = (DisplayName ?? "").Trim();
        LocationUniqueName = (LocationUniqueName ?? "").Trim();
        KnowledgeEntryId = (KnowledgeEntryId ?? "").Trim();
        KnowledgeTitle = (KnowledgeTitle ?? "").Trim();
        KnowledgeText = (KnowledgeText ?? "").Trim();
        Keywords = (Keywords ?? new List<string>())
            .Select(keyword => (keyword ?? "").Trim())
            .Where(keyword => keyword.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        FacingDirection = FacingDirection is >= 0 and <= 3 ? FacingDirection : 2;
        if (CreatedUtc == default)
            CreatedUtc = DateTime.UtcNow;
        if (UpdatedUtc == default)
            UpdatedUtc = CreatedUtc;
    }
}