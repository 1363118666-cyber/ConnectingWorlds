using System;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

/// <summary>Feature-detects the optional AliveNpcs targeted-memory API.</summary>
internal static class AliveNpcsTargetedMemoryBridge
{
    public static ITargetedMemorySink Create(
        IModHelper helper,
        IMonitor monitor,
        string aliveNpcsId,
        string ownerModId)
    {
        try
        {
            object? api = helper.ModRegistry.GetApi(aliveNpcsId);
            var sink = new AliveNpcsTargetedMemorySink(api, ownerModId);
            monitor.Log(
                sink.IsAvailable
                    ? "AliveNpcs targeted-memory API detected."
                    : "AliveNpcs targeted-memory API is unavailable; targeted news is disabled.",
                LogLevel.Info);
            return sink;
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not initialize targeted-memory API: {ex.Message}", LogLevel.Warn);
            return new AliveNpcsTargetedMemorySink(null, ownerModId);
        }
    }
}