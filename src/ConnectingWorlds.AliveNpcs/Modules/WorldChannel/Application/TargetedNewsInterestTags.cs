using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class TargetedNewsInterestTags
{
    public static List<string> Build(
        IReadOnlyList<string>? angleTags,
        IReadOnlyList<string>? groupInterests,
        IReadOnlyList<string>? effectTags)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string tag in (angleTags ?? Array.Empty<string>())
            .Concat(groupInterests ?? Array.Empty<string>())
            .Concat(effectTags ?? Array.Empty<string>()))
        {
            string normalized = (tag ?? "").Trim();
            if (normalized.Length > 0 && seen.Add(normalized))
                result.Add(normalized);
        }

        return result;
    }
}