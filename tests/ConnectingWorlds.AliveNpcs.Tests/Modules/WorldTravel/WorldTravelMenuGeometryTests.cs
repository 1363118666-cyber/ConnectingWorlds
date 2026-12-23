using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class WorldTravelMenuGeometryTests
{
    [Theory]
    [InlineData(640, 360)]
    [InlineData(960, 540)]
    [InlineData(1280, 720)]
    [InlineData(1366, 768)]
    [InlineData(1600, 900)]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    public void Layout_FitsViewportAndKeepsContentAboveBottomBar(int width, int height)
    {
        WorldTravelMenuLayout layout = WorldTravelMenuGeometry.Calculate(width, height);

        Assert.InRange(layout.Frame.X, 0, width);
        Assert.InRange(layout.Frame.Y, 0, height);
        Assert.True(layout.Frame.Right <= width);
        Assert.True(layout.Frame.Bottom <= height);
        Assert.True(layout.LeftList.Bottom <= layout.BottomBar.Y);
        Assert.True(layout.Details.Bottom <= layout.BottomBar.Y);
        Assert.True(layout.Header.Right <= layout.Frame.Right);
        Assert.True(layout.TicketsTab.Right <= layout.Frame.Right);
        Assert.True(layout.PlacesTab.Right <= layout.Frame.Right);
        Assert.False(layout.DestinationsTab.IntersectsWith(layout.TicketsTab));
        Assert.False(layout.TicketsTab.IntersectsWith(layout.PlacesTab));
        Assert.True(layout.Header.Bottom <= layout.DestinationsTab.Y);
        Assert.True(layout.DestinationsTab.Bottom <= layout.LeftList.Y);
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(960, 540)]
    [InlineData(1280, 720)]
    public void BottomBar_ControlsDoNotOverlap(int width, int height)
    {
        WorldTravelMenuLayout layout = WorldTravelMenuGeometry.Calculate(width, height);

        Assert.False(layout.RecordButton.IntersectsWith(layout.BuyButton));
        Assert.False(layout.BuyButton.IntersectsWith(layout.DestinationStatus));
        Assert.False(layout.CancelButton.IntersectsWith(layout.TicketStatus));
        Assert.True(layout.DestinationStatus.Right <= layout.BottomBar.Right);
        Assert.True(layout.TicketStatus.Right <= layout.BottomBar.Right);
        Assert.True(layout.RecordButton.Width > 0);
        Assert.True(layout.DestinationStatus.Width > 0);
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(960, 540)]
    [InlineData(1280, 720)]
    public void DestinationActionsAndSearchStayInsideDetails(int width, int height)
    {
        WorldTravelMenuLayout layout = WorldTravelMenuGeometry.Calculate(width, height);

        Assert.True(layout.RenameButton.Width > 0);
        Assert.True(layout.KnowledgeButton.Height > 0);
        Assert.True(layout.RenameButton.Right <= layout.Details.Right);
        Assert.True(layout.KnowledgeButton.Right <= layout.Details.Right);
        Assert.True(layout.CompanionSearch.Right <= layout.Details.Right);
        Assert.True(layout.CompanionSearch.Bottom <= layout.CompanionList.Y);
        Assert.True(layout.CompanionList.Bottom <= layout.Details.Bottom);
        Assert.False(layout.RenameButton.IntersectsWith(layout.KnowledgeButton));
        int capacity = WorldTravelMenuGeometry.CompanionCapacity(layout.Details, layout.Compact);
        Assert.InRange(capacity, 4, TravelCompanionPaging.PageSize);
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(960, 540)]
    [InlineData(1280, 720)]
    public void CompanionCells_AllFitInsideDetails(int width, int height)
    {
        WorldTravelMenuLayout layout = WorldTravelMenuGeometry.Calculate(width, height);
        int capacity = WorldTravelMenuGeometry.CompanionCapacity(layout.Details, layout.Compact);
        var cells = new List<WorldTravelRect>();

        for (int index = 0; index < capacity; index++)
        {
            WorldTravelRect cell = WorldTravelMenuGeometry.CompanionRect(layout.Details, index, layout.Compact);
            Assert.True(cell.X >= layout.Details.X);
            Assert.True(cell.Y >= layout.Details.Y);
            Assert.True(cell.Right <= layout.Details.Right);
            Assert.True(cell.Bottom <= layout.Details.Bottom, $"cell {index} bottom {cell.Bottom} > {layout.Details.Bottom}");
            Assert.False(cell.IntersectsWith(layout.BottomBar));
            Assert.False(cell.IntersectsWith(layout.CompanionSearch));
            foreach (WorldTravelRect previous in cells)
                Assert.False(cell.IntersectsWith(previous));
            cells.Add(cell);
        }
    }
}