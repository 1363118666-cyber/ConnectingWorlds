using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class NpcSpotlightSelector
{
    public static string? SelectName(
        IReadOnlyList<NpcInterestProfile> profiles,
        IReadOnlyList<string> effectInterestTags,
        IReadOnlyList<string> availableNpcNames,
        Func<string, bool> isDisabled,
        IReadOnlyList<string> recentNpcNames,
        string seed)
    {
        HashSet<string> effectTags = new(effectInterestTags ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        if (effectTags.Count == 0)
            return null;

        HashSet<string> available = new(availableNpcNames ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        HashSet<string> recent = new(recentNpcNames ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        List<(string Name, int Score)> candidates = new();
        foreach (NpcInterestProfile profile in profiles)
        {
            profile.Normalize();
            if (string.IsNullOrWhiteSpace(profile.NpcName)
                || !available.Contains(profile.NpcName)
                || isDisabled(profile.NpcName)
                || recent.Contains(profile.NpcName))
            {
                continue;
            }

            int score = profile.InterestTags.Count(tag => effectTags.Contains(tag));
            if (score > 0)
                candidates.Add((profile.NpcName, score));
        }

        if (candidates.Count == 0)
            return null;

        candidates = candidates
            .OrderBy(candidate => candidate.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        int total = candidates.Sum(candidate => candidate.Score);
        int roll = (int)(StableHash(seed ?? "") % (ulong)Math.Max(1, total));
        foreach ((string name, int score) in candidates)
        {
            if (roll < score)
                return name;
            roll -= score;
        }

        return candidates[^1].Name;
    }

    private static ulong StableHash(string text)
    {
        ulong hash = 14695981039346656037UL;
        foreach (byte value in Encoding.UTF8.GetBytes(text))
        {
            hash ^= value;
            hash *= 1099511628211UL;
        }

        return hash;
    }
}
