using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelActivationRulesTests
{
    private static TravelOrder Order(string id, int day, int time, TravelOrderStatus status) => new()
    {
        OrderId = id,
        DestinationId = "dest-1",
        DepartureDay = day,
        DepartureTime = time,
        PricePaid = 1000,
        Status = status
    };

    [Fact]
    public void FindDueScheduledOrder_ReturnsEarliestDueTicket()
    {
        var state = new WorldTravelSaveData
        {
            Orders = new List<TravelOrder>
            {
                Order("later", 12, 1000, TravelOrderStatus.Scheduled),
                Order("due-late", 10, 1100, TravelOrderStatus.Scheduled),
                Order("due-early", 10, 1000, TravelOrderStatus.Scheduled)
            }
        };

        TravelOrder? result = TravelActivationRules.FindDueScheduledOrder(state, 10, 1200);

        Assert.NotNull(result);
        Assert.Equal("due-early", result!.OrderId);
    }

    [Fact]
    public void FindDueScheduledOrder_ReturnsNullBeforeDepartureTime()
    {
        var state = new WorldTravelSaveData
        {
            Orders = new List<TravelOrder>
            {
                Order("future", 10, 1100, TravelOrderStatus.Scheduled)
            }
        };

        Assert.Null(TravelActivationRules.FindDueScheduledOrder(state, 10, 1059));
    }

    [Fact]
    public void FindDueScheduledOrder_ReturnsNullWhenAnotherTicketIsWaiting()
    {
        var state = new WorldTravelSaveData
        {
            Orders = new List<TravelOrder>
            {
                Order("waiting", 10, 900, TravelOrderStatus.WaitingForDeparture),
                Order("due", 10, 1000, TravelOrderStatus.Scheduled)
            }
        };

        Assert.Null(TravelActivationRules.FindDueScheduledOrder(state, 10, 1200));
    }

    [Fact]
    public void FindDueScheduledOrder_DoesNotActivatePreviousDayTicket()
    {
        var state = new WorldTravelSaveData
        {
            Orders = new List<TravelOrder>
            {
                Order("yesterday", 9, 1000, TravelOrderStatus.Scheduled)
            }
        };

        Assert.Null(TravelActivationRules.FindDueScheduledOrder(state, 10, 1200));
        Assert.True(TravelActivationRules.IsExpiredScheduled(state.Orders[0], 10));
    }

    [Fact]
    public void IsExpiredWaiting_OnlyWhenWaitingPastItsDepartureDay()
    {
        TravelOrder waiting = Order("waiting", 9, 1000, TravelOrderStatus.WaitingForDeparture);
        TravelOrder today = Order("today", 10, 1000, TravelOrderStatus.WaitingForDeparture);

        Assert.True(TravelActivationRules.IsExpiredWaiting(waiting, 10));
        Assert.False(TravelActivationRules.IsExpiredWaiting(today, 10));
        Assert.False(TravelActivationRules.IsExpiredWaiting(waiting, 9));
    }

    [Fact]
    public void RescheduleToNextDay_MovesTicketAndIncrementsCount()
    {
        TravelOrder order = Order("due", 10, 1000, TravelOrderStatus.Scheduled);

        TravelActivationRules.RescheduleToNextDay(order, 10);

        Assert.Equal(11, order.DepartureDay);
        Assert.Equal(1, order.RescheduleCount);
    }

    [Fact]
    public void FindDueScheduledOrder_ReturnsNullWhenTripIsActive()
    {
        var state = new WorldTravelSaveData
        {
            Orders = new List<TravelOrder>
            {
                Order("due", 10, 1000, TravelOrderStatus.Scheduled)
            },
            ActiveSession = new TravelSession
            {
                IsActive = true,
                OrderId = "active",
                DestinationId = "dest-1",
                LocationUniqueName = "Desert"
            }
        };

        Assert.Null(TravelActivationRules.FindDueScheduledOrder(state, 10, 1200));
    }
}