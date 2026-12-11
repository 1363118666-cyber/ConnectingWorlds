using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelSessionRulesTests
{
    private static TravelDestination Destination() => new()
    {
        DestinationId = "dest-1",
        DisplayName = "Desert",
        LocationUniqueName = "Desert",
        TileX = 20,
        TileY = 15,
        TicketPrice = 1000,
        IsConfirmed = true
    };

    private static TravelOrder Order() => new()
    {
        OrderId = "order-1",
        DestinationId = "dest-1",
        DepartureDay = 10,
        DepartureTime = 1000,
        PricePaid = 1000,
        Status = TravelOrderStatus.Scheduled,
        CompanionNpcNames = new List<string> { "Abigail", "Sebastian" }
    };

    [Fact]
    public void Begin_MarksOrderActiveAndCreatesSession()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };

        Assert.True(TravelSessionRules.TryBegin(
            state, state.Orders[0], Destination(), 10, 1005, out TravelSession? session, out _));

        Assert.Equal(TravelOrderStatus.Active, state.Orders[0].Status);
        Assert.Same(state.ActiveSession, session);
        Assert.Equal("order-1", session!.OrderId);
        Assert.Equal("Desert", session!.LocationUniqueName);
        Assert.Equal(new[] { "Abigail", "Sebastian" }, session!.CompanionNpcNames);
    }

    [Fact]
    public void Begin_RejectsAnotherActiveSessionAndCompletedOrder()
    {
        var state = new WorldTravelSaveData
        {
            Orders = new List<TravelOrder> { Order() },
            ActiveSession = new TravelSession
            {
                IsActive = true,
                OrderId = "other",
                DestinationId = "dest-1",
                LocationUniqueName = "Desert"
            }
        };

        Assert.False(TravelSessionRules.TryBegin(
            state, state.Orders[0], Destination(), 10, 1005, out _, out TravelSessionError active));
        Assert.Equal(TravelSessionError.AnotherTripActive, active);

        state.ActiveSession = null;
        state.Orders[0].Status = TravelOrderStatus.Completed;
        Assert.False(TravelSessionRules.TryBegin(
            state, state.Orders[0], Destination(), 10, 1005, out _, out TravelSessionError status));
        Assert.Equal(TravelSessionError.OrderNotReady, status);
    }

    [Fact]
    public void Complete_ClosesSessionAndMarksOrderCompleted()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        Assert.True(TravelSessionRules.TryBegin(
            state, state.Orders[0], Destination(), 10, 1005, out _, out _));

        Assert.True(TravelSessionRules.TryComplete(state, "order-1", out _));

        Assert.Null(state.ActiveSession);
        Assert.Equal(TravelOrderStatus.Completed, state.Orders[0].Status);
        Assert.NotNull(state.Orders[0].CompletedUtc);
    }

    [Fact]
    public void Rollback_RestoresScheduledOrderAndClearsSession()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        Assert.True(TravelSessionRules.TryBegin(
            state, state.Orders[0], Destination(), 10, 1005, out _, out _));

        TravelSessionRules.Rollback(state, "order-1");

        Assert.Null(state.ActiveSession);
        Assert.Equal(TravelOrderStatus.Scheduled, state.Orders[0].Status);
    }

    [Fact]
    public void Rollback_RestoresWaitingStatusWhenRequested()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        state.Orders[0].Status = TravelOrderStatus.WaitingForDeparture;
        Assert.True(TravelSessionRules.TryBegin(
            state, state.Orders[0], Destination(), 10, 1005, out _, out _));

        TravelSessionRules.Rollback(
            state,
            "order-1",
            TravelOrderStatus.WaitingForDeparture);

        Assert.Null(state.ActiveSession);
        Assert.Equal(TravelOrderStatus.WaitingForDeparture, state.Orders[0].Status);
    }
}