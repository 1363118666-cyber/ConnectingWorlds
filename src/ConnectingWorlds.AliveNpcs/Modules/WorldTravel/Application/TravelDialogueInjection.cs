using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>Owns one save's conditional travel-dialogue provider registration.</summary>
internal sealed class TravelDialogueInjection
{
    private readonly object gate = new();
    private readonly ITravelDialogueContextRegistrar providerRegistrar;
    private readonly Func<TravelDialogueStateSnapshot> getSnapshot;
    private readonly string providerId;
    private IDisposable? providerRegistration;

    public TravelDialogueInjection(
        ITravelDialogueContextRegistrar providerRegistrar,
        Func<TravelDialogueStateSnapshot> getSnapshot,
        string providerId)
    {
        this.providerRegistrar = providerRegistrar;
        this.getSnapshot = getSnapshot;
        this.providerId = providerId;
    }

    public bool IsActive
    {
        get
        {
            lock (this.gate)
                return this.providerRegistration != null;
        }
    }

    public void Activate()
    {
        lock (this.gate)
        {
            if (this.providerRegistration != null || !this.providerRegistrar.IsAvailable)
                return;

            this.providerRegistration = this.providerRegistrar.Register(
                this.providerId,
                this.BuildPrompt);
        }
    }

    public void Deactivate()
    {
        IDisposable? provider;
        lock (this.gate)
        {
            provider = this.providerRegistration;
            this.providerRegistration = null;
        }

        provider?.Dispose();
    }

    private string? BuildPrompt(TravelDialogueContext context)
    {
        string prompt = TravelDialogueSelector.Select(this.getSnapshot(), context);
        return string.IsNullOrWhiteSpace(prompt) ? null : prompt;
    }
}