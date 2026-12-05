using System;
using System.Collections.Generic;
using System.Linq;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class LotteryNpcNames
{
    private static readonly HashSet<string> VanillaVillagers = new(StringComparer.OrdinalIgnoreCase)
    {
        "Abigail", "Alex", "Caroline", "Clint", "Demetrius", "Dwarf", "Elliott",
        "Emily", "Evelyn", "George", "Gus", "Haley", "Harvey", "Jas", "Jodi",
        "Kent", "Krobus", "Leah", "Leo", "Lewis", "Linus", "Marnie", "Maru",
        "Pam", "Penny", "Pierre", "Robin", "Sam", "Sandy", "Sebastian", "Shane",
        "Vincent", "Willy", "Wizard"
    };

    public static bool IsVanillaVillager(string? internalName)
    {
        return !string.IsNullOrWhiteSpace(internalName)
            && VanillaVillagers.Contains(internalName.Trim());
    }

    public static IReadOnlyList<LotteryNpcCandidate> Filter(
        IEnumerable<string>? availableNames,
        Func<string, string?> resolveDisplayName)
    {
        return (availableNames ?? Array.Empty<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Where(IsVanillaVillager)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Select(name =>
            {
                string displayName = (resolveDisplayName(name) ?? "").Trim();
                return new LotteryNpcCandidate(name, displayName.Length > 0 ? displayName : name);
            })
            .ToList();
    }
}