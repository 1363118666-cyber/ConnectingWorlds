using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class WorldPlaceDialogGeometryTests
{
    [Theory]
    [InlineData(640, 360)]
    [InlineData(960, 540)]
    [InlineData(1280, 720)]
    public void Layout_StaysInsideFrameAndDoesNotOverlapButtons(int width, int height)
    {
        WorldTravelRect frame = WorldTravelMenuGeometry.Calculate(width, height).Frame;
        WorldPlaceDialogLayout dialog = WorldPlaceDialogGeometry.Calculate(frame);

        Assert.True(dialog.Panel.X >= frame.X && dialog.Panel.Right <= frame.Right);
        Assert.True(dialog.Panel.Y >= frame.Y && dialog.Panel.Bottom <= frame.Bottom);
        Assert.True(dialog.NameInput.X >= dialog.Panel.X && dialog.NameInput.Right <= dialog.Panel.Right);
        Assert.True(dialog.KnowledgeList.X >= dialog.Panel.X && dialog.KnowledgeList.Right <= dialog.Panel.Right);
        Assert.True(dialog.SelectedSummary.Bottom <= dialog.KnowledgeList.Y);
        Assert.True(dialog.SelectedSummary.Bottom <= dialog.CategorySelector.Y);
        Assert.True(dialog.CategorySelector.X >= dialog.Panel.X);
        Assert.True(dialog.CategorySelector.Right <= dialog.Panel.Right);
        Assert.True(dialog.ColorSelector.X >= dialog.Panel.X);
        Assert.True(dialog.ColorSelector.Right <= dialog.Panel.Right);
        Assert.True(dialog.CategorySelector.Bottom <= dialog.KnowledgeList.Y);
        Assert.True(dialog.KnowledgeList.Bottom <= dialog.Status.Y);
        Assert.True(dialog.SelectedSummary.Bottom <= dialog.Status.Y);
        Assert.False(dialog.CancelButton.IntersectsWith(dialog.SaveButton));
        Assert.False(dialog.AdjustButton.IntersectsWith(dialog.DeleteButton));
        Assert.False(dialog.AdjustButton.IntersectsWith(dialog.CancelButton));
        Assert.False(dialog.DeleteButton.IntersectsWith(dialog.CancelButton));
        Assert.True(dialog.DeleteButton.X >= dialog.Panel.X);
        Assert.True(dialog.DeleteButton.Right <= dialog.Panel.Right);
        Assert.True(dialog.AdjustButton.X >= dialog.Panel.X);
        Assert.True(dialog.AdjustButton.Right <= dialog.Panel.Right);
        Assert.False(dialog.Status.IntersectsWith(dialog.CancelButton));
        Assert.False(dialog.Status.IntersectsWith(dialog.SaveButton));
        Assert.True(dialog.VisibleRows >= 1);

        for (int index = 0; index < dialog.VisibleRows; index++)
        {
            WorldTravelRect row = WorldPlaceDialogGeometry.Row(dialog.KnowledgeList, index);
            Assert.True(row.Right <= dialog.KnowledgeList.Right);
            Assert.True(row.Bottom <= dialog.KnowledgeList.Bottom);
        }
    }
    [Theory]
    [InlineData(640, 360)]
    [InlineData(960, 540)]
    [InlineData(1280, 720)]
    public void ColorSwatchesFitWithoutOverlapping(int width, int height)
    {
        WorldTravelRect frame = WorldTravelMenuGeometry.Calculate(width, height).Frame;
        WorldPlaceDialogLayout dialog = WorldPlaceDialogGeometry.Calculate(frame);
        var swatches = new System.Collections.Generic.List<WorldTravelRect>();

        for (int index = 0; index < WorldPlaceColors.All.Count; index++)
        {
            WorldTravelRect swatch = WorldPlaceDialogGeometry.ColorSwatch(
                dialog.ColorSelector,
                index,
                WorldPlaceColors.All.Count);
            Assert.True(swatch.X >= dialog.ColorSelector.X);
            Assert.True(swatch.Right <= dialog.ColorSelector.Right);
            Assert.True(swatch.Y >= dialog.ColorSelector.Y);
            Assert.True(swatch.Bottom <= dialog.ColorSelector.Bottom);
            foreach (WorldTravelRect previous in swatches)
                Assert.False(swatch.IntersectsWith(previous));
            swatches.Add(swatch);
        }
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(960, 540)]
    [InlineData(1280, 720)]
    public void CategoryDropdownStaysInsideThePanelAboveTheButtons(int width, int height)
    {
        WorldTravelRect frame = WorldTravelMenuGeometry.Calculate(width, height).Frame;
        WorldPlaceDialogLayout dialog = WorldPlaceDialogGeometry.Calculate(frame);
        WorldTravelRect dropdown = WorldPlaceDialogGeometry.CategoryDropdown(dialog, optionCount: 7);

        Assert.True(dropdown.X >= dialog.Panel.X);
        Assert.True(dropdown.Right <= dialog.Panel.Right);
        Assert.True(dropdown.Y >= dialog.CategorySelector.Bottom);
        Assert.True(dropdown.Bottom <= dialog.Status.Y);
        Assert.True(dropdown.Bottom <= dialog.CancelButton.Y);
        Assert.True(WorldPlaceDialogGeometry.CategoryDropdownRows(dialog) >= 1);
    }
}
