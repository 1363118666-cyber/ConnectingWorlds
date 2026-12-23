using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgePresetSeederTests
{
    [Fact]
    public void NewSaveReceivesFiveChineseLocationEntriesAndIsMarkedSeeded()
    {
        WorldKnowledgePresetPack pack = LoadPack("zh");
        var data = new WorldKnowledgeSaveData();

        WorldKnowledgePresetSeedResult result = WorldKnowledgePresetSeeder.Seed(data, pack, "zh");

        Assert.True(result.Changed);
        Assert.Equal(5, result.Added);
        Assert.Equal(
            new[] { "祖祖城", "卡利科沙漠", "姜岛", "芬群岛", "格兰普尔顿" },
            data.Entries.Select(entry => entry.Title));
        Assert.All(data.Entries, entry => Assert.Equal("world-channel-locations", entry.SourcePresetId));
        Assert.Contains("world-channel-locations", data.SeededDefaultIds);
    }

    [Fact]
    public void SeedingAgainDoesNotRecreateDeletedEntries()
    {
        WorldKnowledgePresetPack pack = LoadPack("zh");
        var data = new WorldKnowledgeSaveData();
        WorldKnowledgePresetSeeder.Seed(data, pack, "zh");
        data.Entries.RemoveAll(entry => entry.Id == "world-location-ginger-island");

        WorldKnowledgePresetSeedResult second = WorldKnowledgePresetSeeder.Seed(data, pack, "zh");

        Assert.False(second.Changed);
        Assert.Equal(4, data.Entries.Count);
        Assert.DoesNotContain(data.Entries, entry => entry.Id == "world-location-ginger-island");
    }

    [Fact]
    public void ExistingIdsAndTitlesAreSkippedWithoutOverwritingPlayerText()
    {
        WorldKnowledgePresetPack pack = LoadPack("zh");
        var data = new WorldKnowledgeSaveData
        {
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "world-location-zuzu-city",
                    Title = "我的祖祖城",
                    Content = "玩家修改过的内容。",
                    Keywords = new List<string> { "祖祖城" }
                },
                new()
                {
                    Id = "player-ginger-island",
                    Title = "姜岛",
                    Content = "玩家自己的姜岛笔记。",
                    Keywords = new List<string> { "姜岛" }
                }
            }
        };

        WorldKnowledgePresetSeedResult result = WorldKnowledgePresetSeeder.Seed(data, pack, "zh");

        Assert.True(result.Changed);
        Assert.Equal(1, result.Updated);
        Assert.Equal(1, result.Skipped);
        Assert.Equal("玩家修改过的内容。",
            data.Entries.Single(entry => entry.Id == "world-location-zuzu-city").Content);
        Assert.Equal("玩家自己的姜岛笔记。",
            data.Entries.Single(entry => entry.Title == "姜岛").Content);
        Assert.Single(data.Entries, entry => entry.Title == "姜岛");
    }

    [Fact]
    public void LegacySeedMarkersPreventDeletedEntriesFromComingBack()
    {
        WorldKnowledgePresetPack pack = LoadPack("zh");
        var data = new WorldKnowledgeSaveData
        {
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "world-location-zuzu-city",
                    Title = "祖祖城",
                    Content = "旧存档中保留的一条。",
                    Keywords = new List<string> { "祖祖城" }
                }
            },
            SeededDefaultIds = pack.Entries.Select(entry => entry.Id).ToList()
        };

        WorldKnowledgePresetSeedResult result = WorldKnowledgePresetSeeder.Seed(data, pack, "zh");

        Assert.False(result.Changed);
        Assert.Single(data.Entries);
        Assert.DoesNotContain(data.Entries, entry => entry.Id == "world-location-ginger-island");
    }

    private static WorldKnowledgePresetPack LoadPack(string locale)
    {
        string root = FindModuleRoot();
        string path = Path.Combine(root, "assets", "world-knowledge", "presets", locale, "world_channel_locations.json");
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<WorldKnowledgePresetPack>(File.ReadAllText(path), options)!;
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