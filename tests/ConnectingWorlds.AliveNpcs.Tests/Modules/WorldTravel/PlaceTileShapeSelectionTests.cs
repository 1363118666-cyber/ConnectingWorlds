using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class PlaceTileShapeSelectionTests
{
    [Fact]
    public void AStrokePaintsEveryTileBetweenTwoCursorPositions()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin("Custom_Cabin");

        session.BeginStroke(new PlaceTileCoordinate(1, 3), erase: false);
        session.ContinueStroke(new PlaceTileCoordinate(4, 3));
        session.EndStroke();

        Assert.Equal(
            new[]
            {
                new PlaceTileCoordinate(1, 3),
                new PlaceTileCoordinate(2, 3),
                new PlaceTileCoordinate(3, 3),
                new PlaceTileCoordinate(4, 3)
            },
            session.Tiles.OrderBy(tile => tile.X));
        Assert.Equal("Custom_Cabin", session.LocationUniqueName);
        Assert.False(session.IsEditingExisting);
    }

    [Fact]
    public void PaintingCanJoinSeparateAreasIntoAnyShape()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin("Town");

        session.BeginStroke(new PlaceTileCoordinate(2, 2), erase: false);
        session.EndStroke();
        session.BeginStroke(new PlaceTileCoordinate(6, 5), erase: false);
        session.EndStroke();

        Assert.Equal(2, session.Tiles.Count);
        Assert.Contains(new PlaceTileCoordinate(2, 2), session.Tiles);
        Assert.Contains(new PlaceTileCoordinate(6, 5), session.Tiles);
        Assert.DoesNotContain(new PlaceTileCoordinate(3, 3), session.Tiles);
    }

    [Fact]
    public void ErasingCanShrinkAnExistingShapeWithoutTouchingOtherTiles()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin(
            "FarmHouse",
            new[]
            {
                new PlaceTileCoordinate(1, 1),
                new PlaceTileCoordinate(2, 1),
                new PlaceTileCoordinate(3, 1)
            },
            "place-1");

        session.BeginStroke(new PlaceTileCoordinate(2, 1), erase: true);
        session.EndStroke();

        Assert.True(session.IsEditingExisting);
        Assert.Equal("place-1", session.EditingPlaceId);
        Assert.DoesNotContain(new PlaceTileCoordinate(2, 1), session.Tiles);
        Assert.Contains(new PlaceTileCoordinate(1, 1), session.Tiles);
        Assert.Contains(new PlaceTileCoordinate(3, 1), session.Tiles);
    }

    [Fact]
    public void ErasedTilesCanBePaintedAgainToExpandTheExistingShape()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin("FarmHouse", new[] { new PlaceTileCoordinate(1, 1) }, "place-1");

        session.BeginStroke(new PlaceTileCoordinate(2, 1), erase: false);
        session.ContinueStroke(new PlaceTileCoordinate(3, 1));
        session.EndStroke();

        Assert.Contains(new PlaceTileCoordinate(2, 1), session.Tiles);
        Assert.Contains(new PlaceTileCoordinate(3, 1), session.Tiles);
    }

    [Fact]
    public void DraggingARectangleSelectsTheWholeAreaBeforeSingleTilePaintingContinues()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin("Town");

        session.BeginRectangle(new PlaceTileCoordinate(4, 3), erase: false);
        session.ContinueStroke(new PlaceTileCoordinate(2, 1));

        Assert.True(session.IsRectangleStroke);
        Assert.Equal(new PlaceTileArea(2, 1, 3, 3), session.RectanglePreview);
        Assert.Empty(session.Tiles);

        session.EndStroke();

        Assert.False(session.IsRectangleStroke);
        Assert.Null(session.RectanglePreview);
        Assert.Equal(9, session.TileCount);
        Assert.Contains(new PlaceTileCoordinate(2, 1), session.Tiles);
        Assert.Contains(new PlaceTileCoordinate(4, 3), session.Tiles);

        session.BeginStroke(new PlaceTileCoordinate(6, 2), erase: false);
        session.EndStroke();

        Assert.Equal(10, session.TileCount);
        Assert.Contains(new PlaceTileCoordinate(6, 2), session.Tiles);
    }

    [Fact]
    public void DraggingARectangleWithEraseRemovesOnlyTilesInsideThatRectangle()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin(
            "FarmHouse",
            new[]
            {
                new PlaceTileCoordinate(1, 1),
                new PlaceTileCoordinate(2, 1),
                new PlaceTileCoordinate(3, 1),
                new PlaceTileCoordinate(2, 2),
                new PlaceTileCoordinate(3, 2)
            },
            "place-1");

        session.BeginRectangle(new PlaceTileCoordinate(2, 1), erase: true);
        session.ContinueStroke(new PlaceTileCoordinate(3, 2));
        session.EndStroke();

        Assert.DoesNotContain(new PlaceTileCoordinate(2, 1), session.Tiles);
        Assert.DoesNotContain(new PlaceTileCoordinate(3, 2), session.Tiles);
        Assert.Contains(new PlaceTileCoordinate(1, 1), session.Tiles);
        Assert.Equal(1, session.TileCount);
    }

    [Fact]
    public void CancellingAPendingRectangleDoesNotCommitItsTiles()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin("Town");
        session.BeginRectangle(new PlaceTileCoordinate(1, 1), erase: false);
        session.ContinueStroke(new PlaceTileCoordinate(3, 3));

        session.Finish();

        Assert.False(session.IsActive);
        Assert.False(session.IsRectangleStroke);
        Assert.Null(session.RectanglePreview);
        Assert.Empty(session.Tiles);
    }
    [Fact]
    public void FinishDiscardsThePendingShapeAndEditingIdentity()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin("Farm", new[] { new PlaceTileCoordinate(1, 1) }, "place-1");
        session.BeginStroke(new PlaceTileCoordinate(2, 2), erase: false);

        session.Finish();

        Assert.False(session.IsActive);
        Assert.False(session.IsEditingExisting);
        Assert.Empty(session.Tiles);
        Assert.Equal("", session.EditingPlaceId);
        Assert.Equal("", session.LocationUniqueName);
    }
}
