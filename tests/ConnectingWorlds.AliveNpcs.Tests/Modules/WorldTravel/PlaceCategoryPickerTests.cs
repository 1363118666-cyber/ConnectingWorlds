using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class PlaceCategoryPickerTests
{
    [Fact]
    public void OpeningThePickerShowsTheListAndChoosingARowClosesIt()
    {
        var picker = new PlaceCategoryPicker();
        picker.Initialize(categoryCount: 5);

        picker.Toggle(categoryCount: 5, visibleRows: 4);
        Assert.True(picker.IsOpen);
        Assert.Equal(0, picker.SelectedIndex);

        Assert.True(picker.Select(index: 2, categoryCount: 5));
        Assert.Equal(2, picker.SelectedIndex);
        Assert.False(picker.IsOpen);
    }

    [Fact]
    public void ScrollingClampsAndReopeningKeepsTheChosenRowVisible()
    {
        var picker = new PlaceCategoryPicker();
        picker.Initialize(categoryCount: 6);
        picker.Toggle(categoryCount: 6, visibleRows: 3);

        picker.Scroll(delta: 20, categoryCount: 6, visibleRows: 3);
        Assert.Equal(3, picker.ScrollOffset);

        picker.Select(index: 5, categoryCount: 6);
        picker.Toggle(categoryCount: 6, visibleRows: 3);

        Assert.True(picker.IsOpen);
        Assert.Equal(3, picker.ScrollOffset);
    }

    [Fact]
    public void InvalidSelectionDoesNotCloseTheListOrChangeTheSelectedCategory()
    {
        var picker = new PlaceCategoryPicker();
        picker.Initialize(categoryCount: 3);
        picker.Toggle(categoryCount: 3, visibleRows: 3);

        Assert.False(picker.Select(index: 9, categoryCount: 3));
        Assert.True(picker.IsOpen);
        Assert.Equal(0, picker.SelectedIndex);
    }
}