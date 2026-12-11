using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelRestoreServiceTests
{
    private sealed class FakeWorld : ITravelWorldPort
    {
        private readonly List<string>? calls;

        public FakeWorld(List<string>? calls = null)
        {
            this.calls = calls;
        }

        public bool PlayerAtDestination { get; set; }
        public bool WarpSucceeds { get; set; } = true;
        public bool WarpHomeSucceeds { get; set; } = true;
        public int WarpCalls { get; private set; }
        public int WarpHomeCalls { get; private set; }

        public bool CanWarpTo(TravelDestination destination, out string error)
        {
            error = "";
            return true;
        }

        public bool IsPlayerAt(TravelDestination destination) => PlayerAtDestination;

        public bool WarpPlayer(TravelDestination destination, out string error)
        {
            error = "";
            WarpCalls++;
            this.calls?.Add("warp");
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
        private readonly List<string>? calls;

        public FakeCompanions(List<string>? calls = null)
        {
            this.calls = calls;
        }

        public bool AttachSucceeds { get; set; } = true;
        public int AttachCalls { get; private set; }
        public int DetachCalls { get; private set; }

        public bool AreAvailable(IReadOnlyList<string> names, out string error)
        {
            error = "";
            return true;
        }

        public bool Attach(IReadOnlyList<string> names, out string error)
        {
            error = "";
            AttachCalls++;
            this.calls?.Add("attach");
            return AttachSucceeds;
        }

        public void DetachAndRestore(IReadOnlyList<string> names) => DetachCalls++;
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
        LocationUniqueNameSnapshot = "Desert",
        DepartureDay = 10,
        DepartureTime = 1000,
        PricePaid = 1000,
        Status = TravelOrderStatus.Active,
        CompanionNpcNames = new List<string> { "Abigail", "Sebastian" }
    };

    private static WorldTravelSaveData ActiveState()
    {
        var state = new WorldTravelSaveData { Orders = new List<TravelOrder> { Order() } };
        state.ActiveSession = new TravelSession
        {
            IsActive = true,
            OrderId = "order-1",
            DestinationId = "dest-1",
            DestinationNameSnapshot = "Desert",
            LocationUniqueName = "Desert",
            TileX = 20,
            TileY = 15,
            StartedDay = 10,
            StartedTime = 1005,
            CompanionNpcNames = new List<string> { "Abigail", "Sebastian" }
        };
        return state;
    }

    [Fact]
    public void Restore_WhenPlayerIsElsewhere_WarpsToDestinationAndReattachesCompanions()
    {
        var state = ActiveState();
        var world = new FakeWorld();
        var companions = new FakeCompanions();
        bool persisted = false;

        TravelRestoreOutcome outcome = TravelRestoreService.TryRestore(
            state,
            Destination(),
            world,
            companions,
            _ =>
            {
                persisted = true;
                return true;
            },
            out string error);

        Assert.Equal(TravelRestoreOutcome.Restored, outcome);
        Assert.Empty(error);
        Assert.Equal(1, world.WarpCalls);
        Assert.Equal(1, companions.AttachCalls);
        Assert.Equal(0, companions.DetachCalls);
        Assert.False(persisted);
        Assert.Equal(TravelOrderStatus.Active, state.Orders[0].Status);
        Assert.NotNull(state.ActiveSession);
    }

    [Fact]
    public void Restore_ReturnPending_FinishesHomeWithoutWarpingToDestination()
    {
        var state = ActiveState();
        state.Orders[0].Status = TravelOrderStatus.ReturnPending;
        state.ActiveSession!.ReturnPending = true;
        var world = new FakeWorld { PlayerAtDestination = false };
        var companions = new FakeCompanions();

        TravelRestoreOutcome outcome = TravelRestoreService.TryRestore(
            state,
            Destination(),
            world,
            companions,
            _ => true,
            out _,
            currentDay: 12);

        Assert.Equal(TravelRestoreOutcome.ReturnCompleted, outcome);
        Assert.Equal(1, world.WarpHomeCalls);
        Assert.Equal(0, world.WarpCalls);
        Assert.Equal(1, companions.DetachCalls);
        Assert.Equal(TravelOrderStatus.Completed, state.Orders[0].Status);
        Assert.Equal(12, state.Orders[0].CompletedTotalDay);
        Assert.Null(state.ActiveSession);
    }

    [Fact]
    public void Restore_AttachesCompanionsBeforeStartingTheWarp()
    {
        var state = ActiveState();
        var calls = new List<string>();
        var world = new FakeWorld(calls);
        var companions = new FakeCompanions(calls);

        TravelRestoreOutcome outcome = TravelRestoreService.TryRestore(
            state,
            Destination(),
            world,
            companions,
            _ => true,
            out _);

        Assert.Equal(TravelRestoreOutcome.Restored, outcome);
        Assert.Equal(new[] { "attach", "warp" }, calls);
    }

    [Fact]
    public void Restore_WhenOrderIsNotActive_WarpsHomeAndInvalidatesOrder()
    {
        var state = ActiveState();
        state.Orders[0].Status = TravelOrderStatus.Scheduled;
        var world = new FakeWorld();
        var companions = new FakeCompanions();

        TravelRestoreOutcome outcome = TravelRestoreService.TryRestore(
            state,
            Destination(),
            world,
            companions,
            _ => true,
            out _);

        Assert.Equal(TravelRestoreOutcome.InvalidCancelled, outcome);
        Assert.Equal(1, world.WarpHomeCalls);
        Assert.Equal(TravelOrderStatus.InvalidCancelled, state.Orders[0].Status);
        Assert.Null(state.ActiveSession);
    }

    [Fact]
    public void Restore_WhenDestinationIsMissing_WarpsHomeAndInvalidatesOrder()
    {
        var state = ActiveState();
        var world = new FakeWorld();
        var companions = new FakeCompanions();
        bool persisted = false;

        TravelRestoreOutcome outcome = TravelRestoreService.TryRestore(
            state,
            null,
            world,
            companions,
            _ =>
            {
                persisted = true;
                return true;
            },
            out string error);

        Assert.Equal(TravelRestoreOutcome.InvalidCancelled, outcome);
        Assert.NotEmpty(error);
        Assert.Equal(1, world.WarpHomeCalls);
        Assert.Equal(0, world.WarpCalls);
        Assert.Equal(1, companions.DetachCalls);
        Assert.True(persisted);
        Assert.Equal(TravelOrderStatus.InvalidCancelled, state.Orders[0].Status);
        Assert.Null(state.ActiveSession);
    }

    [Fact]
    public void Restore_WhenCompanionsCannotAttach_WarpsHomeAndInvalidatesOrder()
    {
        var state = ActiveState();
        var world = new FakeWorld();
        var companions = new FakeCompanions { AttachSucceeds = false };

        TravelRestoreOutcome outcome = TravelRestoreService.TryRestore(
            state,
            Destination(),
            world,
            companions,
            _ => true,
            out _);

        Assert.Equal(TravelRestoreOutcome.InvalidCancelled, outcome);
        Assert.Equal(1, world.WarpHomeCalls);
        Assert.Equal(1, companions.AttachCalls);
        Assert.Equal(1, companions.DetachCalls);
        Assert.Equal(TravelOrderStatus.InvalidCancelled, state.Orders[0].Status);
        Assert.Null(state.ActiveSession);
    }

    [Fact]
    public void Restore_WhenHomeWarpFails_KeepsSessionActiveForManualRetry()
    {
        var state = ActiveState();
        var world = new FakeWorld { WarpHomeSucceeds = false };
        var companions = new FakeCompanions();

        TravelRestoreOutcome outcome = TravelRestoreService.TryRestore(
            state,
            null,
            world,
            companions,
            _ => true,
            out string error);

        Assert.Equal(TravelRestoreOutcome.Failed, outcome);
        Assert.NotEmpty(error);
        Assert.Equal(1, world.WarpHomeCalls);
        Assert.Equal(0, companions.DetachCalls);
        Assert.Equal(TravelOrderStatus.Active, state.Orders[0].Status);
        Assert.NotNull(state.ActiveSession);
    }
}