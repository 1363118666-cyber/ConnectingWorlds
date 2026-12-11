using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed record TravelKnowledgeState(
    string EntryId,
    string Title,
    string Text,
    List<string> Keywords,
    DateTime UpdatedUtc);

public static class TravelKnowledgeSnapshot
{
    public static TravelKnowledgeState Capture(TravelDestination destination) =>
        new(
            (destination.KnowledgeEntryId ?? "").Trim(),
            (destination.KnowledgeTitle ?? "").Trim(),
            (destination.KnowledgeText ?? "").Trim(),
            (destination.Keywords ?? new List<string>()).ToList(),
            destination.UpdatedUtc);

    public static void Restore(TravelDestination destination, TravelKnowledgeState state)
    {
        destination.KnowledgeEntryId = state.EntryId;
        destination.KnowledgeTitle = state.Title;
        destination.KnowledgeText = state.Text;
        destination.Keywords = state.Keywords.ToList();
        destination.UpdatedUtc = state.UpdatedUtc;
    }

    public static void Apply(
        TravelDestination destination,
        WorldKnowledgeBridgeEntry? entry,
        string fallbackTitle,
        string fallbackText,
        string fallbackKeyword)
    {
        destination.KnowledgeEntryId = (entry?.Id ?? "").Trim();
        destination.KnowledgeTitle = NonEmpty(entry?.Title, fallbackTitle);
        destination.KnowledgeText = NonEmpty(entry?.Content, fallbackText);
        destination.Keywords = entry?.Keywords is { Count: > 0 }
            ? entry.Keywords.Select(keyword => (keyword ?? "").Trim())
                .Where(keyword => keyword.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
            : new List<string> { (fallbackKeyword ?? "").Trim() }
                .Where(keyword => keyword.Length > 0)
                .ToList();
        destination.UpdatedUtc = DateTime.UtcNow;
    }

    private static string NonEmpty(string? value, string fallback)
    {
        string trimmed = (value ?? "").Trim();
        return trimmed.Length > 0 ? trimmed : (fallback ?? "").Trim();
    }
}