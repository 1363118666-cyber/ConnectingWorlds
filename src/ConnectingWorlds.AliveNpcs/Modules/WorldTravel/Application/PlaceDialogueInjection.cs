using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>Owns one save's place-context provider. Snapshots are plain immutable values safe for off-thread prompts.</summary>
internal sealed class PlaceDialogueInjection
{
    private readonly object gate = new();
    private readonly IPlaceDialogueContextRegistrar? registrar;
    private readonly Func<PlaceSnapshot> getSnapshot;
    private readonly string providerId;
    private readonly Action<PlaceDialogueDiagnostic>? onEvaluated;
    private IDisposable? registration;

    public PlaceDialogueInjection(
        IPlaceDialogueContextRegistrar? registrar,
        Func<PlaceSnapshot> getSnapshot,
        string providerId,
        Action<PlaceDialogueDiagnostic>? onEvaluated = null)
    {
        this.registrar = registrar;
        this.getSnapshot = getSnapshot;
        this.providerId = providerId;
        this.onEvaluated = onEvaluated;
    }

    public bool IsAvailable => this.registrar?.IsAvailable == true;
    public bool IsActive { get { lock (this.gate) return this.registration != null; } }

    public void Activate()
    {
        if (this.registrar is null || !this.registrar.IsAvailable)
            return;
        lock (this.gate)
        {
            if (this.registration != null)
                return;
            this.registration = this.registrar.Register(this.providerId, this.BuildPrompt);
        }
    }

    public void Deactivate()
    {
        IDisposable? current;
        lock (this.gate)
        {
            current = this.registration;
            this.registration = null;
        }
        current?.Dispose();
    }

    private string? BuildPrompt(PlaceDialogueContext context)
    {
        PlaceSnapshot snapshot = this.getSnapshot();
        PlaceDialogueDiagnostic diagnostic = PlaceKnowledgePromptSelector.Evaluate(
            snapshot.Places,
            snapshot.KnowledgeEntries,
            context);
        try
        {
            this.onEvaluated?.Invoke(diagnostic);
        }
        catch
        {
        }
        return string.IsNullOrWhiteSpace(diagnostic.Prompt) ? null : diagnostic.Prompt;
    }
}

/// <summary>Private copy of exactly what a dialogue provider is allowed to read off the game thread.</summary>
internal sealed class PlaceSnapshot
{
    public static PlaceSnapshot Empty { get; } = new(new WorldPlaceSaveData(), Array.Empty<WorldKnowledgeBridgeEntry>());
    internal WorldPlaceSaveData Places { get; }
    internal WorldKnowledgeBridgeEntry[] KnowledgeEntries { get; }

    public PlaceSnapshot(WorldPlaceSaveData places, IEnumerable<WorldKnowledgeBridgeEntry> knowledge)
    {
        this.Places = places?.Snapshot() ?? new WorldPlaceSaveData();
        this.KnowledgeEntries = (knowledge ?? Array.Empty<WorldKnowledgeBridgeEntry>())
            .Where(entry => entry is not null)
            .Select(entry => entry.Clone())
            .ToArray();
    }
}