using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ConnectingWorlds.AliveNpcs.Modules.WorldMap;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldMap;

public sealed class WorldMapInitialPresetTests
{
    private static readonly IReadOnlyDictionary<string, string> LocalizedNames =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["world-map.preset.zuzu-city"] = "Zuzu City",
            ["world-map.preset.calico-desert"] = "Calico Desert",
            ["world-map.preset.ginger-island"] = "Ginger Island",
            ["world-map.preset.fern-islands"] = "Fern Islands",
            ["world-map.preset.grampleton"] = "Grampleton"
        };

    [Fact]
    public void InitialPreset_HasFiveFixedPlacesWithPresetKnowledgeLinks()
    {
        WorldMapSaveData save = BuildShippedPreset();

        Assert.Equal(5, save.Places.Count);
        Assert.Equal(
            new[] { "calico_desert", "fern_islands", "ginger_island", "grampleton", "zuzu_city" },
            save.Places.Select(place => place.PlaceId).OrderBy(id => id, StringComparer.Ordinal));
        Assert.Equal(
            new Dictionary<string, string>
            {
                ["zuzu_city"] = "world-location-zuzu-city",
                ["calico_desert"] = "world-location-calico-desert",
                ["ginger_island"] = "world-location-ginger-island",
                ["fern_islands"] = "world-location-fern-islands",
                ["grampleton"] = "world-location-grampleton"
            },
            save.Places.ToDictionary(place => place.PlaceId, place => place.KnowledgeId));
        Assert.Equal(
            new Dictionary<string, string>
            {
                ["zuzu_city"] = "bead-08",
                ["calico_desert"] = "bead-02",
                ["ginger_island"] = "bead-03",
                ["fern_islands"] = "bead-05",
                ["grampleton"] = "bead-22"
            },
            save.Places.ToDictionary(place => place.PlaceId, place => place.ColorId));
        Assert.DoesNotContain(save.Places, place => place.PlaceId == "pelican_town");
    }

    [Fact]
    public void InitialPreset_StoresTheFiveDrawnShapesAsPlaceIdCells()
    {
        WorldMapSaveData save = BuildShippedPreset();

        Assert.Equal(2, save.SchemaVersion);
        Assert.Empty(save.BackgroundCells);
        Assert.Empty(save.DecorationCells);
        Assert.Equal(67, save.Cells.Count);
        Assert.Equal(67, save.Cells.Select(cell => (cell.X, cell.Y)).Distinct().Count());
        Assert.All(save.Cells, cell =>
        {
            Assert.Contains(save.Places, place => place.PlaceId == cell.PlaceId);
            Assert.InRange(cell.X, 0, 63);
            Assert.InRange(cell.Y, 0, 47);
        });
        Assert.DoesNotContain(save.Cells, cell => cell.PlaceId.StartsWith("bead-", StringComparison.Ordinal));

        AssertCells(save, "calico_desert", new[]
        {
            new WorldMapCell(17, 10), new WorldMapCell(18, 9), new WorldMapCell(18, 10),
            new WorldMapCell(18, 11), new WorldMapCell(19, 10), new WorldMapCell(19, 11),
            new WorldMapCell(19, 12), new WorldMapCell(20, 9), new WorldMapCell(20, 10),
            new WorldMapCell(20, 11), new WorldMapCell(20, 12), new WorldMapCell(21, 10),
            new WorldMapCell(21, 11)
        });
        AssertCells(save, "zuzu_city", new[]
        {
            new WorldMapCell(35, 12), new WorldMapCell(36, 11), new WorldMapCell(36, 12),
            new WorldMapCell(36, 13), new WorldMapCell(37, 11), new WorldMapCell(37, 12),
            new WorldMapCell(37, 13), new WorldMapCell(37, 14), new WorldMapCell(37, 15),
            new WorldMapCell(38, 10), new WorldMapCell(38, 11), new WorldMapCell(38, 12),
            new WorldMapCell(38, 13), new WorldMapCell(38, 14), new WorldMapCell(38, 15),
            new WorldMapCell(39, 12), new WorldMapCell(39, 14)
        });
        AssertCells(save, "ginger_island", new[]
        {
            new WorldMapCell(26, 30), new WorldMapCell(27, 29), new WorldMapCell(27, 30),
            new WorldMapCell(27, 31), new WorldMapCell(28, 29), new WorldMapCell(28, 30),
            new WorldMapCell(28, 31), new WorldMapCell(29, 29), new WorldMapCell(29, 30),
            new WorldMapCell(29, 31), new WorldMapCell(30, 30), new WorldMapCell(30, 31),
            new WorldMapCell(31, 31)
        });
        AssertCells(save, "fern_islands", new[]
        {
            new WorldMapCell(40, 24), new WorldMapCell(41, 21), new WorldMapCell(41, 22),
            new WorldMapCell(41, 24), new WorldMapCell(41, 25), new WorldMapCell(43, 22),
            new WorldMapCell(43, 23), new WorldMapCell(43, 25), new WorldMapCell(44, 21),
            new WorldMapCell(44, 25), new WorldMapCell(45, 23)
        });
        AssertCells(save, "grampleton", new[]
        {
            new WorldMapCell(8, 21), new WorldMapCell(9, 20), new WorldMapCell(9, 21),
            new WorldMapCell(10, 19), new WorldMapCell(10, 20), new WorldMapCell(10, 21),
            new WorldMapCell(10, 22), new WorldMapCell(11, 19), new WorldMapCell(11, 20),
            new WorldMapCell(11, 21), new WorldMapCell(12, 18), new WorldMapCell(12, 19),
            new WorldMapCell(12, 20)
        });
    }

    [Fact]
    public void InitialPreset_RejectsUnresolvedLocalizationKeys()
    {
        string path = Path.Combine(FindModuleRoot(), "assets", "world-map", "data", "initial-map.json");
        WorldMapInitialPresetData data =
            JsonSerializer.Deserialize<WorldMapInitialPresetData>(File.ReadAllText(path))!;

        Assert.Throws<InvalidOperationException>(
            () => WorldMapInitialPresetBuilder.Build(data, key => key));
    }

    [Fact]
    public void SaveStore_SeedsInitialPresetOnlyWhenNoMapDataExists()
    {
        WorldMapSaveData preset = BuildShippedPreset();
        WorldMapSaveData? written = null;
        int writes = 0;
        var store = new WorldMapSaveStore(
            () => null,
            data => { written = data; writes++; });

        Assert.True(store.Load());
        Assert.False(store.HasExistingSave);
        Assert.Equal(WorldMapInitialSeedStatus.Seeded, store.TrySeedInitial(preset));
        Assert.Equal(1, writes);
        Assert.NotNull(written);
        Assert.Equal(5, store.Document.Places.Count);
        Assert.True(store.HasExistingSave);
        Assert.Equal(WorldMapInitialSeedStatus.AlreadyInitialized, store.TrySeedInitial(preset));
        Assert.Equal(1, writes);
    }

    [Fact]
    public void SaveStore_DoesNotSeedOverAnExistingMap_EvenWhenTheMapIsEmpty()
    {
        var disk = new WorldMapSaveData
        {
            SchemaVersion = 1,
            Width = 64,
            Height = 48
        };
        int writes = 0;
        var store = new WorldMapSaveStore(() => disk, _ => writes++);

        Assert.True(store.Load());
        Assert.True(store.HasExistingSave);
        Assert.Equal(WorldMapInitialSeedStatus.AlreadyInitialized, store.TrySeedInitial(BuildShippedPreset()));
        Assert.Empty(store.Document.Places);
        Assert.Equal(0, writes);
    }

    [Fact]
    public void SaveStore_DoesNotResurrectADeletedBuiltin()
    {
        WorldMapSaveData? disk = null;
        var first = new WorldMapSaveStore(
            () => disk,
            data => disk = data);
        Assert.True(first.Load());
        Assert.Equal(WorldMapInitialSeedStatus.Seeded, first.TrySeedInitial(BuildShippedPreset()));
        Assert.True(first.Document.DeletePlace("zuzu_city"));
        Assert.True(first.Save());

        var second = new WorldMapSaveStore(
            () => disk,
            _ => throw new InvalidOperationException("existing map must not be reseeded"));
        Assert.True(second.Load());
        Assert.Equal(WorldMapInitialSeedStatus.AlreadyInitialized, second.TrySeedInitial(BuildShippedPreset()));
        Assert.DoesNotContain(second.Document.Places, place => place.PlaceId == "zuzu_city");
    }

    [Fact]
    public void BuiltinKnowledge_RestoresPresetLinkWithoutCreatingOrSavingKnowledge()
    {
        var bridge = new RecordingBridge();
        bridge.Entries["world-location-zuzu-city"] = Entry("world-location-zuzu-city");
        var service = new WorldMapKnowledgeService(bridge);
        var place = new WorldMapPlace
        {
            PlaceId = "zuzu_city",
            DisplayName = "Zuzu City",
            ColorId = "bead-08",
            KnowledgeId = ""
        };

        WorldMapKnowledgeSnapshot before = service.GetSnapshot(place);
        Assert.True(before.CanRestorePresetLink);
        Assert.Equal("world-location-zuzu-city", before.PresetKnowledgeId);
        Assert.True(service.RestorePresetLink(place, () => true));

        Assert.Equal("world-location-zuzu-city", place.KnowledgeId);
        Assert.Empty(bridge.Saved);
        Assert.Equal(WorldMapKnowledgeStatus.Linked, service.GetSnapshot(place).Status);
    }

    [Fact]
    public void BuiltinKnowledge_EditNeverTargetsTheCustomMapKnowledgeId()
    {
        var bridge = new RecordingBridge();
        bridge.Entries["world-location-zuzu-city"] = Entry("world-location-zuzu-city");
        var service = new WorldMapKnowledgeService(bridge);
        var place = new WorldMapPlace
        {
            PlaceId = "zuzu_city",
            DisplayName = "Zuzu City",
            ColorId = "bead-08"
        };
        WorldKnowledgeBridgeEntry draft = Entry("accidental-duplicate", "Edited");
        draft.Content = "Edited preset knowledge.";

        WorldMapKnowledgeSaveOutcome result = service.Save(place, draft);

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Saved, result.Status);
        Assert.Equal("world-location-zuzu-city", place.KnowledgeId);
        Assert.Equal("world-location-zuzu-city", Assert.Single(bridge.Saved).Id);
        Assert.DoesNotContain(bridge.Saved, entry => entry.Id.StartsWith("world-map.location.", StringComparison.Ordinal));
    }

    [Fact]
    public void CustomKnowledge_UsesMapLocationIdAndWorldMapSourceMarker()
    {
        var service = new WorldMapKnowledgeService(new RecordingBridge { IsAvailable = true });
        var place = new WorldMapPlace
        {
            PlaceId = "place-0123456789abcdef0123456789abcdef",
            DisplayName = "My Place",
            ColorId = "bead-12"
        };

        WorldKnowledgeBridgeEntry entry = service.BuildNewEntry(place, "zh-CN");

        Assert.Equal("world-map.location." + place.PlaceId, entry.Id);
        Assert.Equal("world-map", entry.SourcePresetId);
        Assert.Equal(1, entry.SourcePresetVersion);
        Assert.Equal("zh-CN", entry.SourceLocale);
    }

    [Fact]
    public void CustomKnowledge_EditStampsWorldMapSourceMarker()
    {
        var bridge = new RecordingBridge();
        var service = new WorldMapKnowledgeService(bridge);
        var place = new WorldMapPlace
        {
            PlaceId = "place-0123456789abcdef0123456789abcdef",
            DisplayName = "My Place",
            ColorId = "bead-12"
        };
        WorldKnowledgeBridgeEntry draft = Entry("world-map.location." + place.PlaceId, "My Place");
        draft.SourcePresetId = "";
        draft.Content = "A custom place.";

        service.Save(place, draft);

        WorldKnowledgeBridgeEntry saved = Assert.Single(bridge.Saved);
        Assert.Equal("world-map", saved.SourcePresetId);
        Assert.Equal(1, saved.SourcePresetVersion);
    }

    [Fact]
    public void BuiltinKnowledge_EditDoesNotReplaceItsExistingSourceMarker()
    {
        var bridge = new RecordingBridge();
        bridge.Entries["world-location-zuzu-city"] = Entry("world-location-zuzu-city");
        bridge.Entries["world-location-zuzu-city"].SourcePresetId = "world-channel-locations";
        bridge.Entries["world-location-zuzu-city"].SourcePresetVersion = 1;
        var service = new WorldMapKnowledgeService(bridge);
        var place = new WorldMapPlace
        {
            PlaceId = "zuzu_city",
            DisplayName = "Zuzu City",
            ColorId = "bead-08"
        };

        service.Save(place, Entry("world-location-zuzu-city", "Zuzu City"));

        WorldKnowledgeBridgeEntry saved = Assert.Single(bridge.Saved);
        Assert.Equal("world-channel-locations", saved.SourcePresetId);
        Assert.Equal(1, saved.SourcePresetVersion);
    }

    [Fact]
    public void BuiltinMissingKnowledge_DoesNotOfferRestoreAndCanRebuildOnlyThePresetId()
    {
        var bridge = new RecordingBridge();
        var service = new WorldMapKnowledgeService(bridge);
        var place = new WorldMapPlace
        {
            PlaceId = "zuzu_city",
            DisplayName = "Zuzu City",
            ColorId = "bead-08",
            KnowledgeId = "world-location-zuzu-city"
        };

        WorldMapKnowledgeSnapshot snapshot = service.GetSnapshot(place);
        Assert.Equal(WorldMapKnowledgeStatus.Missing, snapshot.Status);
        Assert.False(snapshot.CanRestorePresetLink);
        Assert.Equal("world-location-zuzu-city", snapshot.PresetKnowledgeId);

        WorldKnowledgeBridgeEntry entry = service.BuildNewEntry(place, "en");
        entry.Content = "Rebuilt preset knowledge.";
        WorldMapKnowledgeSaveOutcome result = service.Save(place, entry);

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Saved, result.Status);
        WorldKnowledgeBridgeEntry saved = Assert.Single(bridge.Saved);
        Assert.Equal("world-location-zuzu-city", saved.Id);
        Assert.DoesNotContain(bridge.Saved, value => value.Id.StartsWith("world-map.location.", StringComparison.Ordinal));
    }

    [Fact]
    public void BuiltinKnowledge_RemainsUsableWhenKnowledgeIsUnavailable()
    {
        var service = new WorldMapKnowledgeService(new RecordingBridge { IsAvailable = false });
        var place = new WorldMapPlace
        {
            PlaceId = "ginger_island",
            DisplayName = "Ginger Island",
            ColorId = "bead-03",
            KnowledgeId = "world-location-ginger-island"
        };

        Assert.Equal(WorldMapKnowledgeStatus.Unavailable, service.GetSnapshot(place).Status);
        Assert.False(service.RestorePresetLink(place, () => false));
        Assert.Equal("world-location-ginger-island", place.KnowledgeId);
    }

    private static void AssertCells(WorldMapSaveData save, string placeId, IEnumerable<WorldMapCell> expected)
    {
        WorldMapCell[] actual = save.Cells
            .Where(cell => string.Equals(cell.PlaceId, placeId, StringComparison.Ordinal))
            .Select(cell => new WorldMapCell(cell.X, cell.Y))
            .OrderBy(cell => cell.Y)
            .ThenBy(cell => cell.X)
            .ToArray();
        WorldMapCell[] expectedOrdered = expected.OrderBy(cell => cell.Y).ThenBy(cell => cell.X).ToArray();
        Assert.Equal(expectedOrdered, actual);
    }

    private static WorldMapSaveData BuildShippedPreset()
    {
        string path = Path.Combine(FindModuleRoot(), "assets", "world-map", "data", "initial-map.json");
        WorldMapInitialPresetData data =
            JsonSerializer.Deserialize<WorldMapInitialPresetData>(File.ReadAllText(path))
            ?? throw new InvalidDataException("Initial map preset is empty.");
        return WorldMapInitialPresetBuilder.Build(data, key =>
            LocalizedNames.TryGetValue(key, out string? name) ? name : key);
    }

    private static WorldKnowledgeBridgeEntry Entry(string id, string title = "Zuzu City")
    {
        return new WorldKnowledgeBridgeEntry
        {
            Id = id,
            Title = title,
            Content = "Preset content",
            Keywords = new List<string> { title },
            MatchMode = WorldKnowledgeBridgeMatchMode.Any,
            Enabled = true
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

    private sealed class RecordingBridge : IWorldKnowledgeEntryBridge
    {
        public bool IsAvailable { get; set; } = true;
        public Dictionary<string, WorldKnowledgeBridgeEntry> Entries { get; } =
            new(StringComparer.OrdinalIgnoreCase);
        public List<WorldKnowledgeBridgeEntry> Saved { get; } = new();

        public WorldKnowledgeBridgeEntry? GetEntry(string knowledgeId) =>
            this.Entries.TryGetValue(knowledgeId, out WorldKnowledgeBridgeEntry? entry) ? entry : null;

        public WorldKnowledgeBridgeSaveResult SaveEntry(WorldKnowledgeBridgeEntry entry)
        {
            WorldKnowledgeBridgeEntry copy = entry.Clone();
            this.Entries[copy.Id] = copy;
            this.Saved.Add(copy);
            return new WorldKnowledgeBridgeSaveResult
            {
                Status = WorldKnowledgeBridgeSaveStatus.Saved,
                Entry = copy
            };
        }

        public WorldKnowledgeBridgePreview Preview(string npcName, string text) => new();
    }
}