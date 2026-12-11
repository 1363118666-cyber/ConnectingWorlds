using System;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

internal sealed class DeliveryRunResult
{
    public int Attempted { get; init; }
    public int Delivered { get; init; }
    public int Retried { get; init; }
    public int Refunded { get; init; }
    public bool StateChanged { get; init; }
}

/// <summary>Processes due orders with one retry and one idempotent refund.</summary>
internal static class DeliveryService
{
    private const int MaxAttempts = 2;
    private const int RetryDelayDays = 1;
    public const int MemoryPriority = 100;

    public static DeliveryRunResult ProcessDueOrders(
        WorldCommerceSaveData state,
        int today,
        ITargetedMemorySink sink,
        ICommerceWallet wallet,
        Func<string, bool> isNpcAvailable,
        Func<bool>? persistState = null,
        GiftMemoryFallbackText? memoryFallback = null)
    {
        if (state is null || sink is null || wallet is null)
            return new DeliveryRunResult();

        state.Orders ??= new System.Collections.Generic.List<VirtualGiftOrder>();
        int attempted = 0;
        int delivered = 0;
        int retried = 0;
        int refunded = 0;
        bool stateChanged = false;

        foreach (VirtualGiftOrder? order in state.Orders.ToArray())
        {
            if (order is null)
                continue;

            order.Normalize();
            if (order.Status != WorldCommerceOrderStatus.Pending
                || order.DeliveryTotalDay > today
                || order.NextAttemptTotalDay > today
                || order.LastAttemptTotalDay == today)
            {
                continue;
            }

            if (order.AttemptCount >= MaxAttempts)
            {
                stateChanged = true;
                order.LastAttemptTotalDay = today;
                if (TryRefund(order, today, wallet, persistState))
                    refunded++;
                else
                    order.NextAttemptTotalDay = today + RetryDelayDays;
                continue;
            }

            attempted++;
            stateChanged = true;
            order.AttemptCount++;
            order.LastAttemptTotalDay = today;
            order.InjectionAttempted = true;

            string failure;
            bool accepted = false;
            if (!(isNpcAvailable?.Invoke(order.RecipientNpcName) ?? false))
            {
                failure = "npc_unavailable";
            }
            else if (!sink.IsAvailable)
            {
                failure = "targeted_memory_unavailable";
            }
            else
            {
                try
                {
                    accepted = sink.TryInjectTargetedMemory(
                        order.RecipientNpcName,
                        order.MemoryId,
                        GiftMemoryComposer.Build(order, memoryFallback),
                        "world_commerce.gift_delivery",
                        order.RetentionDays,
                        MemoryPriority);
                    failure = accepted ? "" : "targeted_memory_rejected";
                }
                catch (Exception ex)
                {
                    failure = "targeted_memory_exception:" + ex.GetType().Name;
                }
            }

            if (accepted)
            {
                order.Status = WorldCommerceOrderStatus.Delivered;
                order.MemoryAccepted = true;
                order.InjectionAccepted = true;
                order.FailureSummary = "";
                order.NextAttemptTotalDay = -1;
                delivered++;
                continue;
            }

            order.InjectionAccepted = false;
            order.FailureSummary = failure;
            if (order.AttemptCount >= MaxAttempts)
            {
                if (TryRefund(order, today, wallet, persistState))
                    refunded++;
                else
                    order.NextAttemptTotalDay = today + RetryDelayDays;
            }
            else
            {
                order.NextAttemptTotalDay = today + RetryDelayDays;
                retried++;
            }
        }

        return new DeliveryRunResult
        {
            Attempted = attempted,
            Delivered = delivered,
            Retried = retried,
            Refunded = refunded,
            StateChanged = stateChanged
        };
    }

    private static bool TryRefund(
        VirtualGiftOrder order,
        int today,
        ICommerceWallet wallet,
        Func<bool>? persistState)
    {
        if (order.RefundApplied)
        {
            order.Status = WorldCommerceOrderStatus.Refunded;
            order.NextAttemptTotalDay = -1;
            return false;
        }

        try
        {
            wallet.Refund(order.PricePaid);
            order.RefundApplied = true;
            order.RefundedTotalDay = today;
            order.Status = WorldCommerceOrderStatus.Refunded;
            order.NextAttemptTotalDay = -1;

            if (persistState is not null && !persistState())
                throw new InvalidOperationException("World Commerce refund state was not saved.");
            return true;
        }
        catch (Exception ex)
        {
            if (order.RefundApplied)
            {
                wallet.TrySpend(order.PricePaid);
                order.RefundApplied = false;
                order.RefundedTotalDay = -1;
            }

            order.Status = WorldCommerceOrderStatus.Pending;
            order.NextAttemptTotalDay = today + RetryDelayDays;
            order.FailureSummary = "refund_save_failed:" + ex.GetType().Name;
            return false;
        }
    }
}