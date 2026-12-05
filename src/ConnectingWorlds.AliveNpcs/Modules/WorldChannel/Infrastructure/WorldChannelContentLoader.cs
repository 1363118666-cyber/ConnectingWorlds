using System;
using System.IO;
using StardewModdingAPI;
using ConnectingWorlds.AliveNpcs.Core.Localization;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Loads the default and current-language long-content layers.</summary>
internal static class WorldChannelContentLoader
{
    public static WorldChannelContentCatalog Load(
        IModHelper helper,
        IMonitor monitor,
        GameLanguageService languages)
    {
        WorldChannelContentFile fallback = Read(
            helper,
            monitor,
            "default",
            required: true)
            ?? new WorldChannelContentFile();

        string locale = languages.Current.PromptLocale;
        WorldChannelContentFile? localized = string.Equals(locale, "en", StringComparison.OrdinalIgnoreCase)
            ? null
            : Read(helper, monitor, locale, required: false);

        monitor.Log(
            localized is null
                ? $"World content language '{locale}' is unavailable; using default English content."
                : $"World content language '{locale}' loaded.",
            localized is null ? LogLevel.Trace : LogLevel.Debug);

        return WorldChannelContentCatalog.Create(fallback, localized);
    }

    private static WorldChannelContentFile? Read(
        IModHelper helper,
        IMonitor monitor,
        string locale,
        bool required)
    {
        string relativePath = WorldChannelAssetPaths.ContentFile(locale);
        string absolutePath = Path.Combine(
            helper.DirectoryPath,
            relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(absolutePath))
        {
            if (required)
                monitor.Log($"World content file not found: {relativePath}.", LogLevel.Error);
            return null;
        }

        try
        {
            return helper.Data.ReadJsonFile<WorldChannelContentFile>(relativePath);
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not read {relativePath}: {ex.Message}", LogLevel.Warn);
            return null;
        }
    }
}
