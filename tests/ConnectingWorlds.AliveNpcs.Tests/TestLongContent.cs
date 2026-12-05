using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

internal static class TestLongContent
{
    public static WorldChannelContentCatalog Load(string locale)
    {
        WorldChannelContentFile fallback = Read("default");
        WorldChannelContentFile? localized = string.Equals(locale, "default", StringComparison.OrdinalIgnoreCase)
            ? null
            : Read(locale);
        return WorldChannelContentCatalog.Create(fallback, localized);
    }

    public static WorldChannelContentFile Read(string locale)
    {
        string path = FindRepoFile(
            "src",
            "ConnectingWorlds.AliveNpcs",
            "assets",
            "world-channel",
            "content",
            locale,
            "world_channel.json");
        return JsonSerializer.Deserialize<WorldChannelContentFile>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException($"Could not read {path}.");
    }

    private static string FindRepoFile(params string[] relativeParts)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(new[] { directory.FullName }.Concat(relativeParts).ToArray());
            if (File.Exists(candidate))
                return candidate;
            directory = directory.Parent;
        }

        throw new FileNotFoundException(string.Join(Path.DirectorySeparatorChar, relativeParts));
    }
}
