using System;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Coordinates purchase rules with the save boundary and compensates on failure.</summary>
public static class WorldCommercePurchaseTransaction
{
    public static PurchaseResult TryPurchase(
        PurchaseRequest request,
        PurchaseEnvironment environment,
        WorldCommerceSaveData state,
        Func<bool> persistState)
    {
        PurchaseResult result = PurchaseService.TryPurchase(request, environment, state);
        if (result.Status != PurchaseStatus.Success)
            return result;

        if (persistState is not null && persistState())
            return result;

        VirtualGiftOrder? order = result.Order;
        if (order is not null)
        {
            state.Orders.RemoveAll(candidate =>
                string.Equals(candidate.OrderId, order.OrderId, StringComparison.OrdinalIgnoreCase));
            environment.Wallet.Refund(order.PricePaid);
        }

        try
        {
            persistState?.Invoke();
        }
        catch
        {
        }

        return new PurchaseResult { Status = PurchaseStatus.PersistenceFailed };
    }
}
