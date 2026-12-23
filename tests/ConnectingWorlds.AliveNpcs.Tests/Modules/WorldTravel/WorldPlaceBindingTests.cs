using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class WorldPlaceBindingTests
{
    [Fact]
    public void FindAt_RequiresTheSameLocationAndATileInsideTheRange()
    {
        var state = new WorldPlaceSaveData
        {
            Bindings = new List<WorldPlaceBinding>
            {
                new()
                {
                    PlaceId = "place-1",
                    LocationUniqueName = "Custom_SeafoodCabin",
                    DisplayName = "Seafood Cabin",
                    Areas = new List<PlaceTileArea> { new(10, 5, 4, 3) },
                    KnowledgeEntryIds = new List<string> { "knowledge-seafood" }
                }
            }
        };
        state.Normalize();

        Assert.NotNull(state.FindAt("Custom_SeafoodCabin", 10, 5));
        Assert.NotNull(state.FindAt("custom_seafoodcabin", 13, 7));
        Assert.Null(state.FindAt("Custom_SeafoodCabin", 14, 7));
        Assert.Null(state.FindAt("Town", 10, 5));
    }

    [Fact]
    public void Overlap_IsRejectedWithinTheSameLocationButNotAcrossLocations()
    {
        var state = new WorldPlaceSaveData
        {
            Bindings = new List<WorldPlaceBinding>
            {
                new()
                {
                    PlaceId = "place-1",
                    LocationUniqueName = "Town",
                    Areas = new List<PlaceTileArea> { new(2, 2, 5, 5) }
                }
            }
        };
        state.Normalize();

        Assert.False(state.CanAdd("Town", new PlaceTileArea(6, 6, 3, 3)));
        Assert.True(state.CanAdd("Farm", new PlaceTileArea(6, 6, 3, 3)));
        Assert.True(state.CanAdd("Town", new PlaceTileArea(7, 7, 3, 3)));
    }

    [Fact]
    public void CreatingASecondOverlappingPlaceIsRejectedWithoutMutatingTheFirst()
    {
        var state = new WorldPlaceSaveData();
        PlaceSaveResult first = state.TryCreate("Town", "Market", new PlaceTileArea(2, 2, 5, 5), new[] { "k1" });
        PlaceSaveResult overlap = state.TryCreate("Town", "Other", new PlaceTileArea(6, 6, 3, 3), new[] { "k2" });
        PlaceSaveResult separate = state.TryCreate("Town", "Other", new PlaceTileArea(8, 8, 2, 2), new[] { "k2" });

        Assert.Equal(PlaceSaveStatus.Saved, first.Status);
        Assert.Equal(PlaceSaveStatus.Overlap, overlap.Status);
        Assert.Equal(PlaceSaveStatus.Saved, separate.Status);
        Assert.Equal(2, state.Bindings.Count);
        Assert.NotNull(state.FindAt("Town", 2, 2));
        Assert.NotNull(state.FindAt("Town", 9, 9));
    }

    [Fact]
    public void UpdatingKeepsTheSamePlaceIdAndArea()
    {
        var state = new WorldPlaceSaveData();
        state.TryCreate("FarmHouse", "农舍", new PlaceTileArea(1, 15, 7, 7), new[] { "bathroom" });
        WorldPlaceBinding created = Assert.Single(state.Bindings);

        PlaceSaveResult result = state.TryUpdate(
            created.PlaceId,
            "浴室",
            new[] { "bathroom" });

        Assert.Equal(PlaceSaveStatus.Saved, result.Status);
        WorldPlaceBinding updated = Assert.Single(state.Bindings);
        Assert.Equal(created.PlaceId, updated.PlaceId);
        Assert.Equal("浴室", updated.DisplayName);
        Assert.Equal(created.LocationUniqueName, updated.LocationUniqueName);
        Assert.Equal(created.Areas.Single(), updated.Areas.Single());
    }

    [Fact]
    public void UpdatingRejectsAnEmptyKnowledgeSelectionWithoutChangingTheBinding()
    {
        var state = new WorldPlaceSaveData();
        state.TryCreate("FarmHouse", "农舍", new PlaceTileArea(1, 15, 7, 7), new[] { "bathroom" });
        WorldPlaceBinding created = Assert.Single(state.Bindings);

        PlaceSaveResult result = state.TryUpdate(created.PlaceId, "浴室", Array.Empty<string>());

        Assert.Equal(PlaceSaveStatus.Invalid, result.Status);
        Assert.Equal("农舍", created.DisplayName);
        Assert.Equal("bathroom", Assert.Single(created.KnowledgeEntryIds));
    }

    [Fact]
    public void RemovingABindingCannotAffectOtherBindings()
    {
        var state = new WorldPlaceSaveData();
        state.TryCreate("FarmHouse", "浴室", new PlaceTileArea(1, 15, 7, 7), new[] { "bathroom" });
        state.TryCreate("FarmHouse", "厨房", new PlaceTileArea(20, 18, 3, 3), new[] { "kitchen" });

        bool removed = state.Remove(state.Bindings[0].PlaceId);

        Assert.True(removed);
        WorldPlaceBinding remaining = Assert.Single(state.Bindings);
        Assert.Equal("厨房", remaining.DisplayName);
    }
    [Fact]
    public void SavingFailureCanRestoreThePreviousBindings()
    {
        var state = new WorldPlaceSaveData();
        state.TryCreate("FarmHouse", "Kitchen", new PlaceTileArea(1, 1, 2, 2), new[] { "k1" });
        WorldPlaceSaveData before = state.Snapshot();
        state.TryCreate("FarmHouse", "Cellar", new PlaceTileArea(4, 4, 2, 2), new[] { "k2" });

        state.ReplaceWith(before);

        WorldPlaceBinding binding = Assert.Single(state.Bindings);
        Assert.Equal("Kitchen", binding.DisplayName);
        Assert.Null(state.FindAt("FarmHouse", 4, 4));
    }
    [Fact]
    public void SaveData_RoundTripsBindingsSeparatelyFromTravelData()
    {
        var data = new WorldPlaceSaveData
        {
            Bindings = new List<WorldPlaceBinding>
            {
                new()
                {
                    PlaceId = "place-1",
                    LocationUniqueName = "FarmHouse",
                    DisplayName = "Farmhouse",
                    Areas = new List<PlaceTileArea> { new(1, 2, 6, 4) },
                    KnowledgeEntryIds = new List<string> { "knowledge-house" }
                }
            }
        };

        string json = WorldTravelJson.Serialize(data);
        WorldPlaceSaveData? copy = WorldTravelJson.Deserialize<WorldPlaceSaveData>(json);
        copy!.Normalize();

        WorldPlaceBinding binding = Assert.Single(copy.Bindings);
        Assert.Equal("FarmHouse", binding.LocationUniqueName);
        Assert.Equal(new PlaceTileArea(1, 2, 6, 4), Assert.Single(binding.Areas));
        Assert.Equal("knowledge-house", Assert.Single(binding.KnowledgeEntryIds));
    }

    [Fact]
    public void ArbitraryTileShapesRoundTripAndMatchOnlyTheirPaintedTiles()
    {
        var data = new WorldPlaceSaveData();
        PlaceSaveResult result = data.TryCreateShape(
            "FarmHouse",
            "农舍",
            "浴室",
            new[]
            {
                new PlaceTileCoordinate(1, 1),
                new PlaceTileCoordinate(2, 1),
                new PlaceTileCoordinate(2, 2)
            },
            new[] { "bathroom" });

        Assert.Equal(PlaceSaveStatus.Saved, result.Status);
        WorldPlaceBinding binding = Assert.Single(data.Bindings);
        Assert.Equal("农舍", binding.LocationDisplayName);
        Assert.Equal(3, binding.Tiles.Count);
        Assert.True(binding.Contains("FarmHouse", 2, 2));
        Assert.False(binding.Contains("FarmHouse", 1, 2));

        string json = WorldTravelJson.Serialize(data);
        WorldPlaceSaveData copy = WorldTravelJson.Deserialize<WorldPlaceSaveData>(json)!;
        copy.Normalize();
        Assert.Equal(3, Assert.Single(copy.Bindings).Tiles.Count);
    }

    [Fact]
    public void ArbitraryShapesRejectATileOverlapWithAnotherPlaceOnTheSameMap()
    {
        var data = new WorldPlaceSaveData();
        data.TryCreateShape(
            "Town",
            "鹈鹕镇",
            "广场",
            new[]
            {
                new PlaceTileCoordinate(2, 2),
                new PlaceTileCoordinate(3, 2)
            },
            new[] { "square" });

        PlaceSaveResult result = data.TryCreateShape(
            "Town",
            "鹈鹕镇",
            "商店",
            new[]
            {
                new PlaceTileCoordinate(3, 2),
                new PlaceTileCoordinate(4, 2)
            },
            new[] { "shop" });

        Assert.Equal(PlaceSaveStatus.Overlap, result.Status);
        Assert.Single(data.Bindings);
    }

    [Fact]
    public void UpdatingAShapeCanShrinkAndExpandWhileKeepingIdentityNameAndKnowledge()
    {
        var data = new WorldPlaceSaveData();
        data.TryCreateShape(
            "FarmHouse",
            "农舍",
            "浴室",
            new[]
            {
                new PlaceTileCoordinate(1, 1),
                new PlaceTileCoordinate(2, 1)
            },
            new[] { "bathroom" });
        WorldPlaceBinding binding = Assert.Single(data.Bindings);

        PlaceSaveResult expanded = data.TryUpdateShape(
            binding.PlaceId,
            new[]
            {
                new PlaceTileCoordinate(2, 1),
                new PlaceTileCoordinate(3, 1),
                new PlaceTileCoordinate(3, 2)
            });

        Assert.Equal(PlaceSaveStatus.Saved, expanded.Status);
        Assert.Equal(binding.PlaceId, Assert.Single(data.Bindings).PlaceId);
        Assert.Equal("浴室", binding.DisplayName);
        Assert.Equal("bathroom", Assert.Single(binding.KnowledgeEntryIds));
        Assert.True(binding.Contains("FarmHouse", 3, 2));
        Assert.False(binding.Contains("FarmHouse", 1, 1));
    }

    [Fact]
    public void UpdatingAShapeRejectsAnEmptyOrOverlappingResultWithoutMutatingTheOriginal()
    {
        var data = new WorldPlaceSaveData();
        data.TryCreateShape(
            "Town",
            "鹈鹕镇",
            "广场",
            new[] { new PlaceTileCoordinate(1, 1) },
            new[] { "square" });
        data.TryCreateShape(
            "Town",
            "鹈鹕镇",
            "商店",
            new[] { new PlaceTileCoordinate(4, 4) },
            new[] { "shop" });
        WorldPlaceBinding first = data.Bindings[0];

        Assert.Equal(
            PlaceSaveStatus.Invalid,
            data.TryUpdateShape(first.PlaceId, Array.Empty<PlaceTileCoordinate>()).Status);
        Assert.Equal(
            PlaceSaveStatus.Overlap,
            data.TryUpdateShape(first.PlaceId, new[] { new PlaceTileCoordinate(4, 4) }).Status);
        Assert.True(first.Contains("Town", 1, 1));
        Assert.False(first.Contains("Town", 4, 4));
    }

    [Fact]
    public void LegacyRectangleStillBlocksANewPaintedShapeOnTheSameMap()
    {
        var data = new WorldPlaceSaveData();
        data.TryCreate("FarmHouse", "浴室", new PlaceTileArea(1, 1, 2, 2), new[] { "bathroom" });

        PlaceSaveResult result = data.TryCreateShape(
            "FarmHouse",
            "农舍",
            "厨房",
            new[] { new PlaceTileCoordinate(2, 2), new PlaceTileCoordinate(3, 2) },
            new[] { "kitchen" });

        Assert.Equal(PlaceSaveStatus.Overlap, result.Status);
        Assert.Single(data.Bindings);
    }

    [Fact]
    public void ResizingALegacyRectangleConvertsItToPaintedTiles()
    {
        var data = new WorldPlaceSaveData();
        data.TryCreate("FarmHouse", "浴室", new PlaceTileArea(1, 1, 2, 2), new[] { "bathroom" });
        WorldPlaceBinding binding = Assert.Single(data.Bindings);

        PlaceSaveResult result = data.TryUpdateShape(
            binding.PlaceId,
            new[] { new PlaceTileCoordinate(1, 1), new PlaceTileCoordinate(3, 3) });

        Assert.Equal(PlaceSaveStatus.Saved, result.Status);
        Assert.Empty(binding.Areas);
        Assert.Equal(2, binding.Tiles.Count);
        Assert.Equal("bathroom", Assert.Single(binding.KnowledgeEntryIds));
    }
    [Fact]
    public void MissingOrUnknownPlaceColorsFallBackToTheDefaultPaletteColor()
    {
        WorldPlaceBinding legacy = new() { ColorId = "" };
        legacy.Normalize();
        WorldPlaceBinding unknown = new() { ColorId = "not-a-color" };
        unknown.Normalize();

        Assert.Equal(WorldPlaceColors.DefaultId, legacy.ColorId);
        Assert.Equal(WorldPlaceColors.DefaultId, unknown.ColorId);
        Assert.Equal(
            WorldPlaceColors.DefaultId,
            WorldPlaceColors.Normalize("  "));
    }

    [Fact]
    public void CreatingAndUpdatingAPlacePersistsThePlayersSelectedColor()
    {
        var data = new WorldPlaceSaveData();
        PlaceSaveResult created = data.TryCreateShape(
            "FarmHouse",
            "Farmhouse",
            "Bathroom",
            new[] { new PlaceTileCoordinate(1, 1) },
            new[] { "bathroom" },
            colorId: WorldPlaceColors.Blue);
        WorldPlaceBinding binding = Assert.Single(data.Bindings);

        Assert.Equal(PlaceSaveStatus.Saved, created.Status);
        Assert.Equal(WorldPlaceColors.Blue, binding.ColorId);
        PlaceSaveResult nameOnly = data.TryUpdate(
            binding.PlaceId,
            "Bathroom",
            new[] { "bathroom" },
            locationDisplayName: null);
        Assert.Equal(PlaceSaveStatus.Saved, nameOnly.Status);
        Assert.Equal(WorldPlaceColors.Blue, binding.ColorId);

        PlaceSaveResult updated = data.TryUpdate(
            binding.PlaceId,
            "Bathroom",
            new[] { "bathroom" },
            colorId: WorldPlaceColors.Rose);

        Assert.Equal(PlaceSaveStatus.Saved, updated.Status);
        Assert.Equal(WorldPlaceColors.Rose, binding.ColorId);
    }

    [Fact]
    public void PlaceColorRoundTripsThroughSaveJson()
    {
        var data = new WorldPlaceSaveData();
        data.TryCreateShape(
            "Town",
            "Town",
            "Square",
            new[] { new PlaceTileCoordinate(2, 2) },
            new[] { "square" },
            colorId: WorldPlaceColors.Violet);

        string json = WorldTravelJson.Serialize(data);
        WorldPlaceSaveData copy = WorldTravelJson.Deserialize<WorldPlaceSaveData>(json)!;
        copy.Normalize();

        Assert.Equal(WorldPlaceColors.Violet, Assert.Single(copy.Bindings).ColorId);
    }
    [Fact]
    public void VersionTwoPlaceSaveWithoutColorLoadsWithTheDefaultColor()
    {
        const string json = "{\"SchemaVersion\":2,\"Bindings\":[{\"PlaceId\":\"place-1\",\"DisplayName\":\"Cabin\",\"LocationUniqueName\":\"Town\",\"Tiles\":[{\"X\":2,\"Y\":3}],\"KnowledgeEntryIds\":[\"k1\"]}]}";

        WorldPlaceSaveData copy = WorldTravelJson.Deserialize<WorldPlaceSaveData>(json)!;
        copy.Normalize();

        Assert.Equal(3, copy.SchemaVersion);
        Assert.Equal(WorldPlaceColors.DefaultId, Assert.Single(copy.Bindings).ColorId);
    }
}
