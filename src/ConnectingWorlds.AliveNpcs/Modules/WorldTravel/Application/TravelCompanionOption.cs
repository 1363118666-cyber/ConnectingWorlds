using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed record TravelCompanionOption(string NpcName, string DisplayName)
{
    public bool Matches(string? query)
    {
        string value = (query ?? "").Trim();
        if (value.Length == 0)
            return true;

        return (NpcName ?? "").Contains(value, StringComparison.OrdinalIgnoreCase)
            || (DisplayName ?? "").Contains(value, StringComparison.OrdinalIgnoreCase);
    }
}

public static class TravelCompanionSearch
{
    public static IReadOnlyList<TravelCompanionOption> Filter(
        IEnumerable<TravelCompanionOption>? options,
        string? query)
    {
        return (options ?? Enumerable.Empty<TravelCompanionOption>())
            .Where(option => option is not null && option.Matches(query))
            .ToArray();
    }
}