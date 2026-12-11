using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>Immutable active-trip facts safe to read from the host's off-thread dialogue callback.</summary>
public sealed class TravelDialogueStateSnapshot
{
    public static TravelDialogueStateSnapshot Empty { get; } =
        new(Array.Empty<TravelDialogueOrderSnapshot>());

    public TravelDialogueStateSnapshot(IReadOnlyList<TravelDialogueOrderSnapshot> orders)
    {
        this.Orders = orders ?? Array.Empty<TravelDialogueOrderSnapshot>();
    }

    public IReadOnlyList<TravelDialogueOrderSnapshot> Orders { get; }
}

public sealed class TravelDialogueOrderSnapshot
{
    public string OrderId { get; init; } = "";
    public TravelOrderStatus Status { get; init; }
    public string ActivePromptBlock { get; init; } = "";
    public List<string> CompanionNpcNames { get; init; } = new();
}

public static class TravelDialogueSnapshotBuilder
{
    public static TravelDialogueStateSnapshot Build(
        WorldTravelSaveData? state,
        Func<string, string>? translate)
    {
        if (state?.Orders is not { Count: > 0 })
            return TravelDialogueStateSnapshot.Empty;

        var orders = new List<TravelDialogueOrderSnapshot>();
        foreach (TravelOrder order in state.Orders)
        {
            if (order is null
                || string.IsNullOrWhiteSpace(order.OrderId)
                || order.Status != TravelOrderStatus.Active)
            {
                continue;
            }

            string destination = (order.DestinationNameSnapshot ?? "").Trim();
            string knowledgeTitle = (order.KnowledgeTitleSnapshot ?? "").Trim();
            string knowledgeText = (order.KnowledgeTextSnapshot ?? "").Trim();
            string knowledge = knowledgeTitle.Length == 0
                ? knowledgeText
                : knowledgeText.Length == 0
                    ? knowledgeTitle
                    : knowledgeTitle + ": " + knowledgeText;
            List<string> companionNames = (order.Companions ?? new List<TravelCompanionState>())
                .Where(companion => companion is not null && !string.IsNullOrWhiteSpace(companion.NpcName))
                .Select(companion => companion.NpcName.Trim())
                .Concat((order.CompanionNpcNames ?? new List<string>())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Select(name => name.Trim()))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            orders.Add(new TravelDialogueOrderSnapshot
            {
                OrderId = order.OrderId.Trim(),
                Status = order.Status,
                ActivePromptBlock = FormatPrompt(
                    translate,
                    "world-travel.prompt.active",
                    destination,
                    knowledge),
                CompanionNpcNames = companionNames
            });
        }

        return new TravelDialogueStateSnapshot(orders);
    }

    private static string FormatPrompt(
        Func<string, string>? translate,
        string key,
        string destination,
        string knowledge)
    {
        string template = (translate?.Invoke(key) ?? "").Trim();
        if (template.Length == 0)
            return "";
        return template
            .Replace("{destination}", destination, StringComparison.Ordinal)
            .Replace("{knowledge}", knowledge, StringComparison.Ordinal)
            .Trim();
    }
}