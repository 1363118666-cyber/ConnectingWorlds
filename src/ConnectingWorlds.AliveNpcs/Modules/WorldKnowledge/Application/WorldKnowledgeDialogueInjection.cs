using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>
/// Owns the World Knowledge registration for one loaded save and turns each host snapshot
/// into a bounded prompt block. The entry snapshot is read again on every reply.
/// </summary>
internal sealed class WorldKnowledgeDialogueInjection
{
    private readonly object gate = new();
    private readonly IDialogueContextRegistrar registrar;
    private readonly Func<IReadOnlyList<WorldKnowledgeEntry>> getEntries;
    private readonly string providerId;
    private readonly WorldKnowledgeConversationSession conversation = new();
    private IDisposable? registration;

    public WorldKnowledgeDialogueInjection(
        IDialogueContextRegistrar registrar,
        Func<IReadOnlyList<WorldKnowledgeEntry>> getEntries,
        string providerId)
    {
        this.registrar = registrar;
        this.getEntries = getEntries;
        this.providerId = providerId;
    }

    public bool IsAvailable => this.registrar.IsAvailable;

    public bool IsActive
    {
        get
        {
            lock (this.gate)
                return this.registration != null;
        }
    }

    public void Activate()
    {
        lock (this.gate)
        {
            if (this.registration != null || !this.registrar.IsAvailable)
                return;

            this.conversation.Reset();
            this.registration = this.registrar.Register(this.providerId, this.BuildPrompt);
        }
    }

    public void ResetConversation()
    {
        this.conversation.Reset();
    }

    public void Deactivate()
    {
        IDisposable? current;
        lock (this.gate)
        {
            current = this.registration;
            this.registration = null;
        }

        this.conversation.Reset();
        current?.Dispose();
    }

    private string BuildPrompt(WorldKnowledgeDialogueContext context)
    {
        WorldKnowledgeSelection selection = this.conversation.Select(this.getEntries(), context);
        return selection.PromptBlock;
    }
}