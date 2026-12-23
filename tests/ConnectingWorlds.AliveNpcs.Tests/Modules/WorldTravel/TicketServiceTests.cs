using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TicketServiceTests
{
    private sealed class FakeWallet : ITravelWallet
    {
        public int Money { get; set; } = 5000;
        public int Spent { get; private set; }
        public int Refunded { get; private set; }

        public bool TrySpend(int amount)
        {
            if (amount <= 0 || Money < amount)
                return false;
            Money -= amount;
            Spent += amount;
            return true;
        }

        public void Refund(int amount)
        {
            if (amount <= 0)
                return;
            Money += amount;
            Refunded += amount;
        }
    }

    private sealed class FakeCompanions : ITravelCompanionPort
    {
        public int DetachCalls { get; private set; }

        public bool AreAvailable(IReadOnlyList<string> names, out string error)
        {
            error = "";
            return true;
        }

        public bool Attach(IReadOnlyList<string> names, out string error)
        {
            error = "";
            return true;
        }

        public void DetachAndRestore(IReadOnlyList<string> names) => DetachCalls++;
    }

    private static TravelDestination Destination() => new()
    {
        DestinationId = "dest-1",
        DisplayName = "Calico Desert",
        LocationUniqueName = "Desert",
        TileX = 20,
        TileY = 15,
        KnowledgeTitle = "Calico Desert",
        KnowledgeText = "A hot desert beyond the bus.",
        Keywords = new List<string> { "desert", "cactus" },
        TicketPrice = 1000,
        IsConfirmed = true
    };

    private static TravelPurchaseRequest Request() => new()
    {
        OrderId = "order-1",
        DestinationId = "dest-1",
        DepartureDay = 100,
        DepartureTime = 1000,
        CompanionNpcNames = new List<string> { "Abigail", "Sebastian" }
    };

    [Fact]
    public void Purchase_ChargesAndStoresSnapshot()
    {
        var wallet = new FakeWallet();
        var state = new WorldTravelSaveData();

        TravelPurchaseResult result = TicketService.TryPurchase(
            Request(), Destination(), wallet, state, _ => true);

        Assert.Equal(TravelPurchaseStatus.Success, result.Status);
        Assert.Equal(4000, wallet.Money);
        TravelOrder order = Assert.Single(state.Orders);
        Assert.Equal(TravelOrderStatus.Scheduled, order.Status);
        Assert.Equal(100, order.DepartureDay);
        Assert.Equal(1000, order.DepartureTime);
        Assert.Equal(1000, order.PricePaid);
        Assert.Equal("Calico Desert", order.DestinationNameSnapshot);
        Assert.Equal("Desert", order.LocationUniqueNameSnapshot);
        Assert.Equal(20, order.TileX);
        Assert.Equal(15, order.TileY);
        Assert.Equal(new[] { "Abigail", "Sebastian" }, order.CompanionNpcNames);
    }

    [Fact]
    public void Purchase_CopiesSelectedWorldKnowledgeSnapshot()
    {
        var wallet = new FakeWallet();
        var state = new WorldTravelSaveData();
        TravelDestination destination = Destination();
        destination.KnowledgeEntryId = "wk-desert";
        destination.KnowledgeTitle = "Calico Desert";
        destination.KnowledgeText = "A hot desert beyond the bus.";
        destination.Keywords = new List<string> { "desert", "cactus" };

        TravelPurchaseResult result = TicketService.TryPurchase(
            Request(), destination, wallet, state, _ => true);

        Assert.Equal(TravelPurchaseStatus.Success, result.Status);
        TravelOrder order = Assert.Single(state.Orders);
        Assert.Equal("wk-desert", order.KnowledgeEntryIdSnapshot);
        Assert.Equal("Calico Desert", order.KnowledgeTitleSnapshot);
        Assert.Equal("A hot desert beyond the bus.", order.KnowledgeTextSnapshot);
        Assert.Equal(new[] { "desert", "cactus" }, order.KeywordSnapshots);
    }

    [Fact]
    public void Purchase_DoesNotChargeWhenRulesReject()
    {
        var wallet = new FakeWallet();
        var state = new WorldTravelSaveData();
        TravelPurchaseRequest request = Request();
        request.DepartureTime = 1300;

        TravelPurchaseResult result = TicketService.TryPurchase(
            request, Destination(), wallet, state, _ => true);

        Assert.Equal(TravelPurchaseStatus.InvalidRequest, result.Status);
        Assert.Equal(5000, wallet.Money);
        Assert.Empty(state.Orders);
    }

    [Fact]
    public void Purchase_RefundsAndRemovesOrderWhenPersistenceFails()
    {
        var wallet = new FakeWallet();
        var state = new WorldTravelSaveData();

        TravelPurchaseResult result = TicketService.TryPurchase(
            Request(), Destination(), wallet, state, _ => false);

        Assert.Equal(TravelPurchaseStatus.PersistenceFailed, result.Status);
        Assert.Equal(5000, wallet.Money);
        Assert.Equal(1000, wallet.Refunded);
        Assert.Empty(state.Orders);
    }

    [Fact]
    public void Cancel_RefundsOnceAndIsIdempotent()
    {
        var wallet = new FakeWallet();
        var state = new WorldTravelSaveData();
        Assert.Equal(TravelPurchaseStatus.Success,
            TicketService.TryPurchase(Request(), Destination(), wallet, state, _ => true).Status);

        TravelCancelResult first = TicketService.TryCancel("order-1", wallet, state, _ => true);
        TravelCancelResult second = TicketService.TryCancel("order-1", wallet, state, _ => true);

        Assert.Equal(TravelCancelStatus.Success, first.Status);
        Assert.Equal(TravelCancelStatus.NotCancellable, second.Status);
        Assert.Equal(5000, wallet.Money);
        Assert.Equal(1, wallet.Refunded / 1000);
        Assert.Equal(TravelOrderStatus.CancelledRefunded, state.Orders[0].Status);
    }

    [Fact]
    public void Cancel_WaitingTicket_ReleasesCompanions()
    {
        var wallet = new FakeWallet();
        var state = new WorldTravelSaveData();
        var companions = new FakeCompanions();
        Assert.Equal(TravelPurchaseStatus.Success,
            TicketService.TryPurchase(Request(), Destination(), wallet, state, _ => true).Status);
        state.Orders[0].Status = TravelOrderStatus.WaitingForDeparture;

        TravelCancelResult result = TicketService.TryCancel(
            "order-1", wallet, state, _ => true, companions);

        Assert.Equal(TravelCancelStatus.Success, result.Status);
        Assert.Equal(TravelOrderStatus.CancelledRefunded, state.Orders[0].Status);
        Assert.Equal(1, companions.DetachCalls);
    }

    [Fact]
    public void Purchase_WhenDestinationIsUnavailable_DoesNotChargeOrStoreOrder()
    {
        var wallet = new FakeWallet();
        var state = new WorldTravelSaveData();

        TravelPurchaseResult result = TicketService.TryPurchase(
            Request(), Destination(), wallet, state, _ => true, _ => false);

        Assert.Equal(TravelPurchaseStatus.DestinationUnavailable, result.Status);
        Assert.Equal(5000, wallet.Money);
        Assert.Empty(state.Orders);
    }
}