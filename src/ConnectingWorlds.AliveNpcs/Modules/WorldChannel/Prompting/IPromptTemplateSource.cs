using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Loads and renders one named prompt template.</summary>
internal interface IPromptTemplateSource
{
    string? Render(string templateName, IReadOnlyDictionary<string, string> replacements);
}