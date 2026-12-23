namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Narrow persistence boundary so recovery behavior can be tested without SMAPI.</summary>
internal interface IWorldKnowledgePersistence
{
    WorldKnowledgeSaveData? ReadSaveData(string key);
    void WriteSaveData(string key, WorldKnowledgeSaveData data);
    WorldKnowledgeUnsavedCacheData? ReadUnsavedCache(string key);
    void WriteUnsavedCache(string key, WorldKnowledgeUnsavedCacheData data);
    void LogError(string message);
}