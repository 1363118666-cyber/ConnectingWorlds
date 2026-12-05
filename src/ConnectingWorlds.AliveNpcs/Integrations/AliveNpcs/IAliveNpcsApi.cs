using System.Collections.Generic;
using System.Threading.Tasks;

namespace ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

/// <summary>
/// The copyable subset of AliveNpcs' core API (verified against AliveNpcs 1.8.4).
/// </summary>
public interface IAliveNpcsApi
{
    Task<string?> GenerateOutputAsync(
        string? templateName,
        string? systemPrompt,
        string? userPrompt,
        string? npcName = null,
        string? customContext = null);

    IEnumerable<string> GetAvailableNpcNames();

    bool IsNpcDisabled(string npcName);

    string GetDefaultPersonality(string npcName);
}
