using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

internal sealed class WorldKnowledgePresetLoadResult
{
    public string Locale { get; init; } = "default";
    public IReadOnlyList<WorldKnowledgePresetChoice> Choices { get; init; } = Array.Empty<WorldKnowledgePresetChoice>();
}

/// <summary>Loads built-in language presets plus shared import/export files.</summary>
internal static class WorldKnowledgePresetLoader
{
    private const int SupportedSchemaVersion = 1;
    private const string SharedRoot = "world-knowledge";

    public static WorldKnowledgePresetLoadResult Load(
        IModHelper helper,
        IMonitor monitor,
        string? requestedLocale)
    {
        string root = Path.Combine(
            helper.DirectoryPath,
            WorldKnowledgeAssetPaths.PresetsRoot.Replace('/', Path.DirectorySeparatorChar));
        string[] available = GetAvailableLocales(root);
        string locale = WorldKnowledgePresetLocale.Resolve(requestedLocale, available);

        var choices = new List<WorldKnowledgePresetChoice>();
        MergeBuiltIn(choices, ReadBuiltIn(helper, monitor, "default"));
        if (!string.Equals(locale, "default", StringComparison.OrdinalIgnoreCase))
            MergeBuiltIn(choices, ReadBuiltIn(helper, monitor, locale));

        choices.AddRange(ReadShared(helper, monitor, SharedRoot + "/imports"));
        choices.AddRange(ReadShared(helper, monitor, SharedRoot + "/exports"));

        if (choices.Count == 0)
            monitor.Log("No World Knowledge preset packs are available.", LogLevel.Warn);
        else
            monitor.Log($"World Knowledge presets loaded for locale '{locale}'.", LogLevel.Trace);

        return new WorldKnowledgePresetLoadResult
        {
            Locale = locale,
            Choices = choices
        };
    }

    private static string[] GetAvailableLocales(string root)
    {
        try
        {
            if (!Directory.Exists(root))
                return Array.Empty<string>();

            return Directory.GetDirectories(root)
                .Where(directory => Directory.EnumerateFiles(directory, "*.json").Any())
                .Select(directory => Path.GetFileName(directory))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToArray();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    private static void MergeBuiltIn(
        List<WorldKnowledgePresetChoice> target,
        IEnumerable<WorldKnowledgePresetChoice> source)
    {
        foreach (WorldKnowledgePresetChoice choice in source)
        {
            int existing = target.FindIndex(
                item => string.Equals(item.Pack.Id, choice.Pack.Id, StringComparison.OrdinalIgnoreCase));
            if (existing >= 0)
                target[existing] = choice;
            else
                target.Add(choice);
        }
    }

    private static IReadOnlyList<WorldKnowledgePresetChoice> ReadBuiltIn(
        IModHelper helper,
        IMonitor monitor,
        string locale)
    {
        string relativeDirectory = WorldKnowledgeAssetPaths.PresetsRoot + "/" + locale;
        return ReadDirectory(helper, monitor, relativeDirectory, isBuiltIn: true);
    }

    private static IReadOnlyList<WorldKnowledgePresetChoice> ReadShared(
        IModHelper helper,
        IMonitor monitor,
        string relativeDirectory)
    {
        return ReadDirectory(helper, monitor, relativeDirectory, isBuiltIn: false);
    }

    private static IReadOnlyList<WorldKnowledgePresetChoice> ReadDirectory(
        IModHelper helper,
        IMonitor monitor,
        string relativeDirectory,
        bool isBuiltIn)
    {
        string absoluteDirectory = Path.Combine(
            helper.DirectoryPath,
            relativeDirectory.Replace('/', Path.DirectorySeparatorChar));
        if (!Directory.Exists(absoluteDirectory))
            return Array.Empty<WorldKnowledgePresetChoice>();

        string[] files;
        try
        {
            files = Directory.GetFiles(absoluteDirectory, "*.json").OrderBy(path => path).ToArray();
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not list World Knowledge presets in {relativeDirectory}: {ex.Message}", LogLevel.Warn);
            return Array.Empty<WorldKnowledgePresetChoice>();
        }

        var choices = new List<WorldKnowledgePresetChoice>();
        foreach (string path in files)
        {
            string fileName = Path.GetFileName(path);
            string relativePath = relativeDirectory + "/" + fileName;
            try
            {
                WorldKnowledgePresetPack? pack = helper.Data.ReadJsonFile<WorldKnowledgePresetPack>(relativePath);
                if (pack == null)
                {
                    monitor.Log($"World Knowledge preset was empty: {relativePath}.", LogLevel.Warn);
                    continue;
                }

                pack.Id = (pack.Id ?? "").Trim();
                if (pack.SchemaVersion != SupportedSchemaVersion || pack.Id.Length == 0)
                {
                    monitor.Log(
                        $"World Knowledge preset is unsupported or has no stable ID: {relativePath}.",
                        LogLevel.Warn);
                    continue;
                }

                pack.Name = (pack.Name ?? "").Trim();
                pack.Entries ??= new List<WorldKnowledgeEntry>();
                choices.Add(new WorldKnowledgePresetChoice
                {
                    Pack = pack,
                    FileName = fileName,
                    FullPath = path,
                    IsBuiltIn = isBuiltIn
                });
            }
            catch (Exception ex)
            {
                monitor.Log($"Could not read World Knowledge preset {relativePath}: {ex.Message}", LogLevel.Warn);
            }
        }

        return choices;
    }
}