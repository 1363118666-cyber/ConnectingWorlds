using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Delivers each planned private memory once and records the result.</summary>
internal sealed class TargetedNewsDeliveryService
{
    public const string SourceType = "world_channel.news_audience";
    private readonly ITargetedMemorySink sink;
    private readonly WorldChannelContentCatalog content;

    public TargetedNewsDeliveryService(
        ITargetedMemorySink sink,
        WorldChannelContentCatalog content)
    {
        this.sink = sink ?? throw new ArgumentNullException(nameof(sink));
        this.content = content ?? throw new ArgumentNullException(nameof(content));
    }

    public bool Deliver(
        TvEpisode episode,
        Func<string, string>? getDisplayName,
        Action? save = null)
    {
        if (episode?.TargetedAudience is not { Recipients.Count: > 0 } plan || !this.sink.IsAvailable)
            return false;

        bool changed = false;
        foreach (TargetedNewsAudienceRecipient recipient in plan.Recipients)
        {
            if (recipient.DeliveryStatus != TargetedNewsDeliveryStatus.Pending)
                continue;

            string npcName = (recipient.NpcName ?? "").Trim();
            if (npcName.Length == 0)
            {
                recipient.DeliveryStatus = TargetedNewsDeliveryStatus.Skipped;
                changed = true;
                continue;
            }

            string anchorDisplayName = SafeDisplayName(getDisplayName, plan.AnchorNpcName);
            string text = TargetedNewsMemoryComposer.Build(
                plan,
                recipient,
                episode.LocationName,
                episode.EffectMemoryFact,
                anchorDisplayName,
                this.content,
                effectDisplayText: episode.Effect?.DisplayText,
                headline: episode.Headline);
            if (string.IsNullOrWhiteSpace(text))
            {
                recipient.DeliveryStatus = TargetedNewsDeliveryStatus.Skipped;
                changed = true;
                continue;
            }

            string memoryId = BuildMemoryId(episode.Id, npcName);
            bool accepted = false;
            try
            {
                accepted = this.sink.TryInjectTargetedMemory(
                    npcName,
                    memoryId,
                    text,
                    SourceType,
                    RetentionDays(episode.Importance),
                    PriorityForImportance(episode.Importance));
            }
            catch
            {
                accepted = false;
            }

            recipient.DeliveryStatus = accepted
                ? TargetedNewsDeliveryStatus.Delivered
                : TargetedNewsDeliveryStatus.Failed;
            changed = true;
        }

        if (changed)
            save?.Invoke();
        return changed;
    }

    /// <summary>Retry only recipients whose previous delivery was not confirmed.</summary>
    public int DeliverPending(
        IEnumerable<TvEpisode> episodes,
        Func<string, string>? getDisplayName,
        Action? save = null,
        int? currentTotalDay = null)
    {
        int recovered = 0;
        bool changed = false;
        foreach (TvEpisode episode in episodes ?? Enumerable.Empty<TvEpisode>())
        {
            if (episode?.TargetedAudience is not { Recipients.Count: > 0 } plan
                || !plan.Recipients.Any(recipient => recipient.DeliveryStatus == TargetedNewsDeliveryStatus.Pending))
            {
                continue;
            }

            if (currentTotalDay.HasValue && IsExpired(episode, currentTotalDay.Value))
            {
                if (SkipPendingRecipients(plan))
                    changed = true;
                continue;
            }

            if (this.Deliver(episode, getDisplayName, save: null))
            {
                recovered++;
                changed = true;
            }
        }

        if (changed)
            save?.Invoke();
        return recovered;
    }
    public static string BuildMemoryId(string episodeId, string npcName)
    {
        return $"world_news:{(episodeId ?? "").Trim()}:{(npcName ?? "").Trim()}";
    }

    private static bool IsExpired(TvEpisode episode, int currentTotalDay)
    {
        int episodeDay = ToTotalDay(episode.Year, episode.Season, episode.Day);
        int age = currentTotalDay - episodeDay;
        return age >= RetentionDays(episode.Importance);
    }

    private static bool SkipPendingRecipients(TargetedNewsAudiencePlan plan)
    {
        bool changed = false;
        foreach (TargetedNewsAudienceRecipient recipient in plan.Recipients)
        {
            if (recipient.DeliveryStatus != TargetedNewsDeliveryStatus.Pending)
                continue;

            recipient.DeliveryStatus = TargetedNewsDeliveryStatus.Skipped;
            changed = true;
        }

        return changed;
    }

    private static int ToTotalDay(int year, string season, int day)
    {
        int seasonIndex = (season ?? "").ToLowerInvariant() switch
        {
            "spring" => 0,
            "summer" => 1,
            "fall" => 2,
            "winter" => 3,
            _ => 0
        };

        return (year - 1) * 112 + seasonIndex * 28 + (day - 1);
    }
    public static int PriorityForImportance(int importance)
    {
        return 20 + Math.Clamp(importance, 1, 5) * 10;
    }

    public static int RetentionDays(int importance)
    {
        return Math.Clamp(importance, 1, 5) switch
        {
            1 => 1,
            2 => 3,
            3 => 7,
            4 => 14,
            _ => 30
        };
    }

    private static string SafeDisplayName(Func<string, string>? getDisplayName, string npcName)
    {
        string fallback = (npcName ?? "").Trim();
        try
        {
            string display = (getDisplayName?.Invoke(fallback) ?? "").Trim();
            if (display.Length == 0 || display.Contains("[LocalizedText", StringComparison.OrdinalIgnoreCase))
                return fallback;
            return display;
        }
        catch
        {
            return fallback;
        }
    }
}