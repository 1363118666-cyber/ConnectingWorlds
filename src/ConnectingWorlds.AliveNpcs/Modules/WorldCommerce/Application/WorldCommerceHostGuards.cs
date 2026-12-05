using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Fail-safe checks around optional host APIs.</summary>
public static class WorldCommerceHostGuards
{
    public static bool IsNpcAvailable(
        string? npcName,
        Func<string, bool>? isDisabled,
        Func<IEnumerable<string>>? getAvailableNames)
    {
        string name = (npcName ?? "").Trim();
        if (name.Length == 0 || isDisabled is null || getAvailableNames is null)
            return false;

        try
        {
            if (isDisabled(name))
                return false;

            return getAvailableNames()
                .Any(candidate => string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return false;
        }
    }
}