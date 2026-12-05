using System;
using AliveNpcs.Api;
using StardewModdingAPI;
using EcApi = global::AliveNpcs.Api.IAliveNpcsExperimentalContentApi;
using EcRegistration = global::AliveNpcs.Api.DynamicPromptBlockRegistration;

namespace ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

/// <summary>Registers the module's cached world-context provider with AliveNpcs.</summary>
internal static class WorldContextBridge
{
    public static IDisposable? Register(
        IModHelper helper,
        IMonitor monitor,
        string aliveNpcsId,
        string ownerModId,
        Func<ExperimentalRuntimeHookContext, string?> provider)
    {
        try
        {
            EcApi? ec = helper.ModRegistry.GetApi<EcApi>(aliveNpcsId);
            if (ec is null)
            {
                monitor.Log("AliveNpcs experimental content API is unavailable; world context will not reach dialogue.", LogLevel.Warn);
                return null;
            }

            if (!ec.GetCapabilities().DynamicPromptBlocks)
            {
                monitor.Log("This AliveNpcs build does not support dynamic prompt blocks.", LogLevel.Warn);
                return null;
            }

            IDisposable? registration = ec.RegisterDynamicPromptBlock(new EcRegistration
            {
                OwnerModId = ownerModId,
                BlockId = "connectingworlds-world-context",
                ModeId = "",
                Target = "dialogue",
                MaxChars = 1800,
                Provider = provider
            });

            monitor.Log("World context prompt block registered.", LogLevel.Info);
            return registration;
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not register the world context prompt block: {ex.Message}", LogLevel.Error);
            return null;
        }
    }
}