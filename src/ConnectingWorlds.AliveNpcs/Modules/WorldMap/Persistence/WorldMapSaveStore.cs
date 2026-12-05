using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public enum WorldMapSaveStatus { NotLoaded = 0, Loaded = 1, LoadFailed = 2, Saved = 3, SaveFailed = 4 }

public enum WorldMapInitialSeedStatus
{
    Seeded = 0,
    AlreadyInitialized = 1,
    Unavailable = 2,
    InvalidPreset = 3,
    SaveFailed = 4
}

public sealed class WorldMapSaveStore
{
    private readonly Func<WorldMapSaveData?> read;
    private readonly Action<WorldMapSaveData> write;
    private WorldMapSaveData? lastSavedData;

    public WorldMapSaveStore(Func<WorldMapSaveData?> read, Action<WorldMapSaveData> write)
    {
        this.read = read ?? throw new ArgumentNullException(nameof(read));
        this.write = write ?? throw new ArgumentNullException(nameof(write));
    }

    public WorldMapDocument Document { get; private set; } = WorldMapDocument.CreateEmpty();
    public WorldMapSaveStatus Status { get; private set; } = WorldMapSaveStatus.NotLoaded;
    public bool CanPersist { get; private set; }
    public bool HasExistingSave { get; private set; }
    public IReadOnlyList<string> LoadErrors { get; private set; } = Array.Empty<string>();

    public bool Load()
    {
        try
        {
            WorldMapSaveData? data = this.read();
            this.HasExistingSave = data is not null;
            WorldMapSerializer.TryFromSaveData(data, out WorldMapDocument loaded, out var errors, out bool fatal);
            this.Document = loaded;
            this.LoadErrors = errors;
            this.CanPersist = !fatal;
            this.lastSavedData = WorldMapSerializer.ToSaveData(loaded);
            this.Status = fatal ? WorldMapSaveStatus.LoadFailed : WorldMapSaveStatus.Loaded;
            return true;
        }
        catch (Exception ex)
        {
            this.Document = WorldMapDocument.CreateEmpty();
            this.lastSavedData = WorldMapSerializer.ToSaveData(this.Document);
            this.LoadErrors = new[] { ex.Message };
            this.CanPersist = false;
            this.HasExistingSave = true;
            this.Status = WorldMapSaveStatus.LoadFailed;
            return false;
        }
    }

    public WorldMapInitialSeedStatus TrySeedInitial(WorldMapSaveData? preset)
    {
        if (this.HasExistingSave)
            return WorldMapInitialSeedStatus.AlreadyInitialized;
        if (this.Status == WorldMapSaveStatus.NotLoaded || !this.CanPersist)
            return WorldMapInitialSeedStatus.Unavailable;
        if (preset is null)
            return WorldMapInitialSeedStatus.InvalidPreset;

        if (!WorldMapSerializer.TryFromSaveData(
                preset,
                out WorldMapDocument seeded,
                out IReadOnlyList<string> errors,
                out bool fatal)
            || fatal
            || errors.Count > 0)
        {
            this.LoadErrors = errors;
            return WorldMapInitialSeedStatus.InvalidPreset;
        }

        this.Document = seeded;
        this.HasExistingSave = true;
        return this.Save()
            ? WorldMapInitialSeedStatus.Seeded
            : WorldMapInitialSeedStatus.SaveFailed;
    }

    public bool RestoreLastSaved()
    {
        if (this.lastSavedData is null)
            return false;
        if (!WorldMapSerializer.TryFromSaveData(this.lastSavedData, out WorldMapDocument restored, out _, out _))
            return false;
        this.Document = restored;
        this.Status = this.CanPersist ? WorldMapSaveStatus.Loaded : WorldMapSaveStatus.LoadFailed;
        return true;
    }

    public bool Save()
    {
        if (!this.CanPersist)
        {
            this.Status = WorldMapSaveStatus.SaveFailed;
            return false;
        }

        try
        {
            WorldMapSaveData data = WorldMapSerializer.ToSaveData(this.Document);
            this.write(data);
            this.lastSavedData = data;
            this.Status = WorldMapSaveStatus.Saved;
            return true;
        }
        catch
        {
            this.Status = WorldMapSaveStatus.SaveFailed;
            return false;
        }
    }
}