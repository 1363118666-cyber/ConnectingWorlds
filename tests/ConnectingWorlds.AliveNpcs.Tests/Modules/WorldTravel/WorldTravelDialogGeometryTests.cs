using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class WorldTravelDialogGeometryTests
{
    [Theory]
    [InlineData(640, 360)]
    [InlineData(960, 540)]
    [InlineData(1280, 720)]
    public void RenameDialog_FitsAndKeepsStatusClearOfButtons(int width, int height)
    {
        WorldTravelRect frame = WorldTravelMenuGeometry.Calculate(width, height).Frame;
        WorldTravelDialogLayout dialog = WorldTravelDialogGeometry.Rename(frame);

        Assert.True(dialog.Panel.X >= frame.X && dialog.Panel.Right <= frame.Right);
        Assert.True(dialog.Panel.Y >= frame.Y && dialog.Panel.Bottom <= frame.Bottom);
        Assert.True(dialog.Input.X >= dialog.Panel.X && dialog.Input.Right <= dialog.Panel.Right);
        Assert.True(dialog.Input.Bottom <= dialog.CancelButton.Y);
        Assert.False(dialog.CancelButton.IntersectsWith(dialog.SaveButton));
        Assert.False(dialog.Status.IntersectsWith(dialog.CancelButton));
        Assert.False(dialog.Status.IntersectsWith(dialog.SaveButton));
        Assert.True(dialog.CancelButton.Right <= dialog.Panel.Right);
        Assert.True(dialog.SaveButton.Right <= dialog.Panel.Right);
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(960, 540)]
    [InlineData(1280, 720)]
    public void KnowledgeDialog_RowsAndButtonsStayInsidePanel(int width, int height)
    {
        WorldTravelRect frame = WorldTravelMenuGeometry.Calculate(width, height).Frame;
        WorldTravelDialogLayout dialog = WorldTravelDialogGeometry.Knowledge(frame);

        Assert.True(dialog.Panel.X >= frame.X && dialog.Panel.Right <= frame.Right);
        Assert.True(dialog.Panel.Y >= frame.Y && dialog.Panel.Bottom <= frame.Bottom);
        Assert.True(dialog.List.X >= dialog.Panel.X && dialog.List.Right <= dialog.Panel.Right);
        Assert.True(dialog.List.Bottom <= dialog.CancelButton.Y);
        Assert.False(dialog.Status.IntersectsWith(dialog.CancelButton));
        Assert.True(dialog.VisibleRows >= 1);

        for (int index = 0; index < dialog.VisibleRows; index++)
        {
            WorldTravelRect row = WorldTravelDialogGeometry.Row(dialog.List, index);
            Assert.True(row.Right <= dialog.List.Right);
            Assert.True(row.Bottom <= dialog.List.Bottom);
        }
    }
}