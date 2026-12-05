using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class NewsDistributionLabelComposer
{
    public static string Build(
        TvEpisode episode,
        WorldChannelText text,
        Func<string, string> getDisplayName)
    {
        if (episode.Reach != NewsReach.Targeted)
        {
            return text.Get(episode.Layout == NewsLayout.Brief
                ? "world-tv.reach.public-brief"
                : "world-tv.reach.public");
        }

        List<string> names = GetDeliveredNames(episode, getDisplayName);
        return names.Count == 0
            ? text.Get("world-tv.reach.targeted")
            : text.Get(
                "world-tv.reach.targeted.named",
                new Dictionary<string, string> { ["names"] = string.Join(", ", names) });
    }

    public static string BuildAudienceNotice(
        TvEpisode episode,
        WorldChannelText text,
        Func<string, string> getDisplayName)
    {
        ArgumentNullException.ThrowIfNull(episode);
        ArgumentNullException.ThrowIfNull(text);

        if (episode.Reach != NewsReach.Targeted)
        {
            return text.Get(episode.Layout == NewsLayout.Brief
                ? "world-tv.audience.public-brief"
                : "world-tv.audience.public");
        }

        List<string> names = GetDeliveredNames(episode, getDisplayName);
        return names.Count == 0
            ? text.Get("world-tv.audience.targeted.unnamed")
            : text.Get(
                "world-tv.audience.targeted.named",
                new Dictionary<string, string> { ["names"] = string.Join(", ", names) });
    }

    public static string AppendAudienceNotice(string? body, string? audienceNotice)
    {
        string content = (body ?? "").TrimEnd();
        string notice = (audienceNotice ?? "").Trim();
        if (notice.Length == 0)
            return content;
        return content.Length == 0 ? notice : content + "\n\n" + notice;
    }

    private static List<string> GetDeliveredNames(
        TvEpisode episode,
        Func<string, string> getDisplayName)
    {
        ArgumentNullException.ThrowIfNull(getDisplayName);
        return (episode.TargetedAudience?.Recipients ?? new List<TargetedNewsAudienceRecipient>())
            .Where(recipient => recipient.DeliveryStatus == TargetedNewsDeliveryStatus.Delivered)
            .Select(recipient => (getDisplayName(recipient.NpcName) ?? "").Trim())
            .Where(name => name.Length > 0 && !name.Contains("[LocalizedText", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
