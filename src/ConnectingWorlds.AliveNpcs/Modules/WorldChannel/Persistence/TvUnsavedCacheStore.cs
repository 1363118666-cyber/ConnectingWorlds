using System;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Owns the global cache used to recover an episode that was not saved overnight.</summary>
internal sealed class TvUnsavedCacheStore
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;

    public TvUnsavedCacheStore(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;
    }

    public TvUnsavedCacheData Data { get; private set; } = new();

    public void Load()
    {
        try
        {
            this.Data = this.helper.Data.ReadGlobalData<TvUnsavedCacheData>(WorldChannelSaveKeys.PendingEpisode)
                ?? new TvUnsavedCacheData();
            this.Data.Normalize();
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not read the unsaved World TV cache: {ex.Message}", LogLevel.Warn);
            this.Data = new TvUnsavedCacheData();
        }
    }

    public void Save()
    {
        try
        {
            this.Data.Normalize();
            this.helper.Data.WriteGlobalData(WorldChannelSaveKeys.PendingEpisode, this.Data);
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not save the unsaved World TV cache: {ex.Message}", LogLevel.Warn);
        }
    }

    public void Reset()
    {
        this.Data = new TvUnsavedCacheData();
    }
}