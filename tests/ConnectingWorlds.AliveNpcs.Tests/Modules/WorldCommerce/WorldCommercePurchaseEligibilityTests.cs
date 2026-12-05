using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommercePurchaseEligibilityTests
{
    [Fact]
    public void Evaluate_RequiresARecipientBeforeAnyOtherCheck()
    {
        PurchaseStatus status = WorldCommercePurchaseEligibility.Evaluate(
            Offer(mature: false),
            recipientNpcName: "",
            isNpcAvailable: true,
            targetMemoryAvailable: false,
            walletMoney: 0,
            adultTargetAllowed: false);

        Assert.Equal(PurchaseStatus.InvalidRequest, status);
    }

    [Fact]
    public void Evaluate_BlocksPurchaseWhenTargetedMemoryIsUnavailable()
    {
        PurchaseStatus status = WorldCommercePurchaseEligibility.Evaluate(
            Offer(mature: false),
            "Haley",
            isNpcAvailable: true,
            targetMemoryAvailable: false,
            walletMoney: 500,
            adultTargetAllowed: false);

        Assert.Equal(PurchaseStatus.TargetedMemoryUnavailable, status);
        Assert.False(WorldCommercePurchaseEligibility.CanPurchase(status));
    }

    [Fact]
    public void Evaluate_ReportsNpcAndFundsBeforeReady()
    {
        Assert.Equal(
            PurchaseStatus.NpcUnavailable,
            WorldCommercePurchaseEligibility.Evaluate(
                Offer(mature: false),
                "Haley",
                isNpcAvailable: false,
                targetMemoryAvailable: true,
                walletMoney: 500,
                adultTargetAllowed: false));
        Assert.Equal(
            PurchaseStatus.InsufficientFunds,
            WorldCommercePurchaseEligibility.Evaluate(
                Offer(mature: false),
                "Haley",
                isNpcAvailable: true,
                targetMemoryAvailable: true,
                walletMoney: 50,
                adultTargetAllowed: false));
        Assert.Equal(
            PurchaseStatus.MatureContentBlocked,
            WorldCommercePurchaseEligibility.Evaluate(
                Offer(mature: true),
                "Haley",
                isNpcAvailable: true,
                targetMemoryAvailable: true,
                walletMoney: 500,
                adultTargetAllowed: false));
    }

    [Fact]
    public void Evaluate_IsReadyOnlyWhenEveryDependencyPasses()
    {
        PurchaseStatus status = WorldCommercePurchaseEligibility.Evaluate(
            Offer(mature: false),
            "Haley",
            isNpcAvailable: true,
            targetMemoryAvailable: true,
            walletMoney: 100,
            adultTargetAllowed: false);

        Assert.Equal(PurchaseStatus.Success, status);
        Assert.True(WorldCommercePurchaseEligibility.CanPurchase(status));
    }

    private static ProductOffer Offer(bool mature)
    {
        return new ProductOffer
        {
            Definition = new ProductDefinition
            {
                ProductId = "camera",
                CategoryId = "gift",
                Price = 100,
                DeliveryDays = 1,
                RetentionDays = 7,
                KnowledgeId = "world-commerce.product.camera",
                MatureContent = mature,
                Enabled = true
            },
            Content = new ProductContent
            {
                Name = "Camera",
                Description = "Description",
                StyleName = "Style",
                KnowledgeSummary = "Background",
                KnowledgeTitle = "Title",
                Keywords = new List<string> { "camera" },
                MemoryTemplate = "{player} gave {npc} {product}."
            }
        };
    }
}