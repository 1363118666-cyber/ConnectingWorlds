namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Shared preflight rules so UI and purchase transaction cannot disagree.</summary>
public static class WorldCommercePurchaseEligibility
{
    public static bool CanPurchase(PurchaseStatus status)
    {
        return status == PurchaseStatus.Success;
    }

    public static PurchaseStatus Evaluate(
        ProductOffer? offer,
        string? recipientNpcName,
        bool isNpcAvailable,
        bool targetMemoryAvailable,
        int walletMoney,
        bool adultTargetAllowed)
    {
        if (offer is null || string.IsNullOrWhiteSpace(recipientNpcName))
            return PurchaseStatus.InvalidRequest;

        if (!isNpcAvailable)
            return PurchaseStatus.NpcUnavailable;

        if (!targetMemoryAvailable)
            return PurchaseStatus.TargetedMemoryUnavailable;

        if (offer.Definition.MatureContent && !adultTargetAllowed)
            return PurchaseStatus.MatureContentBlocked;

        if (walletMoney < offer.Definition.Price)
            return PurchaseStatus.InsufficientFunds;

        return PurchaseStatus.Success;
    }
}