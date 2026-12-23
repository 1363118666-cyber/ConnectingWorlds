using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldMap;

public sealed class WorldMapLocalizationTests
{
    private static readonly string[] RequiredKeys =
    {
        "world-map.app.name",
        "world-map.tool.brush",
        "world-map.tool.eraser",
        "world-map.tool.fill",
        "world-map.tool.line",
        "world-map.tool.rectangle",
        "world-map.layer.background",
        "world-map.layer.decoration",
        "world-map.layer.places",
        "world-map.decoration.route",
        "world-map.decoration.district",
        "world-map.layer.background-help",
        "world-map.layer.decoration-help",
        "world-map.status.layer",
        "world-map.action.undo",
        "world-map.action.redo",
        "world-map.action.zoom-in",
        "world-map.action.zoom-out",
        "world-map.action.fit",
        "world-map.place.new",
        "world-map.place.rename",
        "world-map.place.recolor",
        "world-map.place.delete",
        "world-map.knowledge.create",
        "world-map.knowledge.edit",
        "world-map.knowledge.unavailable",
        "world-map.knowledge.restore-preset",
        "world-map.preset.zuzu-city",
        "world-map.preset.calico-desert",
        "world-map.preset.ginger-island",
        "world-map.preset.fern-islands",
        "world-map.preset.grampleton",
        "world-map.status.saved",
        "world-map.status.save-failed"
    };

    [Fact]
    public void DefaultAndChineseCatalogs_HaveAllRequiredWorldMapKeys()
    {
        string root = FindModuleRoot();
        Dictionary<string, string> english = Read(Path.Combine(root, "i18n", "default.json"));
        Dictionary<string, string> chinese = Read(Path.Combine(root, "i18n", "zh.json"));

        foreach (string key in RequiredKeys)
        {
            Assert.True(english.TryGetValue(key, out string? en), key);
            Assert.True(chinese.TryGetValue(key, out string? zh), key);
            Assert.False(string.IsNullOrWhiteSpace(en), key);
            Assert.False(string.IsNullOrWhiteSpace(zh), key);
        }

        Assert.Equal(english.Keys.OrderBy(key => key), chinese.Keys.OrderBy(key => key));
    }

    private static Dictionary<string, string> Read(string path)
    {
        return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new();
    }

    private static string FindModuleRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            string candidate = Path.Combine(current.FullName, "src", "ConnectingWorlds.AliveNpcs");
            if (Directory.Exists(candidate))
                return candidate;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not find src/ConnectingWorlds.AliveNpcs.");
    }
}