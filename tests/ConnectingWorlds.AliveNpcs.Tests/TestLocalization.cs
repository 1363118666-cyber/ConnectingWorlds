using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

internal static class TestLocalization
{
    public static WorldChannelText Create(string language)
    {
        Dictionary<string, string> defaultText = Load("default.json");
        Dictionary<string, string> current = string.Equals(language, "zh", StringComparison.OrdinalIgnoreCase)
            ? Load("zh.json")
            : defaultText;

        return new WorldChannelText(
            new DictionarySource(current),
            new DictionarySource(defaultText));
    }

    public static WorldChannelText CreateWithLocalized(
        IReadOnlyDictionary<string, string> localized,
        IReadOnlyDictionary<string, string>? fallback = null)
    {
        fallback ??= Load("default.json");
        return new WorldChannelText(
            new DictionarySource(localized),
            new DictionarySource(fallback));
    }

    public static Dictionary<string, string> Load(string fileName)
    {
        string root = FindModuleRoot();
        string path = Path.Combine(root, "i18n", fileName);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))
            ?? throw new InvalidOperationException($"Could not load {path}.");
    }

    public static string I18nDirectory => Path.Combine(FindModuleRoot(), "i18n");

    private static string FindModuleRoot()
    {
        DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            string candidate = Path.Combine(current.FullName, "src", "ConnectingWorlds.AliveNpcs");
            if (Directory.Exists(candidate))
                return candidate;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not find src/ConnectingWorlds.AliveNpcs.");
    }

    private sealed class DictionarySource : IWorldChannelTextSource
    {
        private readonly IReadOnlyDictionary<string, string> Values;

        public DictionarySource(IReadOnlyDictionary<string, string> values)
        {
            this.Values = values;
        }

        public string? Get(string key, IReadOnlyDictionary<string, string>? tokens)
        {
            return this.Values.TryGetValue(key, out string? value) ? value : null;
        }
    }
}
