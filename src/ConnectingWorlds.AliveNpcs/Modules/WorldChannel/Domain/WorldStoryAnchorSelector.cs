using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed record WorldStoryAnchors(WorldLandmark? Landmark, WorldGroup? Group);

internal static class WorldStoryAnchorSelector
{
    public static WorldStoryAnchors Select(
        WorldLocation location,
        IReadOnlyList<string> angleTags,
        string seed)
    {
        HashSet<string> tags = new(angleTags ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        return new WorldStoryAnchors(
            Pick(location.Landmarks, landmark => landmark.Tags, tags, $"{seed}|landmark"),
            Pick(location.Groups, group => group.Tags, tags, $"{seed}|group"));
    }

    private static T? Pick<T>(
        IReadOnlyList<T> items,
        Func<T, IReadOnlyList<string>> getTags,
        ISet<string> tags,
        string seed)
        where T : class
    {
        if (items.Count == 0)
            return null;

        List<T> matching = items
            .Where(item => getTags(item).Any(tags.Contains))
            .ToList();
        IReadOnlyList<T> candidates = matching.Count > 0 ? matching : items;
        int index = (int)(StableHash(seed) % (ulong)candidates.Count);
        return candidates[index];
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
