using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelRulesTests
{
    [Fact]
    public void NormalizeCompanions_TrimsDeduplicatesAndCapsAtTwo()
    {
        IReadOnlyList<string> names = TravelRules.NormalizeCompanions(
            new[] { " Abigail ", "Sebastian", "abigail", "  ", "Leah" });

        Assert.Equal(new[] { "Abigail", "Sebastian" }, names);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1000, true)]
    [InlineData(1_000_000, true)]
    [InlineData(-1, false)]
    [InlineData(1_000_001, false)]
    public void IsValidPrice_UsesDocumentedRange(int price, bool expected)
    {
        Assert.Equal(expected, TravelRules.IsValidPrice(price));
    }

    [Theory]
    [InlineData(600, true)]
    [InlineData(1200, true)]
    [InlineData(1159, true)]
    [InlineData(1260, false)]
    [InlineData(559, false)]
    [InlineData(1201, false)]
    public void IsValidDepartureTime_UsesGameClockRange(int time, bool expected)
    {
        Assert.Equal(expected, TravelRules.IsValidDepartureTime(time));
    }

    [Fact]
    public void IncompleteStatuses_AreOnlyScheduledWaitingAndActive()
    {
        Assert.True(TravelRules.IsIncomplete(TravelOrderStatus.Scheduled));
        Assert.True(TravelRules.IsIncomplete(TravelOrderStatus.WaitingForDeparture));
        Assert.True(TravelRules.IsIncomplete(TravelOrderStatus.Active));
        Assert.False(TravelRules.IsIncomplete(TravelOrderStatus.Completed));
        Assert.False(TravelRules.IsIncomplete(TravelOrderStatus.CancelledRefunded));
        Assert.False(TravelRules.IsIncomplete(TravelOrderStatus.NoShow));
        Assert.False(TravelRules.IsIncomplete(TravelOrderStatus.InvalidCancelled));
    }

    [Fact]
    public void FindConflict_RejectsSameDateAndTimeAndFourthIncompleteTicket()
    {
        var orders = new List<TravelOrder>();
        for (int index = 0; index < 3; index++)
        {
            orders.Add(new TravelOrder
            {
                OrderId = $"order-{index}",
                DepartureDay = 100 + index,
                DepartureTime = 1000,
                Status = TravelOrderStatus.Scheduled
            });
        }

        Assert.True(TravelRules.TryFindConflict(orders, 100, 1000, out TravelOrderConflict conflict));
        Assert.Equal(TravelOrderConflict.DuplicateDeparture, conflict);

        Assert.True(TravelRules.TryFindConflict(orders, 200, 1000, out conflict));
        Assert.Equal(TravelOrderConflict.TooManyIncomplete, conflict);

        orders[0].Status = TravelOrderStatus.Completed;
        Assert.False(TravelRules.TryFindConflict(orders, 100, 1000, out _));
    }
}