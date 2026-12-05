using System;
using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class PurchaseServiceTests
{
    [Fact]
    public void TryPurchase_SucceedsAndDeductsOnce()
    {
        var wallet = new FakeWallet(5000);
        var state = new WorldCommerceSaveData();
        PurchaseEnvironment env = Environment(wallet, targetedMemoryAvailable: true);

        PurchaseResult result = PurchaseService.TryPurchase(Request("order-1"), env, state);

        Assert.Equal(PurchaseStatus.Success, result.Status);
        Assert.Equal(3800, wallet.Money);
        Assert.Single(state.Orders);
        VirtualGiftOrder order = state.Orders[0];
        Assert.Equal(WorldCommerceOrderStatus.Pending, order.Status);
        Assert.Equal(1200, order.PricePaid);
        Assert.Equal("Camera", order.ProductNameSnapshot);
        Assert.Equal("Classic", order.StyleSnapshot);
        Assert.Equal("Haley", order.RecipientNpcName);
        Assert.Equal(10, order.OrderedTotalDay);
        Assert.Equal(11, order.DeliveryTotalDay);
        Assert.Equal("Spring 10", order.OrderedDateText);
        Assert.Equal("Spring 11", order.DeliveryDateText);
    }

    [Fact]
    public void TryPurchase_UsesPlayerCustomNameSnapshot()
    {
        var wallet = new FakeWallet(5000);
        var state = new WorldCommerceSaveData();
        PurchaseEnvironment env = Environment(
            wallet,
            targetedMemoryAvailable: true,
            nameOverrides: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["camera"] = "老莫旁轴"
            });

        PurchaseResult result = PurchaseService.TryPurchase(Request("order-1"), env, state);

        Assert.Equal(PurchaseStatus.Success, result.Status);
        Assert.Equal("老莫旁轴", Assert.Single(state.Orders).ProductNameSnapshot);
    }
    [Fact]
    public void TryPurchase_InsufficientFundsHasNoSideEffects()
    {
        var wallet = new FakeWallet(100);
        var state = new WorldCommerceSaveData();

        PurchaseResult result = PurchaseService.TryPurchase(
            Request("order-1"),
            Environment(wallet, targetedMemoryAvailable: true),
            state);

        Assert.Equal(PurchaseStatus.InsufficientFunds, result.Status);
        Assert.Equal(100, wallet.Money);
        Assert.Empty(state.Orders);
    }

    [Fact]
    public void TryPurchase_UnavailableNpcHasNoSideEffects()
    {
        var wallet = new FakeWallet(5000);
        var state = new WorldCommerceSaveData();

        PurchaseResult result = PurchaseService.TryPurchase(
            Request("order-1"),
            Environment(wallet, npcAvailable: false, targetedMemoryAvailable: true),
            state);

        Assert.Equal(PurchaseStatus.NpcUnavailable, result.Status);
        Assert.Equal(5000, wallet.Money);
        Assert.Empty(state.Orders);
    }

    [Fact]
    public void TryPurchase_UnavailableTargetedMemoryHasNoSideEffects()
    {
        var wallet = new FakeWallet(5000);
        var state = new WorldCommerceSaveData();

        PurchaseResult result = PurchaseService.TryPurchase(
            Request("order-1"),
            Environment(wallet, targetedMemoryAvailable: false),
            state);

        Assert.Equal(PurchaseStatus.TargetedMemoryUnavailable, result.Status);
        Assert.Equal(5000, wallet.Money);
        Assert.Empty(state.Orders);
    }

    [Fact]
    public void TryPurchase_MatureProductRequiresExplicitAdultTarget()
    {
        var wallet = new FakeWallet(5000);
        var state = new WorldCommerceSaveData();
        PurchaseEnvironment env = Environment(
            wallet,
            targetedMemoryAvailable: true,
            mature: true,
            adultTargetAllowed: false);

        PurchaseResult result = PurchaseService.TryPurchase(Request("order-1"), env, state);

        Assert.Equal(PurchaseStatus.MatureContentBlocked, result.Status);
        Assert.Equal(5000, wallet.Money);
        Assert.Empty(state.Orders);
    }

    [Fact]
    public void TryPurchase_DuplicateOrderIdDoesNotDeductAgain()
    {
        var wallet = new FakeWallet(5000);
        var state = new WorldCommerceSaveData();
        PurchaseEnvironment env = Environment(wallet, targetedMemoryAvailable: true);

        PurchaseResult first = PurchaseService.TryPurchase(Request("order-1"), env, state);
        PurchaseResult second = PurchaseService.TryPurchase(Request("order-1"), env, state);

        Assert.Equal(PurchaseStatus.Success, first.Status);
        Assert.Equal(PurchaseStatus.DuplicateOrder, second.Status);
        Assert.Equal(3800, wallet.Money);
        Assert.Single(state.Orders);
    }

    [Fact]
    public void TryPurchaseTransaction_RollsBackWalletAndOrderWhenSaveFails()
    {
        var wallet = new FakeWallet(5000);
        var state = new WorldCommerceSaveData();
        PurchaseEnvironment env = Environment(wallet, targetedMemoryAvailable: true);
        int saveCalls = 0;

        PurchaseResult result = WorldCommercePurchaseTransaction.TryPurchase(
            Request("order-1"),
            env,
            state,
            () =>
            {
                saveCalls++;
                return false;
            });

        Assert.Equal(PurchaseStatus.PersistenceFailed, result.Status);
        Assert.Equal(5000, wallet.Money);
        Assert.Empty(state.Orders);
        Assert.Equal(2, saveCalls);
    }

    [Fact]
    public void TryPurchase_RejectsUnsafeOrderIdsBeforeDeducting()
    {
        var wallet = new FakeWallet(5000);
        var state = new WorldCommerceSaveData();
        PurchaseEnvironment env = Environment(wallet, targetedMemoryAvailable: true);

        PurchaseResult result = PurchaseService.TryPurchase(
            Request("bad id/with slash"),
            env,
            state);

        Assert.Equal(PurchaseStatus.InvalidRequest, result.Status);
        Assert.Equal(5000, wallet.Money);
        Assert.Empty(state.Orders);
    }

    [Fact]
    public void TryPurchase_UnknownOrDisabledProductHasNoSideEffects()
    {
        var wallet = new FakeWallet(5000);
        var state = new WorldCommerceSaveData();
        PurchaseEnvironment env = Environment(wallet, targetedMemoryAvailable: true);

        PurchaseResult result = PurchaseService.TryPurchase(
            Request("order-1", productId: "missing"),
            env,
            state);

        Assert.Equal(PurchaseStatus.ProductUnavailable, result.Status);
        Assert.Equal(5000, wallet.Money);
        Assert.Empty(state.Orders);
    }

    private static PurchaseRequest Request(
        string orderId,
        string productId = "camera")
    {
        return new PurchaseRequest
        {
            OrderId = orderId,
            ProductId = productId,
            RecipientNpcName = "Haley",
            RecipientDisplayName = "海莉",
            PlayerNote = "  Hope you like it.  ",
            Locale = "en"
        };
    }

    private static PurchaseEnvironment Environment(
        ICommerceWallet wallet,
        bool npcAvailable = true,
        bool targetedMemoryAvailable = true,
        bool mature = false,
        bool adultTargetAllowed = false,
        IReadOnlyDictionary<string, string>? nameOverrides = null)
    {
        ProductDefinition definition = new()
        {
            ProductId = "camera",
            CategoryId = "gift",
            Price = 1200,
            DeliveryDays = 1,
            RetentionDays = 14,
            KnowledgeId = "world-commerce.product.camera",
            Enabled = true,
            MatureContent = mature
        };
        ProductContent content = new()
        {
            Name = "Camera",
            Description = "A camera.",
            StyleName = "Classic",
            KnowledgeSummary = "A camera.",
            KnowledgeTitle = "Camera",
            Keywords = new List<string> { "camera" },
            MemoryTemplate = "{player} gave {npc} {product}."
        };
        ProductCatalog catalog = ProductCatalog.Create(
            new ProductCatalogData
            {
                Categories = new List<string> { "gift" },
                Products = new List<ProductDefinition> { definition }
            },
            new WorldCommerceContentData
            {
                Products = new Dictionary<string, ProductContent>
                {
                    ["camera"] = content
                }
            },
            new Dictionary<string, WorldCommerceContentData>());

        return new PurchaseEnvironment
        {
            Catalog = catalog,
            Wallet = wallet,
            IsNpcAvailable = _ => npcAvailable,
            TargetedMemoryAvailable = targetedMemoryAvailable,
            IsAdultTargetAllowed = _ => adultTargetAllowed,
            TotalDay = 10,
            PlayerName = "Farmer",
            FormatDate = day => day == 10 ? "Spring 10" : "Spring 11",
            ProductNameOverrides = nameOverrides
                ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        };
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
}