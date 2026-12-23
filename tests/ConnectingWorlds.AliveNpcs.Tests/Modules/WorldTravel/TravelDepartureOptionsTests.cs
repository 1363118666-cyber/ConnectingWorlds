using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelDepartureOptionsTests
{
    [Fact]
    public void DefaultSelection_IsTomorrowAtTen()
    {
        Assert.Equal(101, TravelDepartureOptions.DefaultDay(100));
        Assert.Equal(1000, TravelDepartureOptions.DefaultTime);
    }

    [Fact]
    public void TimeSlots_AreEveryHourFromSixToNoon()
    {
        Assert.Equal(new[] { 600, 700, 800, 900, 1000, 1100, 1200 }, TravelDepartureOptions.TimeSlots);
    }

    [Theory]
    [InlineData(100, 1000, 100, false)]
    [InlineData(101, 600, 100, true)]
    [InlineData(107, 1200, 100, true)]
    [InlineData(108, 1000, 100, false)]
    [InlineData(101, 630, 100, false)]
    [InlineData(101, 1300, 100, false)]
    public void IsAllowed_EnforcesSevenFutureDaysAndHourlyClockRange(
        int departureDay,
        int departureTime,
        int today,
        bool expected)
    {
        Assert.Equal(expected, TravelDepartureOptions.IsAllowed(departureDay, departureTime, today));
    }

    [Theory]
    [InlineData(101, -1, 101)]
    [InlineData(103, -1, 102)]
    [InlineData(103, 1, 104)]
    [InlineData(107, 1, 107)]
    public void StepDay_ClampsToAvailableRange(int selectedDay, int offset, int expected)
    {
        Assert.Equal(expected, TravelDepartureOptions.StepDay(selectedDay, offset, 100));
    }

    [Theory]
    [InlineData(600, -1, 600)]
    [InlineData(1000, -1, 900)]
    [InlineData(1000, 1, 1100)]
    [InlineData(1200, 1, 1200)]
    public void StepTime_ClampsToHourlyClockRange(int selectedTime, int offset, int expected)
    {
        Assert.Equal(expected, TravelDepartureOptions.StepTime(selectedTime, offset));
    }

    [Fact]
    public void Selection_StartsAtDefaultsAndMovesWithinBounds()
    {
        var selection = new TravelDepartureSelection(100);

        selection.PreviousDay();
        selection.PreviousTime();
        Assert.Equal(101, selection.DepartureDay);
        Assert.Equal(900, selection.DepartureTime);

        selection.NextDay();
        selection.NextTime();
        Assert.Equal(102, selection.DepartureDay);
        Assert.Equal(1000, selection.DepartureTime);
    }

    [Fact]
    public void Selection_BecomesInvalidWhenTheCalendarDayAdvances()
    {
        var selection = new TravelDepartureSelection(100);

        Assert.True(selection.IsValidForCurrentDay(100));
        Assert.False(selection.IsValidForCurrentDay(101));
    }
}