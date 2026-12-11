using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelTransitionServiceTests
{
    private sealed class FakeWorld : ITravelWorldPort
    {
        public bool CanWarp { get; set; } = true;
        public bool WarpSucceeds { get; set; } = true;
        public bool WarpHomeSucceeds { get; set; } = true;
        public int WarpCalls { get; private set; }
        public int WarpHomeCalls { get; private set; }

        public bool CanWarpTo(TravelDestination destination, out string error)
        {
            error = "";
            return CanWarp;
        }

        public bool IsPlayerAt(TravelDestination destination) => true;

        public bool WarpPlayer(TravelDestination destination, out string error)
        {
            error = "";
            WarpCalls++;
            return WarpSucceeds;
        }

        public bool WarpPlayerHome(out string error)
        {
            error = "";
            WarpHomeCalls++;
            return WarpHomeSucceeds;
        }
    }

    private sealed class FakeCompanions : ITravelCompanionPort
    {
        public bool Available { get; set; } = true;
        public bool AttachSucceeds { get; set; } = true;
        public int AttachCalls { get; private set; }
        public int DetachCalls { get; private set; }

        public bool AreAvailable(IReadOnlyList<string> names, out string error)
        {
            error = "";
            return Available;
        }

        public bool Attach(IReadOnlyList<string> names, out string error)
        {
            error = "";
            AttachCalls++;
            return AttachSucceeds;
        }

        public void DetachAndRestore(IReadOnlyList<string> names)
        {
            DetachCalls++;
        }
    }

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
        DestinationNameSnapshot = "Desert",
        DepartureDay = 10,
        DepartureTime = 1000,
        PricePaid = 1000,
        Status = TravelOrderStatus.Scheduled,
        CompanionNpcNames = new List<string> { "Abigail", "Sebastian" }
    };

    [Fact]
    public void Depart_Success_MarksActiveAndPersists()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        var world = new FakeWorld();
        var companions = new FakeCompanions();
        bool persisted = false;

        Assert.True(TravelTransitionService.TryDepart(
            state, state.Orders[0], Destination(), 10, 1005, world, companions,
            _ => { persisted = true; return true; }, out _));

        Assert.Equal(TravelOrderStatus.Active, state.Orders[0].Status);
        Assert.NotNull(state.ActiveSession);
        Assert.True(state.ActiveSession!.IsActive);
        Assert.Equal(1, world.WarpCalls);
        Assert.Equal(1, companions.AttachCalls);
        Assert.True(persisted);
    }

    [Fact]
    public void Depart_WarpFailure_RollsBackAndRestoresCompanions()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        var world = new FakeWorld { WarpSucceeds = false };
        var companions = new FakeCompanions();

        Assert.False(TravelTransitionService.TryDepart(
            state, state.Orders[0], Destination(), 10, 1005, world, companions,
            _ => true, out _));

        Assert.Equal(TravelOrderStatus.Scheduled, state.Orders[0].Status);
        Assert.Null(state.ActiveSession);
        Assert.Equal(1, companions.DetachCalls);
    }

    [Fact]
    public void Depart_PersistenceFailure_WarpsHomeAndRollsBack()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        var world = new FakeWorld();
        var companions = new FakeCompanions();

        Assert.False(TravelTransitionService.TryDepart(
            state, state.Orders[0], Destination(), 10, 1005, world, companions,
            _ => false, out _));

        Assert.Equal(TravelOrderStatus.Scheduled, state.Orders[0].Status);
        Assert.Null(state.ActiveSession);
        Assert.Equal(1, world.WarpHomeCalls);
        Assert.Equal(1, companions.DetachCalls);
    }

    [Fact]
    public void Depart_PersistenceFailureAndHomeWarpFailure_KeepsTripActive()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        var world = new FakeWorld { WarpHomeSucceeds = false };
        var companions = new FakeCompanions();

        Assert.False(TravelTransitionService.TryDepart(
            state, state.Orders[0], Destination(), 10, 1005, world, companions,
            _ => false, out string error));

        Assert.NotEmpty(error);
        Assert.Equal(TravelOrderStatus.Active, state.Orders[0].Status);
        Assert.NotNull(state.ActiveSession);
        Assert.Equal(1, world.WarpHomeCalls);
        Assert.Equal(0, companions.DetachCalls);
    }

    [Fact]
    public void Return_Success_CompletesAndRestoresSchedules()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        var world = new FakeWorld();
        var companions = new FakeCompanions();
        Assert.True(TravelTransitionService.TryDepart(
            state, state.Orders[0], Destination(), 10, 1005, world, companions,
            _ => true, out _));

        Assert.True(TravelTransitionService.TryReturn(
            state, world, companions, _ => true, out _, out TravelReturnOutcome outcome));

        Assert.Equal(TravelReturnOutcome.Success, outcome);
        Assert.Equal(TravelOrderStatus.Completed, state.Orders[0].Status);
        Assert.Null(state.ActiveSession);
        Assert.Equal(1, world.WarpHomeCalls);
        Assert.Equal(1, companions.DetachCalls);
    }

    [Fact]
    public void Return_HomeWarpFailure_LeavesReturnPendingWithoutDetachingCompanions()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        var world = new FakeWorld();
        var companions = new FakeCompanions();
        Assert.True(TravelTransitionService.TryDepart(
            state, state.Orders[0], Destination(), 10, 1005, world, companions,
            _ => true, out _));

        world.WarpHomeSucceeds = false;
        int persistCalls = 0;
        Assert.False(TravelTransitionService.TryReturn(
            state,
            world,
            companions,
            _ =>
            {
                persistCalls++;
                return true;
            },
            out string error,
            out TravelReturnOutcome outcome));

        Assert.Equal(TravelReturnOutcome.WarpFailed, outcome);
        Assert.NotEmpty(error);
        Assert.Equal(TravelOrderStatus.ReturnPending, state.Orders[0].Status);
        Assert.NotNull(state.ActiveSession);
        Assert.True(state.ActiveSession!.ReturnPending);
        Assert.Equal(1, persistCalls);
        Assert.Equal(0, companions.DetachCalls);
    }

    [Fact]
    public void Return_FirstPersistenceFailure_KeepsActiveAndDoesNotWarp()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        var world = new FakeWorld();
        var companions = new FakeCompanions();
        Assert.True(TravelTransitionService.TryDepart(
            state, state.Orders[0], Destination(), 10, 1005, world, companions,
            _ => true, out _));

        Assert.False(TravelTransitionService.TryReturn(
            state, world, companions, _ => false, out string error, out TravelReturnOutcome outcome));

        Assert.Equal(TravelReturnOutcome.RequestPersistenceFailed, outcome);
        Assert.NotEmpty(error);
        Assert.Equal(TravelOrderStatus.Active, state.Orders[0].Status);
        Assert.NotNull(state.ActiveSession);
        Assert.False(state.ActiveSession!.ReturnPending);
        Assert.Equal(0, world.WarpHomeCalls);
        Assert.Equal(0, companions.DetachCalls);
    }

    [Fact]
    public void Return_FinalPersistenceFailure_LeavesReturnPendingForRetry()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        var world = new FakeWorld();
        var companions = new FakeCompanions();
        Assert.True(TravelTransitionService.TryDepart(
            state, state.Orders[0], Destination(), 10, 1005, world, companions,
            _ => true, out _));

        int persistCalls = 0;
        Assert.False(TravelTransitionService.TryReturn(
            state,
            world,
            companions,
            _ => ++persistCalls == 1,
            out string error,
            out TravelReturnOutcome outcome));

        Assert.Equal(TravelReturnOutcome.FinalPersistenceFailed, outcome);
        Assert.NotEmpty(error);
        Assert.Equal(2, persistCalls);
        Assert.Equal(TravelOrderStatus.ReturnPending, state.Orders[0].Status);
        Assert.NotNull(state.ActiveSession);
        Assert.True(state.ActiveSession!.ReturnPending);
        Assert.Equal(1, world.WarpHomeCalls);
        Assert.Equal(1, companions.DetachCalls);
    }
    [Fact]
    public void Return_Success_InvokesPostCommitMemoryCallback()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        var world = new FakeWorld();
        var companions = new FakeCompanions();
        Assert.True(TravelTransitionService.TryDepart(
            state, state.Orders[0], Destination(), 10, 1005, world, companions,
            _ => true, out _));
        TravelOrder? returnedOrder = null;

        Assert.True(TravelTransitionService.TryReturn(
            state,
            world,
            companions,
            _ => true,
            out _,
            out TravelReturnOutcome outcome,
            order => returnedOrder = order,
            completedDay: 12));

        Assert.Equal(TravelReturnOutcome.Success, outcome);
        Assert.Same(state.Orders[0], returnedOrder);
        Assert.Equal(TravelOrderStatus.Completed, returnedOrder!.Status);
        Assert.Equal(12, returnedOrder.CompletedTotalDay);
    }

    [Fact]
    public void Return_FinalPersistenceFailure_DoesNotInvokePostCommitCallback()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        var world = new FakeWorld();
        var companions = new FakeCompanions();
        Assert.True(TravelTransitionService.TryDepart(
            state, state.Orders[0], Destination(), 10, 1005, world, companions,
            _ => true, out _));
        int persistCalls = 0;
        int callbackCalls = 0;

        Assert.False(TravelTransitionService.TryReturn(
            state,
            world,
            companions,
            _ => ++persistCalls == 1,
            out _,
            out TravelReturnOutcome outcome,
            _ => callbackCalls++));

        Assert.Equal(TravelReturnOutcome.FinalPersistenceFailed, outcome);
        Assert.Equal(0, callbackCalls);
    }
}