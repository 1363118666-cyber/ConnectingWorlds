using System;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldMap;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldMap;

public sealed class WorldMapEditorTests
{
    [Fact]
    public void Palette_HasTwentyFourStableUniqueIds()
    {
        Assert.Equal(24, WorldMapPalette.All.Count);
        Assert.Equal(24, WorldMapPalette.All.Select(color => color.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal("bead-01", WorldMapPalette.All[0].Id);
        Assert.Equal("bead-24", WorldMapPalette.All[^1].Id);
    }

    [Fact]
    public void CreatePlace_RejectsWhitespaceAndTheTwentyFifthPlace()
    {
        WorldMapDocument map = WorldMapDocument.CreateEmpty();
        Assert.False(map.TryCreatePlace("   ", "bead-01", () => "place-empty", out _, out WorldMapPlaceError empty));
        Assert.Equal(WorldMapPlaceError.InvalidName, empty);

        for (int index = 0; index < 24; index++)
        {
            string color = $"bead-{index + 1:00}";
            Assert.True(map.TryCreatePlace($"Place {index}", color,
                () => $"place-{index}", out _, out _));
        }

        Assert.False(map.TryCreatePlace("Too many", "bead-01", () => "place-overflow", out _, out WorldMapPlaceError limit));
        Assert.Equal(WorldMapPlaceError.PlaceLimit, limit);
    }
    [Fact]
    public void CreatePlace_RejectsDuplicateColorNameAndId()
    {
        WorldMapDocument map = WorldMapDocument.CreateEmpty();
        Assert.True(map.TryCreatePlace("Emerald Forest", "bead-01", () => "place-a", out WorldMapPlace? first, out _));
        Assert.NotNull(first);

        Assert.False(map.TryCreatePlace("Other", "bead-01", () => "place-b", out _, out WorldMapPlaceError color));
        Assert.Equal(WorldMapPlaceError.ColorInUse, color);

        Assert.False(map.TryCreatePlace("  emerald FOREST  ", "bead-02", () => "place-c", out _, out WorldMapPlaceError name));
        Assert.Equal(WorldMapPlaceError.DuplicateName, name);

        Assert.False(map.TryCreatePlace("Other", "bead-02", () => "place-a", out _, out WorldMapPlaceError id));
        Assert.Equal(WorldMapPlaceError.DuplicatePlaceId, id);
    }

    [Fact]
    public void RenameAndRecolor_PreservePlaceIdentityCellsAndKnowledge()
    {
        WorldMapDocument map = WorldMapDocument.CreateEmpty();
        Assert.True(map.TryCreatePlace("Old Name", "bead-01", () => "place-a", out WorldMapPlace? place, out _));
        place!.KnowledgeId = "world-map.location.place-a";
        new WorldMapEditor(map).Paint(new WorldMapCell(2, 3), place.PlaceId);

        Assert.True(map.TryRenamePlace(place.PlaceId, "New Name", out _));
        Assert.True(map.TryRecolorPlace(place.PlaceId, "bead-03", out _));

        Assert.Equal("New Name", place.DisplayName);
        Assert.Equal("bead-03", place.ColorId);
        Assert.Equal("place-a", place.PlaceId);
        Assert.Equal("world-map.location.place-a", place.KnowledgeId);
        Assert.Equal("place-a", map.GetPlaceId(new WorldMapCell(2, 3)));
    }

    [Fact]
    public void DeletePlace_ClearsOnlyItsCells()
    {
        WorldMapDocument map = WorldMapDocument.CreateEmpty();
        map.TryCreatePlace("A", "bead-01", () => "place-a", out _, out _);
        map.TryCreatePlace("B", "bead-02", () => "place-b", out _, out _);
        var editor = new WorldMapEditor(map);
        editor.Paint(new WorldMapCell(1, 1), "place-a");
        editor.Paint(new WorldMapCell(2, 2), "place-b");

        Assert.True(map.DeletePlace("place-a"));

        Assert.Null(map.GetPlaceId(new WorldMapCell(1, 1)));
        Assert.Equal("place-b", map.GetPlaceId(new WorldMapCell(2, 2)));
        Assert.Single(map.Places);
    }

    [Fact]
    public void PaintEraseAndFill_RewriteStableCellOwnership()
    {
        WorldMapDocument map = WorldMapDocument.CreateEmpty();
        map.TryCreatePlace("A", "bead-01", () => "place-a", out _, out _);
        map.TryCreatePlace("B", "bead-02", () => "place-b", out _, out _);
        var editor = new WorldMapEditor(map);

        editor.Fill(new WorldMapCell(4, 4), "place-a");
        Assert.Equal("place-a", map.GetPlaceId(new WorldMapCell(0, 0)));
        Assert.Equal("place-a", map.GetPlaceId(new WorldMapCell(63, 47)));

        editor.Paint(new WorldMapCell(4, 4), "place-b");
        Assert.Equal("place-b", map.GetPlaceId(new WorldMapCell(4, 4)));

        editor.Erase(new WorldMapCell(4, 4));
        Assert.Null(map.GetPlaceId(new WorldMapCell(4, 4)));
    }

    [Fact]
    public void Stroke_IsOneUndoStepAndRedoRestoresEveryCell()
    {
        WorldMapDocument map = WorldMapDocument.CreateEmpty();
        map.TryCreatePlace("A", "bead-01", () => "place-a", out _, out _);
        var editor = new WorldMapEditor(map);

        editor.BeginStroke();
        editor.Paint(new WorldMapCell(1, 1), "place-a");
        editor.Paint(new WorldMapCell(2, 1), "place-a");
        editor.Paint(new WorldMapCell(3, 1), "place-a");
        editor.EndStroke();

        Assert.True(editor.Undo());
        Assert.Null(map.GetPlaceId(new WorldMapCell(1, 1)));
        Assert.Null(map.GetPlaceId(new WorldMapCell(2, 1)));
        Assert.Null(map.GetPlaceId(new WorldMapCell(3, 1)));
        Assert.False(editor.Undo());

        Assert.True(editor.Redo());
        Assert.Equal("place-a", map.GetPlaceId(new WorldMapCell(1, 1)));
        Assert.Equal("place-a", map.GetPlaceId(new WorldMapCell(2, 1)));
        Assert.Equal("place-a", map.GetPlaceId(new WorldMapCell(3, 1)));
    }

    [Fact]
    public void DeletePlace_ClearsUndoRedoAndDoesNotRestoreOrphanCells()
    {
        WorldMapDocument map = WorldMapDocument.CreateEmpty();
        map.TryCreatePlace("A", "bead-01", () => "place-a", out WorldMapPlace? place, out _);
        var editor = new WorldMapEditor(map);
        editor.BeginStroke();
        editor.Paint(new WorldMapCell(1, 1), place!.PlaceId);
        editor.EndStroke();
        Assert.True(editor.CanUndo);

        Assert.True(editor.DeletePlace(place.PlaceId));

        Assert.False(editor.CanUndo);
        Assert.False(editor.CanRedo);
        Assert.Null(map.GetPlaceId(new WorldMapCell(1, 1)));
        Assert.False(editor.Undo());
        Assert.Null(map.GetPlaceId(new WorldMapCell(1, 1)));
    }
    [Fact]
    public void UndoHistory_IsLimitedToRecentStrokes()
    {
        WorldMapDocument map = WorldMapDocument.CreateEmpty();
        map.TryCreatePlace("A", "bead-01", () => "place-a", out _, out _);
        var editor = new WorldMapEditor(map);

        for (int x = 0; x < 45; x++)
        {
            editor.BeginStroke();
            editor.Paint(new WorldMapCell(x, 0), "place-a");
            editor.EndStroke();
        }

        int undoCount = 0;
        while (editor.Undo())
            undoCount++;

        Assert.Equal(40, undoCount);
        Assert.Equal("place-a", map.GetPlaceId(new WorldMapCell(0, 0)));
        Assert.Null(map.GetPlaceId(new WorldMapCell(44, 0)));
    }
}