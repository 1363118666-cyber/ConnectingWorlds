using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

internal static class TravelMemoryService
{
    public const string TripSourceType = "world_travel.trip";
    public const string NoShowSourceType = "world_travel.no_show";
    public const int TripRetentionDays = 2;
    public const int NoShowRetentionDays = 14;
    public const int TripMemoryPriority = 80;
    public const int NoShowMemoryPriority = 90;

    public static int InjectReturnedTripMemories(
        TravelOrder? order,
        ITargetedMemorySink? sink,
        Func<string, string>? translate,
        int currentDay)
    {
        if (order is null
            || order.Status != TravelOrderStatus.Completed
            || order.CompletedTotalDay <= 0
            || currentDay <= 0)
        {
            return 0;
        }

        int remainingDays = order.CompletedTotalDay + TripRetentionDays - currentDay;
        if (remainingDays <= 0)
            return 0;

        return InjectTripMemories(order, sink, translate, remainingDays);
    }

    public static int InjectTripMemories(
        TravelOrder? order,
        ITargetedMemorySink? sink,
        Func<string, string>? translate,
        int retentionDays = TripRetentionDays)
    {
        if (order is null || sink is null || !sink.IsAvailable)
            return 0;

        string text = BuildMemoryText(order, translate, "world-travel.memory.trip");
        if (text.Length == 0)
            return 0;

        int injected = 0;
        foreach (TravelCompanionState companion in order.Companions ?? new List<TravelCompanionState>())
        {
            if (companion is null
                || companion.ReturnedTripMemoryInjected
                || string.IsNullOrWhiteSpace(companion.NpcName)
                || string.IsNullOrWhiteSpace(companion.MemoryId))
            {
                continue;
            }

            if (sink.TryInjectTargetedMemory(
                companion.NpcName,
                companion.MemoryId,
                text,
                TripSourceType,
                Math.Max(1, retentionDays),
                TripMemoryPriority))
            {
                companion.ReturnedTripMemoryInjected = true;
                injected++;
            }
        }

        return injected;
    }

    public static int InjectNoShowMemories(
        TravelOrder? order,
        ITargetedMemorySink? sink,
        Func<string, string>? translate)
    {
        if (order is null || sink is null || !sink.IsAvailable)
            return 0;

        string text = BuildMemoryText(order, translate, "world-travel.memory.no-show");
        if (text.Length == 0)
            return 0;

        int injected = 0;
        foreach (TravelCompanionState companion in order.Companions ?? new List<TravelCompanionState>())
        {
            if (companion is null
                || companion.NoShowMemoryInjected
                || string.IsNullOrWhiteSpace(companion.NpcName)
                || string.IsNullOrWhiteSpace(companion.NoShowMemoryId))
            {
                continue;
            }

            if (sink.TryInjectTargetedMemory(
                companion.NpcName,
                companion.NoShowMemoryId,
                text,
                NoShowSourceType,
                NoShowRetentionDays,
                NoShowMemoryPriority))
            {
                companion.NoShowMemoryInjected = true;
                injected++;
            }
        }

        return injected;
    }

    private static string BuildMemoryText(
        TravelOrder order,
        Func<string, string>? translate,
        string key)
    {
        string template = (translate?.Invoke(key) ?? "").Trim();
        if (template.Length == 0)
            return "";

        string destination = (order.DestinationNameSnapshot ?? "").Trim();
        string knowledgeTitle = (order.KnowledgeTitleSnapshot ?? "").Trim();
        string knowledgeText = (order.KnowledgeTextSnapshot ?? "").Trim();
        string knowledge = knowledgeTitle.Length == 0
            ? knowledgeText
            : knowledgeText.Length == 0
                ? knowledgeTitle
                : knowledgeTitle + ": " + knowledgeText;
        return template
            .Replace("{destination}", destination, StringComparison.Ordinal)
            .Replace("{knowledge}", knowledge, StringComparison.Ordinal)
            .Trim();
    }
}