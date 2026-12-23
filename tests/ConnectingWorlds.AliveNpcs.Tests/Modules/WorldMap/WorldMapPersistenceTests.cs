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
        editor.PaintBackground(new WorldMapCell(3, 4), "bead-20");
        editor.PaintDecoration(new WorldMapCell(3, 4), WorldMapDecorationKind.District, "bead-03");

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
        Assert.Equal(WorldMapSerializer.CurrentSchemaVersion, restoredData.SchemaVersion);
        Assert.Equal("bead-20", restored.GetBackgroundColor(new WorldMapCell(3, 4)));
        Assert.Equal(
            new WorldMapDecoration(WorldMapDecorationKind.District, "bead-03"),
            restored.GetDecoration(new WorldMapCell(3, 4)));
        Assert.Null(restored.GetBackgroundColor(new WorldMapCell(4, 4)));
    }

    [Fact]
    public void SchemaOneMap_LoadsWithoutOverwritingAndGetsEmptyVisualLayers()
    {
        var legacy = new WorldMapSaveData
        {
            SchemaVersion = 1,
            Width = 64,
            Height = 48,
            Places =
            {
                new WorldMapPlaceSaveData
                {
                    PlaceId = "zuzu_city",
                    DisplayName = "Zuzu City",
                    ColorId = "bead-08",
                    KnowledgeId = "world-location-zuzu-city"
                }
            },
            Cells =
            {
                new WorldMapCellSaveData { X = 7, Y = 9, PlaceId = "zuzu_city" }
            }
        };

        Assert.True(WorldMapSerializer.TryFromSaveData(
            legacy, out WorldMapDocument map, out var errors, out bool fatal));

        Assert.False(fatal);
        Assert.Empty(errors);
        Assert.Equal(2, WorldMapSerializer.CurrentSchemaVersion);
        Assert.Equal("zuzu_city", map.GetPlaceId(new WorldMapCell(7, 9)));
        Assert.Null(map.GetBackgroundColor(new WorldMapCell(7, 9)));
        Assert.Null(map.GetDecoration(new WorldMapCell(7, 9)));
    }

    [Fact]
    public void InvalidVisualCells_AreDroppedWithoutAffectingOtherLayers()
    {
        var data = new WorldMapSaveData
        {
            SchemaVersion = 2,
            Width = 64,
            Height = 48,
            BackgroundCells =
            {
                new WorldMapBackgroundCellSaveData { X = 1, Y = 1, ColorId = "bead-20" },
                new WorldMapBackgroundCellSaveData { X = 1, Y = 1, ColorId = "bead-05" },
                new WorldMapBackgroundCellSaveData { X = 2, Y = 2, ColorId = "missing" }
            },
            DecorationCells =
            {
                new WorldMapDecorationCellSaveData
                {
                    X = 1, Y = 1, Kind = "route", ColorId = "bead-16"
                },
                new WorldMapDecorationCellSaveData
                {
                    X = 3, Y = 3, Kind = "not-a-kind", ColorId = "bead-16"
                },
                new WorldMapDecorationCellSaveData
                {
                    X = 64, Y = 1, Kind = "district", ColorId = "bead-03"
                }
            }
        };

        Assert.True(WorldMapSerializer.TryFromSaveData(data, out WorldMapDocument map, out var errors));

        Assert.Equal("bead-20", map.GetBackgroundColor(new WorldMapCell(1, 1)));
        Assert.Null(map.GetBackgroundColor(new WorldMapCell(2, 2)));
        Assert.Equal(
            new WorldMapDecoration(WorldMapDecorationKind.Route, "bead-16"),
            map.GetDecoration(new WorldMapCell(1, 1)));
        Assert.Null(map.GetDecoration(new WorldMapCell(3, 3)));
        Assert.NotEmpty(errors);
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