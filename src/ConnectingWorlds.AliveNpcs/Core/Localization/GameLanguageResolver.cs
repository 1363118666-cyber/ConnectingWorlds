using System;

namespace ConnectingWorlds.AliveNpcs.Core.Localization;

/// <summary>Maps SMAPI game locales to the language used for generated text.</summary>
internal static class GameLanguageResolver
{
    public static GameLanguageSnapshot Resolve(string? gameLocale)
    {
        string normalized = Normalize(gameLocale);
        string primary = GetPrimaryLanguage(normalized);

        return primary switch
        {
            "en" => Known(normalized, "en", "English"),
            "de" => Known(normalized, "de", "German (Deutsch)"),
            "es" => Known(normalized, "es", "Spanish (Español)"),
            "fr" => Known(normalized, "fr", "French (Français)"),
            "it" => Known(normalized, "it", "Italian (Italiano)"),
            "pt" => Known(normalized, "pt", "Brazilian Portuguese (Português Brasileiro)"),
            "ja" => Known(normalized, "ja", "Japanese (日本語)"),
            "ko" => Known(normalized, "ko", "Korean (한국어)"),
            "zh" => Known(normalized, "zh", "Chinese (中文)"),
            "vi" => Known(normalized, "vi", "Vietnamese (Tiếng Việt)"),
            "ru" => Known(normalized, "ru", "Russian (Русский)"),
            "tr" => Known(normalized, "tr", "Turkish (Türkçe)"),
            "hu" => Known(normalized, "hu", "Hungarian (Magyar)"),
            _ => new GameLanguageSnapshot(normalized, "en", "English", IsFallback: true)
        };
    }

    private static GameLanguageSnapshot Known(string gameLocale, string promptLocale, string promptLanguage)
    {
        return new GameLanguageSnapshot(gameLocale, promptLocale, promptLanguage, IsFallback: false);
    }

    private static string Normalize(string? gameLocale)
    {
        return (gameLocale ?? string.Empty)
            .Trim()
            .Replace('_', '-')
            .ToLowerInvariant();
    }

    private static string GetPrimaryLanguage(string normalizedLocale)
    {
        int separator = normalizedLocale.IndexOf('-');
        return separator < 0
            ? normalizedLocale
            : normalizedLocale[..separator];
    }
}