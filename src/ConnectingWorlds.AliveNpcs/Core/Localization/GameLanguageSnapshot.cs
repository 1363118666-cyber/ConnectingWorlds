namespace ConnectingWorlds.AliveNpcs.Core.Localization;

/// <summary>Immutable description of the game language at one point in time.</summary>
internal sealed record GameLanguageSnapshot(
    string GameLocale,
    string PromptLocale,
    string PromptLanguage,
    bool IsFallback);