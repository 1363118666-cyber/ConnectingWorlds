using System;
using AliveNpcs.Api;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using StardewModdingAPI;
using HostApi = global::AliveNpcs.Api.IAliveNpcsDialogueContextApi;

namespace ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

/// <summary>Adapts AliveNpcs' agreed conditional-dialogue context API.</summary>
internal sealed class AliveNpcsDialogueContextHost :
    IDialogueContextRegistrar,
    ITravelDialogueContextRegistrar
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
            object? rawApi = helper.ModRegistry.GetApi(aliveNpcsId);
            HostApi? api = rawApi as HostApi;
            monitor.Log(
                api != null
                    ? "AliveNpcs dialogue-context provider API detected."
                    : "AliveNpcs dialogue-context provider API is unavailable; conditional dialogue context will not be injected.",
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
        return this.RegisterCore(
            providerId,
            context => provider(new WorldKnowledgeDialogueContext
            {
                NpcName = context.NpcName,
                NpcLine = context.NpcLine,
                PlayerMessage = context.PlayerMessage,
                ContextType = context.ContextType
            }));
    }

    IDisposable? ITravelDialogueContextRegistrar.Register(
        string providerId,
        Func<TravelDialogueContext, string?> provider)
    {
        return this.RegisterCore(
            providerId,
            context => provider(new TravelDialogueContext
            {
                NpcName = context.NpcName,
                NpcLine = context.NpcLine,
                PlayerMessage = context.PlayerMessage,
                ContextType = context.ContextType
            }));
    }

    private IDisposable? RegisterCore(
        string providerId,
        Func<DialoguePromptContext, string?> provider)
    {
        if (this.api == null)
            return null;

        try
        {
            return this.api.RegisterDialogueContextProvider(
                this.ownerModId,
                providerId,
                provider);
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not register conditional dialogue context: {ex.Message}", LogLevel.Warn);
            return null;
        }
    }
}