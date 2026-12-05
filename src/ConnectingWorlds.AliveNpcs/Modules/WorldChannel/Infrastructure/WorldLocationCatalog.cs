using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Loads the outside-world location catalog and picks one location per episode.</summary>
internal sealed class WorldLocationCatalog
{
    private const string AssetPath = WorldChannelAssetPaths.WorldLocations;

    private readonly IReadOnlyList<WorldLocation> Locations;
    private readonly WorldChannelContentCatalog Content;

    private WorldLocationCatalog(
        IReadOnlyList<WorldLocation> locations,
        WorldChannelContentCatalog content)
    {
        this.Locations = locations;
        this.Content = content;
    }

    public IReadOnlyList<WorldLocation> All => this.Locations;

    public static WorldLocationCatalog Load(
        IModHelper helper,
        IMonitor monitor,
        WorldChannelContentCatalog content)
    {
        List<WorldLocation>? loaded = null;

        try
        {
            loaded = helper.Data.ReadJsonFile<List<WorldLocation>>(AssetPath);
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not read {AssetPath}: {ex.Message}", LogLevel.Warn);
        }

        loaded ??= new List<WorldLocation>();
        foreach (WorldLocation location in loaded)
        {
            content.Apply(location);
            location.Normalize();
        }

        List<WorldLocation> valid = loaded
            .Where(location => !string.IsNullOrWhiteSpace(location.Id) && !string.IsNullOrWhiteSpace(location.Name) && location.NewsAngles.Count > 0)
            .GroupBy(location => location.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        if (valid.Count == 0)
        {
            monitor.Log($"{AssetPath} had no usable locations; using the built-in fallback.", LogLevel.Warn);
            valid = BuildFallback(content);
        }

        monitor.Log($"World locations loaded: {valid.Count}.", LogLevel.Trace);
        return new WorldLocationCatalog(valid, content);
    }

    public WorldLocation Pick(ulong saveId, int totalDays, string programId)
    {
        if (this.Locations.Count == 0)
            return BuildFallback(this.Content)[0];

        int index = (int)(StableHash($"{saveId}|{totalDays}|{programId}") % (ulong)this.Locations.Count);
        return this.Locations[index];
    }

    private static List<WorldLocation> BuildFallback(WorldChannelContentCatalog content)
    {
        var locations = new List<WorldLocation>
        {
            new()
            {
                Id = "zuzu_city",
                Name = "Zuzu City",
                Summary = "The largest city beyond the valley, and its center of commerce, finance, media, and transport.",
                Background = "Zuzu City has high-rises, trams, department stores, theaters, newspapers, and radio stations.",
                NewsAngles = new List<WorldNewsAngle>
                {
                    new() { Id = "zuzu_retail_trend", ImportanceMin = 1, ImportanceMax = 3, Tags = new List<string> { "daily", "trade" } },
                    new() { Id = "zuzu_rail", ImportanceMin = 2, ImportanceMax = 5, Tags = new List<string> { "transport", "trade" } }
                }
            },
            new()
            {
                Id = "calico_desert",
                Name = "Calico Desert",
                Summary = "The desert east of the valley, with an oasis, mines, caravans, and a casino.",
                Background = "Calico Desert is hot by day and cold at night. The Oasis shop supplies travelers, and caravans cross the dunes.",
                NewsAngles = new List<WorldNewsAngle>
                {
                    new() { Id = "desert_oasis_supply", ImportanceMin = 1, ImportanceMax = 3, Tags = new List<string> { "daily", "trade" } },
                    new() { Id = "desert_adventurer_find", ImportanceMin = 2, ImportanceMax = 5, Tags = new List<string> { "adventure", "mining" } }
                }
            }
        };

        foreach (WorldLocation location in locations)
        {
            content.Apply(location);
            location.Normalize();
        }

        return locations;
    }

    private static ulong StableHash(string text)
    {
        ulong hash = 14695981039346656037UL;
        foreach (byte b in Encoding.UTF8.GetBytes(text))
        {
            hash ^= b;
            hash *= 1099511628211UL;
        }

        return hash;
    }
}