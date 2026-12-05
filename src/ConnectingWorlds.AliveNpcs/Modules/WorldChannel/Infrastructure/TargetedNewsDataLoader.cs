using System;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class TargetedNewsDataLoader
{
    public static TargetedNewsProfileCatalog LoadProfiles(IModHelper helper, IMonitor monitor)
    {
        try
        {
            TargetedNewsProfileFile? file = helper.Data.ReadJsonFile<TargetedNewsProfileFile>(WorldChannelAssetPaths.TargetedNewsProfiles);
            TargetedNewsProfileCatalog catalog = TargetedNewsProfileCatalog.FromProfiles(file?.Profiles);
            monitor.Log($"Targeted news profiles loaded: {catalog.Profiles.Count}.", LogLevel.Trace);
            return catalog;
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not read targeted news profiles: {ex.Message}", LogLevel.Warn);
            return TargetedNewsProfileCatalog.FromProfiles(null);
        }
    }

    public static TargetedNewsAudienceCircleCatalog LoadCircles(IModHelper helper, IMonitor monitor)
    {
        try
        {
            TargetedNewsAudienceCircleFile? file = helper.Data.ReadJsonFile<TargetedNewsAudienceCircleFile>(WorldChannelAssetPaths.TargetedNewsAudienceCircles);
            TargetedNewsAudienceCircleCatalog catalog = TargetedNewsAudienceCircleCatalog.FromCircles(file?.Circles);
            monitor.Log($"Targeted news audience circles loaded: {catalog.Circles.Count}.", LogLevel.Trace);
            return catalog;
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not read targeted news audience circles: {ex.Message}", LogLevel.Warn);
            return TargetedNewsAudienceCircleCatalog.FromCircles(null);
        }
    }

    public static TargetedNewsAngleInterestCatalog LoadAngleInterests(IModHelper helper, IMonitor monitor)
    {
        try
        {
            TargetedNewsAngleInterestFile? file = helper.Data.ReadJsonFile<TargetedNewsAngleInterestFile>(
                WorldChannelAssetPaths.TargetedNewsAngleInterestMap);
            TargetedNewsAngleInterestCatalog catalog = TargetedNewsAngleInterestCatalog.FromMap(file?.Angles);
            monitor.Log($"Targeted news angle interest maps loaded: {catalog.Angles.Count}.", LogLevel.Trace);
            return catalog;
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not read targeted news angle interests: {ex.Message}", LogLevel.Warn);
            return TargetedNewsAngleInterestCatalog.FromMap(null);
        }
    }}