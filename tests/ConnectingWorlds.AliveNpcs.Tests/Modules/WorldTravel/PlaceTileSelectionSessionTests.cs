using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class PlaceTileSelectionSessionTests
{
    [Fact]
    public void ClickingTwoTilesCreatesAnInclusiveNormalizedRectangle()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin("Custom_Cabin");

        Assert.True(session.TryClick(new PlaceTileCoordinate(8, 6), out PlaceTileArea? first));
        Assert.Null(first);
        Assert.True(session.TryClick(new PlaceTileCoordinate(3, 2), out PlaceTileArea? second));

        Assert.NotNull(second);
        Assert.Equal(new PlaceTileArea(3, 2, 6, 5), second);
        Assert.False(session.HasAnchor);
        Assert.Equal("Custom_Cabin", session.LocationUniqueName);
    }

    [Fact]
    public void CollapsedCornersProduceAOneTileAreaAndTwoClicksNeverCreateAFilledArea()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin("Custom_Cabin");
        Assert.True(session.TryClick(new PlaceTileCoordinate(4, 4), out PlaceTileArea? first));
        session.Hover(new PlaceTileCoordinate(4, 4));
        Assert.Null(first);
        Assert.Equal(new PlaceTileArea(4, 4, 1, 1), session.Preview);
        Assert.True(session.TryClick(new PlaceTileCoordinate(4, 4), out PlaceTileArea? second));
        Assert.Equal(new PlaceTileArea(4, 4, 1, 1), second);
    }

    [Fact]
    public void ASecondClickOnTheSameCornerIsInclusiveAndMovesToTheOppositeTile()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin("Custom_Cabin");
        session.TryClick(new PlaceTileCoordinate(2, 2), out _);
        session.TryClick(new PlaceTileCoordinate(2, 2), out PlaceTileArea? area);
        Assert.Equal(new PlaceTileArea(2, 2, 1, 1), area);
    }
    [Fact]
    public void PreviewUsesTheCurrentAnchorAndHoverTile()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin("Town");
        session.TryClick(new PlaceTileCoordinate(5, 5), out _);
        session.Hover(new PlaceTileCoordinate(7, 3));

        Assert.Equal(new PlaceTileArea(5, 3, 3, 3), session.Preview);
    }

    [Fact]
    public void FinishDiscardsThePendingSelection()
    {
        var session = new PlaceTileSelectionSession();
        session.Begin("Farm");
        session.TryClick(new PlaceTileCoordinate(1, 1), out _);

        session.Finish();

        Assert.False(session.IsActive);
        Assert.False(session.HasAnchor);
        Assert.Null(session.Preview);
        Assert.Equal("", session.LocationUniqueName);
    }
}