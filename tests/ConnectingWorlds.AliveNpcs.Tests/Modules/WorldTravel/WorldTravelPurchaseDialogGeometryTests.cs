using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class WorldTravelPurchaseDialogGeometryTests
{
    [Theory]
    [InlineData(640, 360)]
    [InlineData(960, 540)]
    [InlineData(1280, 720)]
    public void PurchaseDialog_AllControlsFitWithoutOverlap(int width, int height)
    {
        WorldTravelRect frame = WorldTravelMenuGeometry.Calculate(width, height).Frame;
        WorldTravelPurchaseDialogLayout dialog = WorldTravelPurchaseDialogGeometry.Calculate(frame);

        AssertInside(dialog.Panel, frame);
        AssertInside(dialog.Destination, dialog.Panel);
        AssertInside(dialog.DateRow, dialog.Panel);
        AssertInside(dialog.TimeRow, dialog.Panel);
        AssertInside(dialog.Companions, dialog.Panel);
        AssertInside(dialog.Price, dialog.Panel);
        AssertInside(dialog.Warning, dialog.Panel);
        AssertInside(dialog.Status, dialog.Panel);
        AssertInside(dialog.CancelButton, dialog.Panel);
        AssertInside(dialog.ConfirmButton, dialog.Panel);

        Assert.True(dialog.Destination.Bottom <= dialog.DateRow.Y);
        Assert.True(dialog.DateRow.Bottom <= dialog.TimeRow.Y);
        Assert.True(dialog.TimeRow.Bottom <= dialog.Companions.Y);
        Assert.True(dialog.Companions.Bottom <= dialog.Price.Y);
        Assert.True(dialog.Price.Bottom <= dialog.Warning.Y);
        Assert.True(dialog.Warning.Bottom <= dialog.Status.Y);
        Assert.True(dialog.Status.Bottom <= dialog.CancelButton.Y);

        AssertStepButtonsInsideRow(dialog.PreviousDayButton, dialog.DateValue, dialog.NextDayButton, dialog.DateRow);
        AssertStepButtonsInsideRow(dialog.PreviousTimeButton, dialog.TimeValue, dialog.NextTimeButton, dialog.TimeRow);
        Assert.False(dialog.CancelButton.IntersectsWith(dialog.ConfirmButton));
        Assert.True(dialog.Warning.Height >= 38);
    }

    private static void AssertStepButtonsInsideRow(
        WorldTravelRect previous,
        WorldTravelRect value,
        WorldTravelRect next,
        WorldTravelRect row)
    {
        AssertInside(previous, row);
        AssertInside(value, row);
        AssertInside(next, row);
        Assert.False(previous.IntersectsWith(value));
        Assert.False(value.IntersectsWith(next));
        Assert.True(previous.Width > 0);
        Assert.True(next.Width > 0);
    }

    private static void AssertInside(WorldTravelRect child, WorldTravelRect parent)
    {
        Assert.True(child.X >= parent.X, $"{child.X} < {parent.X}");
        Assert.True(child.Y >= parent.Y, $"{child.Y} < {parent.Y}");
        Assert.True(child.Right <= parent.Right, $"{child.Right} > {parent.Right}");
        Assert.True(child.Bottom <= parent.Bottom, $"{child.Bottom} > {parent.Bottom}");
        Assert.True(child.Width > 0);
        Assert.True(child.Height > 0);
    }
}