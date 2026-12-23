using System;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>SMAPI implementation of the World Knowledge persistence boundary.</summary>
internal sealed class SmapiWorldKnowledgePersistence : IWorldKnowledgePersistence
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;

    public SmapiWorldKnowledgePersistence(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;
    }

    public WorldKnowledgeSaveData? ReadSaveData(string key)
    {
        return this.helper.Data.ReadSaveData<WorldKnowledgeSaveData>(key);
    }

    public void WriteSaveData(string key, WorldKnowledgeSaveData data)
    {
        this.helper.Data.WriteSaveData(key, data);
    }

    public WorldKnowledgeUnsavedCacheData? ReadUnsavedCache(string key)
    {
        return this.helper.Data.ReadGlobalData<WorldKnowledgeUnsavedCacheData>(key);
    }

    public void WriteUnsavedCache(string key, WorldKnowledgeUnsavedCacheData data)
    {
        this.helper.Data.WriteGlobalData(key, data);
    }

    public void LogError(string message)
    {
        this.monitor.Log(message, LogLevel.Error);
    }
}