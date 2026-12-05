using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommerceSaveDataTests
{
    [Fact]
    public void Normalize_RepairsInconsistentRefundState()
    {
        var data = new WorldCommerceSaveData
        {
            Orders = new()
            {
                new VirtualGiftOrder
                {
                    OrderId = "order-1",
                    PricePaid = 1200,
                    DeliveryTotalDay = 11,
                    NextAttemptTotalDay = -1,
                    RetentionDays = 999,
                    RefundApplied = true,
                    Status = WorldCommerceOrderStatus.Pending
                }
            }
        };

        data.Normalize();

        VirtualGiftOrder order = data.Orders[0];
        Assert.Equal(WorldCommerceOrderStatus.Refunded, order.Status);
        Assert.Equal(60, order.RetentionDays);
        Assert.Equal("world_commerce.order.order-1", order.MemoryId);
        Assert.Equal(-1, order.NextAttemptTotalDay);
    }

    [Fact]
    public void Normalize_DropsBlankAndDuplicateOrders()
    {
        var data = new WorldCommerceSaveData
        {
            Orders = new()
            {
                new VirtualGiftOrder { OrderId = "" },
                new VirtualGiftOrder { OrderId = "order-1" },
                new VirtualGiftOrder { OrderId = "ORDER-1" }
            }
        };

        data.Normalize();

        Assert.Single(data.Orders);
        Assert.Equal("order-1", data.Orders[0].OrderId);
    }
}