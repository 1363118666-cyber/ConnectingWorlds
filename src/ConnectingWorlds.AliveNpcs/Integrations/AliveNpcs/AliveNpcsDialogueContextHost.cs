using System;
using AliveNpcs.Api;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using StardewModdingAPI;
using HostApi = global::AliveNpcs.Api.IAliveNpcsDialogueContextApi;

namespace ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

/// <summary>Adapts AliveNpcs' optional conditional dialogue-context API to World Knowledge.</summary>
internal sealed class AliveNpcsDialogueContextHost : IDialogueContextRegistrar
{
    private readonly IMonitor monitor;
    private readonly string ownerModId;
    private readonly HostApi? api;

    private AliveNpcsDialogueContextHost(
        IMonitor monitor,
        string ownerModId,
        HostApi? api)
    {
        this.monitor = monitor;
        this.ownerModId = ownerModId;
        this.api = api;
    }

    public bool IsAvailable => this.api != null;

    public static AliveNpcsDialogueContextHost Create(
        IModHelper helper,
        IMonitor monitor,
        string aliveNpcsId,
        string ownerModId)
    {
        try
        {
            HostApi? api = helper.ModRegistry.GetApi<HostApi>(aliveNpcsId);
            monitor.Log(
                api != null
                    ? "AliveNpcs dialogue-context provider API detected."
                    : "AliveNpcs dialogue-context provider API is unavailable; World Knowledge will stay editable but will not inject.",
                api != null ? LogLevel.Info : LogLevel.Warn);
            return new AliveNpcsDialogueContextHost(monitor, ownerModId, api);
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not initialize the AliveNpcs dialogue-context provider API: {ex.Message}", LogLevel.Warn);
            return new AliveNpcsDialogueContextHost(monitor, ownerModId, null);
        }
    }

    public IDisposable? Register(
        string providerId,
        Func<WorldKnowledgeDialogueContext, string?> provider)
    {
        if (this.api == null)
            return null;

        try
        {
            return this.api.RegisterDialogueContextProvider(
                this.ownerModId,
                providerId,
                context => provider(new WorldKnowledgeDialogueContext
                {
                    NpcName = context.NpcName,
                    NpcLine = context.NpcLine,
                    PlayerMessage = context.PlayerMessage,
                    ContextType = context.ContextType
                }));
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not register World Knowledge dialogue context: {ex.Message}", LogLevel.Warn);
            return null;
        }
    }
}