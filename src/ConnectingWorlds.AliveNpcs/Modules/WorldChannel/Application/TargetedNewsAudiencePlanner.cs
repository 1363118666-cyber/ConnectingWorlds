using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Selects a code-owned anchor and expands a fixed audience circle.</summary>
internal static class TargetedNewsAudiencePlanner
{
    public static TargetedNewsAudiencePlan? Plan(
        string episodeId,
        IReadOnlyList<string> effectInterestTags,
        IReadOnlyList<TargetedNewsNpcProfile> profiles,
        IReadOnlyList<TargetedNewsAudienceCircle> circles,
        IReadOnlyCollection<string> availableNpcNames,
        Func<string, bool> isNpcDisabled,
        string locationId,
        IReadOnlyList<string> recentAnchorNames,
        string stableSeed,
        IReadOnlyDictionary<string, int>? recentRecipientCounts = null)
    {
        if (string.IsNullOrWhiteSpace(episodeId) || effectInterestTags.Count == 0 || profiles.Count == 0 || circles.Count == 0)
            return null;

        HashSet<string> effectTags = effectInterestTags
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (effectTags.Count == 0)
            return null;

        HashSet<string> available = (availableNpcNames ?? Array.Empty<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> recentAnchors = (recentAnchorNames ?? Array.Empty<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, TargetedNewsNpcProfile> profilesByName = profiles
            .Where(profile => profile is not null)
            .GroupBy(profile => profile.NpcName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        List<Candidate> candidates = new();
        foreach (TargetedNewsNpcProfile profile in profilesByName.Values)
        {
            if (!profile.Enabled || !profile.CanReceivePrivateMemory || !profile.CanAnchor)
                continue;
            if (!available.Contains(profile.NpcName) || isNpcDisabled(profile.NpcName))
                continue;

            List<string> matched = effectInterestTags
                .Where(tag => profile.InterestTags.Contains(tag, StringComparer.OrdinalIgnoreCase))
                .Select(tag => tag.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (matched.Count == 0)
                continue;

            int score = matched.Count * 100;
            int recipientAppearances = recentRecipientCounts is not null
                && recentRecipientCounts.TryGetValue(profile.NpcName, out int recipientCount)
                    ? Math.Max(0, recipientCount)
                    : 0;
            if (recipientAppearances > 0)
                score -= recipientAppearances * 10;
            if (profile.AffinityLocationIds.Contains(locationId, StringComparer.OrdinalIgnoreCase))
                score += 20;
            if (recentAnchors.Contains(profile.NpcName))
                score -= 25;

            candidates.Add(new Candidate(profile, matched, score, StableOrder(stableSeed, profile.NpcName)));
        }

        foreach (Candidate candidate in candidates
            .OrderByDescending(candidate => candidate.Score)
            .ThenBy(candidate => candidate.StableOrder)
            .ThenBy(candidate => candidate.Profile.NpcName, StringComparer.OrdinalIgnoreCase))
        {
            TargetedNewsAudienceCircle? circle = SelectCircle(candidate.Profile, circles);
            if (circle is null)
                continue;

            List<TargetedNewsAudienceRecipient> recipients = BuildRecipients(
                candidate.Profile,
                circle,
                profilesByName,
                available,
                isNpcDisabled);
            if (recipients.Count == 0)
                continue;

            var plan = new TargetedNewsAudiencePlan
            {
                EpisodeId = episodeId.Trim(),
                AnchorNpcName = candidate.Profile.NpcName,
                CircleId = circle.Id,
                MatchedInterestTags = new List<string>(candidate.MatchedTags),
                Recipients = recipients
            };
            plan.Normalize();
            return plan;
        }

        return null;
    }

    private static TargetedNewsAudienceCircle? SelectCircle(
        TargetedNewsNpcProfile profile,
        IReadOnlyList<TargetedNewsAudienceCircle> circles)
    {
        TargetedNewsAudienceCircle? primary = circles.FirstOrDefault(circle =>
            circle.Enabled
            && string.Equals(circle.Id, profile.PrimaryCircleId, StringComparison.OrdinalIgnoreCase)
            && circle.NpcNames.Contains(profile.NpcName, StringComparer.OrdinalIgnoreCase));
        if (primary is not null)
            return primary;

        return circles
            .Where(circle => circle.Enabled && circle.NpcNames.Contains(profile.NpcName, StringComparer.OrdinalIgnoreCase))
            .OrderBy(circle => circle.Id, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }

    private static List<TargetedNewsAudienceRecipient> BuildRecipients(
        TargetedNewsNpcProfile anchor,
        TargetedNewsAudienceCircle circle,
        IReadOnlyDictionary<string, TargetedNewsNpcProfile> profilesByName,
        ISet<string> available,
        Func<string, bool> isNpcDisabled)
    {
        var recipients = new List<TargetedNewsAudienceRecipient>
        {
            new()
            {
                NpcName = anchor.NpcName,
                Role = circle.NpcNames.Count == 1
                    ? TargetedNewsAudienceRole.Solo
                    : TargetedNewsAudienceRole.Anchor
                ,
                DeliveryStatus = TargetedNewsDeliveryStatus.Pending
            }
        };

        foreach (string memberName in circle.NpcNames
            .Where(name => !string.Equals(name, anchor.NpcName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
        {
            if (!profilesByName.TryGetValue(memberName, out TargetedNewsNpcProfile? member))
                continue;
            if (!member.Enabled || !member.CanReceivePrivateMemory)
                continue;
            if (!available.Contains(memberName) || isNpcDisabled(memberName))
                continue;

            recipients.Add(new TargetedNewsAudienceRecipient
            {
                NpcName = member.NpcName,
                Role = TargetedNewsAudienceRole.CircleMember,
                DeliveryStatus = TargetedNewsDeliveryStatus.Pending
            });
        }

        return recipients;
    }

    private static long StableOrder(string seed, string npcName)
    {
        return TvScheduleMath.StableSeed($"{seed}|{npcName}");
    }

    private sealed record Candidate(
        TargetedNewsNpcProfile Profile,
        List<string> MatchedTags,
        int Score,
        long StableOrder);
}