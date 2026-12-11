using System;
using Xunit;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class DeliveryServiceTests
{
    [Fact]
    public void ProcessDueOrders_InjectsOnceAndMarksDelivered()
    {
        var wallet = new FakeWallet(1000);
        var sink = new FakeSink { Accept = true };
        var state = State(Order());

        DeliveryRunResult first = DeliveryService.ProcessDueOrders(
            state,
            today: 11,
            sink,
            wallet,
            _ => true);
        DeliveryRunResult second = DeliveryService.ProcessDueOrders(
            state,
            today: 11,
            sink,
            wallet,
            _ => true);

        Assert.Equal(1, first.Attempted);
        Assert.Equal(1, first.Delivered);
        Assert.Equal(0, second.Attempted);
        Assert.Single(sink.Calls);
        Assert.Equal(100, sink.Calls[0].Priority);
        Assert.Equal(WorldCommerceOrderStatus.Delivered, state.Orders[0].Status);
        Assert.True(state.Orders[0].MemoryAccepted);
        Assert.Equal("world_commerce.order.order-1", state.Orders[0].MemoryId);
        Assert.Equal(1000, wallet.Money);
    }

    [Fact]
    public void ProcessDueOrders_FirstFailureSchedulesOneDayRetryWithoutRefund()
    {
        var wallet = new FakeWallet(1000);
        var sink = new FakeSink { Accept = false };
        var state = State(Order());

        DeliveryRunResult result = DeliveryService.ProcessDueOrders(
            state,
            today: 11,
            sink,
            wallet,
            _ => true);

        VirtualGiftOrder order = state.Orders[0];
        Assert.Equal(1, result.Attempted);
        Assert.Equal(1, result.Retried);
        Assert.Equal(WorldCommerceOrderStatus.Pending, order.Status);
        Assert.Equal(1, order.AttemptCount);
        Assert.Equal(12, order.NextAttemptTotalDay);
        Assert.False(order.RefundApplied);
        Assert.Equal(1000, wallet.Money);
    }

    [Fact]
    public void ProcessDueOrders_SecondFailureRefundsExactlyOnce()
    {
        var wallet = new FakeWallet(1000);
        var sink = new FakeSink { Accept = false };
        VirtualGiftOrder order = Order();
        order.AttemptCount = 1;
        order.LastAttemptTotalDay = 11;
        order.NextAttemptTotalDay = 12;
        var state = State(order);

        DeliveryRunResult first = DeliveryService.ProcessDueOrders(
            state,
            today: 12,
            sink,
            wallet,
            _ => true);
        DeliveryRunResult second = DeliveryService.ProcessDueOrders(
            state,
            today: 12,
            sink,
            wallet,
            _ => true);

        Assert.Equal(1, first.Refunded);
        Assert.Equal(0, second.Attempted);
        Assert.Equal(WorldCommerceOrderStatus.Refunded, order.Status);
        Assert.True(order.RefundApplied);
        Assert.Equal(2200, wallet.Money);
        Assert.Single(sink.Calls);
    }

    [Fact]
    public void ProcessDueOrders_RollsBackRefundWhenStateCannotBeSaved()
    {
        var wallet = new FakeWallet(1000);
        var sink = new FakeSink { Accept = false };
        VirtualGiftOrder order = Order();
        order.AttemptCount = 1;
        order.LastAttemptTotalDay = 11;
        order.NextAttemptTotalDay = 12;
        var state = State(order);

        DeliveryRunResult failedSave = DeliveryService.ProcessDueOrders(
            state,
            today: 12,
            sink,
            wallet,
            _ => true,
            () => false);

        Assert.Equal(0, failedSave.Refunded);
        Assert.True(failedSave.StateChanged);
        Assert.Equal(1000, wallet.Money);
        Assert.False(order.RefundApplied);
        Assert.Equal(WorldCommerceOrderStatus.Pending, order.Status);
        Assert.Equal(13, order.NextAttemptTotalDay);

        DeliveryRunResult retriedSave = DeliveryService.ProcessDueOrders(
            state,
            today: 13,
            sink,
            wallet,
            _ => true,
            () => true);

        Assert.Equal(1, retriedSave.Refunded);
        Assert.Equal(2200, wallet.Money);
        Assert.True(order.RefundApplied);
        Assert.Equal(WorldCommerceOrderStatus.Refunded, order.Status);
        Assert.Single(sink.Calls);
    }

    [Fact]
    public void ProcessDueOrders_DoesNotAttemptBeforeDueDay()
    {
        var wallet = new FakeWallet(1000);
        var sink = new FakeSink { Accept = true };
        var state = State(Order());

        DeliveryRunResult result = DeliveryService.ProcessDueOrders(
            state,
            today: 10,
            sink,
            wallet,
            _ => true);

        Assert.Equal(0, result.Attempted);
        Assert.Empty(sink.Calls);
    }

    [Fact]
    public void ProcessDueOrders_NpcUnavailableCountsAsFailure()
    {
        var wallet = new FakeWallet(1000);
        var sink = new FakeSink { Accept = true };
        var state = State(Order());

        DeliveryRunResult result = DeliveryService.ProcessDueOrders(
            state,
            today: 11,
            sink,
            wallet,
            _ => false);

        Assert.Equal(1, result.Attempted);
        Assert.Equal(1, result.Retried);
        Assert.Empty(sink.Calls);
        Assert.Contains("npc_unavailable", state.Orders[0].FailureSummary);
    }

    private static WorldCommerceSaveData State(VirtualGiftOrder order)
    {
        return new WorldCommerceSaveData { Orders = new() { order } };
    }

    private static VirtualGiftOrder Order()
    {
        var order = new VirtualGiftOrder
        {
            OrderId = "order-1",
            ProductId = "camera",
            RecipientNpcName = "Haley",
            RecipientDisplayNameSnapshot = "海莉",
            ProductNameSnapshot = "Camera",
            StyleSnapshot = "Classic",
            ProductContentLocaleSnapshot = "en",
            PricePaid = 1200,
            PlayerNameSnapshot = "Farmer",
            PlayerNote = "Hope you like it.",
            OrderedTotalDay = 10,
            DeliveryTotalDay = 11,
            OrderedDateText = "Spring 10",
            DeliveryDateText = "Spring 11",
            MemoryTemplateSnapshot = "{player} gave {npc} {product}, style {style}, price {price}g on {date}. Note: {note}",
            Status = WorldCommerceOrderStatus.Pending,
            NextAttemptTotalDay = 11,
            MemoryId = "world_commerce.order.order-1",
            RetentionDays = 14
        };
        order.Normalize();
        return order;
    }

    private sealed class FakeWallet : ICommerceWallet
    {
        public FakeWallet(int money)
        {
            this.Money = money;
        }

        public int Money { get; private set; }

        public bool TrySpend(int amount)
        {
            if (amount <= 0 || this.Money < amount)
                return false;
            this.Money -= amount;
            return true;
        }

        public void Refund(int amount)
        {
            if (amount > 0)
                this.Money += amount;
        }
    }

    private sealed class FakeSink : ITargetedMemorySink
    {
        public bool Accept { get; init; }
        public System.Collections.Generic.List<(string Npc, string Id, string Text, int Priority)> Calls { get; } = new();

        public bool IsAvailable => true;

        public bool TryInjectTargetedMemory(
            string npcName,
            string memoryId,
            string text,
            string sourceType,
            int retentionDays, int priority = 50)
        {
            this.Calls.Add((npcName, memoryId, text, priority));
            return this.Accept;
        }
    }
}