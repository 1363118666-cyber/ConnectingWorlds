using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>The narrow host operation needed to attach one conditional reply provider.</summary>
internal interface IDialogueContextRegistrar
{
    bool IsAvailable { get; }

    IDisposable? Register(
        string providerId,
        Func<WorldKnowledgeDialogueContext, string?> provider);
}