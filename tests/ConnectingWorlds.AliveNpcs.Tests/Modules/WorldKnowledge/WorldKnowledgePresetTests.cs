using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgePresetTests
{
    [Theory]
    [InlineData("pt-BR", new[] { "default", "pt-BR", "pt" }, "pt-BR")]
    [InlineData("pt_BR", new[] { "default", "pt" }, "pt")]
    [InlineData("de-DE", new[] { "default", "zh" }, "default")]
    public void LocaleSelectionUsesExactThenPrimaryThenDefault(
        string requested,
        string[] available,
        string expected)
    {
        Assert.Equal(expected, WorldKnowledgePresetLocale.Resolve(requested, available));
    }

    [Fact]
    public void ImporterAddsEntriesAndRecordsTheirPresetSource()
    {
        var data = new WorldKnowledgeSaveData();
        WorldKnowledgePresetPack pack = Pack(
            "world-channel",
            3,
            Entry("place", "祖祖城", "祖祖城是山谷外最大的城市。", "祖祖城"));

        WorldKnowledgePresetImportResult result =
            WorldKnowledgePresetImporter.Import(data, pack, "zh");

        Assert.Equal(1, result.Added);
        Assert.Equal(0, result.Skipped);
        WorldKnowledgeEntry entry = Assert.Single(data.Entries);
        Assert.Equal("world-channel", entry.SourcePresetId);
        Assert.Equal(3, entry.SourcePresetVersion);
        Assert.Equal("zh", entry.SourceLocale);
    }

    [Fact]
    public void ImporterSkipsExistingIdsAndTitlesWithoutOverwritingThem()
    {
        var data = new WorldKnowledgeSaveData
        {
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "place",
                    Title = "Original",
                    Content = "Original text.",
                    Keywords = new List<string> { "place" }
                },
                new()
                {
                    Id = "other-id",
                    Title = "祖祖城",
                    Content = "Player version.",
                    Keywords = new List<string> { "祖祖城" }
                }
            }
        };
        WorldKnowledgePresetPack pack = Pack(
            "world-channel",
            1,
            Entry("place", "Replacement", "Replacement text.", "place"),
            Entry("new-id", "祖祖城", "Preset text.", "祖祖城"),
            Entry("third", "姜岛", "姜岛 is tropical.", "姜岛"));

        WorldKnowledgePresetImportResult result =
            WorldKnowledgePresetImporter.Import(data, pack, "zh");

        Assert.Equal(1, result.Added);
        Assert.Equal(1, result.Updated);
        Assert.Equal(1, result.Skipped);
        Assert.Equal("Original text.", data.Entries.Single(entry => entry.Id == "place").Content);
        Assert.Equal("Player version.", data.Entries.Single(entry => entry.Title == "祖祖城").Content);
    }

    [Fact]
    public void PresetSourceSurvivesNormalizationAndEditing()
    {
        var data = new WorldKnowledgeSaveData();
        WorldKnowledgePresetPack pack = Pack(
            "world-channel",
            3,
            Entry("place", "Zuzu City", "Zuzu City is the largest city beyond the valley.", "Zuzu City"));
        WorldKnowledgePresetImporter.Import(data, pack, "en");

        data.Normalize();
        WorldKnowledgeEntry imported = Assert.Single(data.Entries);
        Assert.Equal("world-channel", imported.SourcePresetId);
        Assert.Equal(3, imported.SourcePresetVersion);
        Assert.Equal("en", imported.SourceLocale);

        WorldKnowledgeEditorDraft draft = WorldKnowledgeEditorDraft.FromEntry(imported);
        draft.Content = "Player-edited text.";
        Assert.True(draft.TryCreateEntry(out WorldKnowledgeEntry? edited));
        Assert.Equal("world-channel", edited!.SourcePresetId);
        Assert.Equal(3, edited.SourcePresetVersion);
        Assert.Equal("en", edited.SourceLocale);
    }

    [Fact]
    public void ReimportingTheSamePackIsIdempotent()
    {
        var data = new WorldKnowledgeSaveData();
        WorldKnowledgePresetPack pack = Pack(
            "world-channel",
            1,
            Entry("one", "Zuzu City", "City fact.", "Zuzu City"),
            Entry("two", "Ginger Island", "Island fact.", "Ginger Island"));

        WorldKnowledgePresetImportResult first = WorldKnowledgePresetImporter.Import(data, pack, "en");
        WorldKnowledgePresetImportResult second = WorldKnowledgePresetImporter.Import(data, pack, "en");

        Assert.Equal(2, first.Added);
        Assert.Equal(0, second.Added);
        Assert.Equal(2, second.Skipped);
        Assert.Equal(2, data.Entries.Count);
    }

    [Fact]
    public void DefaultAndChinesePresetFilesShareStableIds()
    {
        string root = FindModuleRoot();
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        string defaultPath = Path.Combine(root, "assets", "world-knowledge", "presets", "default", "world_channel_locations.json");
        string zhPath = Path.Combine(root, "assets", "world-knowledge", "presets", "zh", "world_channel_locations.json");
        WorldKnowledgePresetPack english = JsonSerializer.Deserialize<WorldKnowledgePresetPack>(File.ReadAllText(defaultPath), options)!;
        WorldKnowledgePresetPack chinese = JsonSerializer.Deserialize<WorldKnowledgePresetPack>(File.ReadAllText(zhPath), options)!;

        Assert.Equal(
            english.Entries.Select(entry => entry.Id).OrderBy(id => id),
            chinese.Entries.Select(entry => entry.Id).OrderBy(id => id));
        Assert.All(english.Entries, entry => Assert.Contains(entry.Title, entry.Keywords));
        Assert.All(chinese.Entries, entry => Assert.Contains(entry.Title, entry.Keywords));
        Assert.Equal(5, english.Entries.Count);
        Assert.Equal(5, chinese.Entries.Count);
        Assert.Equal(
            new[] { "Zuzu City", "Calico Desert", "Ginger Island", "Fern Islands", "Grampleton" },
            english.Entries.Select(entry => entry.Title));
        Assert.Equal(
            new[] { "祖祖城", "卡利科沙漠", "姜岛", "芬群岛", "格兰普尔顿" },
            chinese.Entries.Select(entry => entry.Title));
    }

    private static WorldKnowledgePresetPack Pack(string id, int version, params WorldKnowledgeEntry[] entries)
    {
        return new WorldKnowledgePresetPack
        {
            SchemaVersion = 1,
            Id = id,
            Version = version,
            Name = "Test preset",
            Entries = entries.ToList()
        };
    }

    private static WorldKnowledgeEntry Entry(string id, string title, string content, string keyword)
    {
        return new WorldKnowledgeEntry
        {
            Id = id,
            Title = title,
            Content = content,
            Keywords = new List<string> { keyword }
        };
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