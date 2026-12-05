using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class EconomicCategories
{
    private static readonly IReadOnlyDictionary<string, string[]> Tags =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["crops"] = new[] { "category_vegetable", "category_fruits", "category_greens", "category_flowers" },
            ["artisan"] = new[] { "category_artisan_goods", "category_syrup" },
            ["fish"] = new[] { "category_fish" },
            ["minerals"] = new[] { "category_minerals", "category_gem", "category_metal_resources" },
            ["animal"] = new[] { "category_egg", "category_milk", "category_meat" },
            ["cooking"] = new[] { "category_cooking" }
        };

    public static bool Matches(string categoryGroupId, Item item)
    {
        return Tags.TryGetValue(categoryGroupId, out string[]? tags)
            && tags.Any(item.HasContextTag);
    }
}