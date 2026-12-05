using System;
using System.Collections.Generic;
using System.Linq;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class NpcInterestProfileFile
{
    public int SchemaVersion { get; set; } = 1;
    public List<NpcInterestProfile> Profiles { get; set; } = new();
}

internal sealed class NpcInterestProfileCatalog
{
    private const string AssetPath = WorldChannelAssetPaths.NpcInterestProfiles;

    private NpcInterestProfileCatalog(IReadOnlyList<NpcInterestProfile> profiles)
    {
        this.Profiles = profiles;
    }

    public IReadOnlyList<NpcInterestProfile> Profiles { get; }

    public static NpcInterestProfileCatalog Load(IModHelper helper, IMonitor monitor)
    {
        NpcInterestProfileFile? file = null;
        try
        {
            file = helper.Data.ReadJsonFile<NpcInterestProfileFile>(AssetPath);
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not read {AssetPath}: {ex.Message}", LogLevel.Warn);
        }

        List<NpcInterestProfile> profiles = Normalize(file?.Profiles);
        monitor.Log($"NPC spotlight profiles loaded: {profiles.Count}.", LogLevel.Trace);
        return new NpcInterestProfileCatalog(profiles);
    }

    public static NpcInterestProfileCatalog FromProfiles(IEnumerable<NpcInterestProfile>? profiles)
    {
        return new NpcInterestProfileCatalog(Normalize(profiles));
    }

    private static List<NpcInterestProfile> Normalize(IEnumerable<NpcInterestProfile>? profiles)
    {
        return (profiles ?? Enumerable.Empty<NpcInterestProfile>())
            .Where(profile => profile is not null)
            .Select(profile =>
            {
                profile.Normalize();
                return profile;
            })
            .Where(profile => !string.IsNullOrWhiteSpace(profile.NpcName) && profile.InterestTags.Count > 0)
            .GroupBy(profile => profile.NpcName, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(profile => profile.NpcName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
