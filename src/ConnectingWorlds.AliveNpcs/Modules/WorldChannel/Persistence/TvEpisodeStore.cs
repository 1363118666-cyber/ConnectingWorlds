using System;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Owns the per-save World TV save-data payload.</summary>
internal sealed class TvEpisodeStore
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;

    public TvEpisodeStore(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;
    }

    public TvSaveData State { get; private set; } = new();

    public void Load()
    {
        try
        {
            this.State = this.helper.Data.ReadSaveData<TvSaveData>(WorldChannelSaveKeys.Tv) ?? new TvSaveData();
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not read World TV save data: {ex.Message}", LogLevel.Error);
            this.State = new TvSaveData();
        }

        this.State.Normalize();
    }

    public void Save()
    {
        try
        {
            this.State.Normalize();
            this.helper.Data.WriteSaveData(WorldChannelSaveKeys.Tv, this.State);
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not save World TV settings: {ex.Message}", LogLevel.Error);
        }
    }

    public void Reset()
    {
        this.State = new TvSaveData();
    }
}