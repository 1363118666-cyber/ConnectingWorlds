using System;
using System.Linq;
using System.Text.Json;
using ConnectingWorlds.AliveNpcs.Modules.WorldMap;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldMap;

public sealed class WorldMapPersistenceTests
{
    [Fact]
    public void RoundTrip_PreservesCellsNamesColorsAndKnowledgeIds()
    {
        WorldMapDocument map = WorldMapDocument.CreateEmpty();
        map.TryCreatePlace("Emerald Forest", "bead-06", () => "place-a", out WorldMapPlace? place, out _);
        place!.KnowledgeId = "world-map.location.place-a";
        var editor = new WorldMapEditor(map);
        editor.Paint(new WorldMapCell(3, 4), place.PlaceId);
        editor.Paint(new WorldMapCell(4, 4), place.PlaceId);

        WorldMapSaveData data = WorldMapSerializer.ToSaveData(map);
        string json = JsonSerializer.Serialize(data);
        WorldMapSaveData restoredData = JsonSerializer.Deserialize<WorldMapSaveData>(json)!;
        Assert.True(WorldMapSerializer.TryFromSaveData(restoredData, out WorldMapDocument restored, out var errors));

        Assert.Empty(errors);
        WorldMapPlace saved = Assert.Single(restored.Places);
        Assert.Equal("Emerald Forest", saved.DisplayName);
        Assert.Equal("bead-06", saved.ColorId);
        Assert.Equal("world-map.location.place-a", saved.KnowledgeId);
        Assert.Equal("place-a", restored.GetPlaceId(new WorldMapCell(3, 4)));
        Assert.Equal("place-a", restored.GetPlaceId(new WorldMapCell(4, 4)));
    }

    [Fact]
    public void MissingOrWrongSchema_FallsBackToEmptyMap()
    {
        Assert.True(WorldMapSerializer.TryFromSaveData(null, out WorldMapDocument missing, out var missingErrors));
        Assert.Empty(missing.Places);
        Assert.Equal(64, missing.Width);
        Assert.Equal(48, missing.Height);
        Assert.Empty(missingErrors);

        var wrong = new WorldMapSaveData { SchemaVersion = 99, Width = 64, Height = 48 };
        Assert.True(WorldMapSerializer.TryFromSaveData(wrong, out WorldMapDocument fallback, out var errors));
        Assert.Empty(fallback.Places);
        Assert.NotEmpty(errors);
    }

    [Fact]
    public void InvalidPlacesAndUnknownCellOwners_AreDroppedWithoutThrowing()
    {
        var data = new WorldMapSaveData
        {
            SchemaVersion = 1,
            Width = 64,
            Height = 48,
            Places =
            {
                new WorldMapPlaceSaveData { PlaceId = "place-a", DisplayName = "A", ColorId = "bead-01" },
                new WorldMapPlaceSaveData { PlaceId = "place-a", DisplayName = "Duplicate", ColorId = "bead-02" },
                new WorldMapPlaceSaveData { PlaceId = "place-b", DisplayName = "B", ColorId = "not-a-color" }
            },
            Cells =
            {
                new WorldMapCellSaveData { X = 1, Y = 1, PlaceId = "place-a" },
                new WorldMapCellSaveData { X = 2, Y = 2, PlaceId = "missing" },
                new WorldMapCellSaveData { X = -1, Y = 2, PlaceId = "place-a" }
            }
        };

        Assert.True(WorldMapSerializer.TryFromSaveData(data, out WorldMapDocument map, out var errors));

        Assert.Single(map.Places);
        Assert.Equal("place-a", map.GetPlaceId(new WorldMapCell(1, 1)));
        Assert.Null(map.GetPlaceId(new WorldMapCell(2, 2)));
        Assert.NotEmpty(errors);
    }

    [Fact]
    public void DuplicateNamesAndColors_AreNormalizedCaseInsensitively()
    {
        var data = new WorldMapSaveData
        {
            SchemaVersion = 1,
            Width = 64,
            Height = 48,
            Places =
            {
                new WorldMapPlaceSaveData { PlaceId = "place-a", DisplayName = "Town", ColorId = "bead-01" },
                new WorldMapPlaceSaveData { PlaceId = "place-b", DisplayName = " town ", ColorId = "bead-02" },
                new WorldMapPlaceSaveData { PlaceId = "place-c", DisplayName = "Other", ColorId = "bead-01" }
            }
        };

        Assert.True(WorldMapSerializer.TryFromSaveData(data, out WorldMapDocument map, out _));

        Assert.Single(map.Places);
        Assert.Equal("place-a", map.Places[0].PlaceId);
    }

    [Fact]
    public void EmptyDocuments_HaveIndependentCellStorage()
    {
        WorldMapDocument first = WorldMapDocument.CreateEmpty();
        WorldMapDocument second = WorldMapDocument.CreateEmpty();
        first.TryCreatePlace("A", "bead-01", () => "place-a", out _, out _);
        new WorldMapEditor(first).Paint(new WorldMapCell(0, 0), "place-a");

        Assert.Null(second.GetPlaceId(new WorldMapCell(0, 0)));
    }
}