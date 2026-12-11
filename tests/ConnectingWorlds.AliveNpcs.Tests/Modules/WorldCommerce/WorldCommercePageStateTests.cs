using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommercePageStateTests
{
    [Fact]
    public void Browse_FiltersProductsByCategory()
    {
        ProductCatalog catalog = Catalog(
            Offer("camera", "gift"),
            Offer("sword", "adventure"));
        var state = new WorldCommercePageState(catalog, "en");

        state.SelectCategory("gift");

        ProductOffer product = Assert.Single(state.VisibleProducts);
        Assert.Equal("camera", product.Definition.ProductId);
        Assert.Equal(WorldCommercePage.Browse, state.Page);
    }

    [Fact]
    public void SelectCategory_ClearsSelectionWhenProductIsNoLongerVisible()
    {
        ProductCatalog catalog = Catalog(
            Offer("camera", "gift"),
            Offer("sword", "adventure"));
        var state = new WorldCommercePageState(catalog, "en");
        state.PreviewProduct("camera");

        state.SelectCategory("adventure");

        Assert.Null(state.SelectedProduct);
    }

    [Fact]
    public void EnsureProductSelectionVisible_ClearsSelectionWhenSearchHidesIt()
    {
        var state = new WorldCommercePageState(Catalog(Offer("camera", "gift")), "en");
        state.PreviewProduct("camera");

        state.EnsureProductSelectionVisible(Array.Empty<ProductOffer>());

        Assert.Null(state.SelectedProduct);
    }

    [Fact]
    public void CycleCategory_WrapsAcrossAllAndCatalogCategories()
    {
        var state = new WorldCommercePageState(Catalog(Offer("camera", "gift")), "en");

        state.CycleCategory(1);
        Assert.Equal("gift", state.SelectedCategoryId);
        state.CycleCategory(1);
        Assert.Equal("adventure", state.SelectedCategoryId);
        state.CycleCategory(1);
        Assert.Equal("", state.SelectedCategoryId);
        state.CycleCategory(-1);
        Assert.Equal("adventure", state.SelectedCategoryId);
    }

    [Fact]
    public void PreviewProduct_ShowsDetailsWithoutLeavingTheBrowsePage()
    {
        var state = new WorldCommercePageState(Catalog(Offer("camera", "gift")), "en");

        bool selected = state.PreviewProduct("camera");

        Assert.True(selected);
        Assert.Equal(WorldCommercePage.Browse, state.Page);
        Assert.Equal("camera", state.SelectedProduct?.Definition.ProductId);
    }

    [Fact]
    public void ProductSelection_OpensDetailAndKeepsRecipientBlank()
    {
        var state = new WorldCommercePageState(Catalog(Offer("camera", "gift")), "en");

        bool selected = state.SelectProduct("camera");

        Assert.True(selected);
        Assert.Equal(WorldCommercePage.Detail, state.Page);
        Assert.Equal("camera", state.SelectedProduct?.Definition.ProductId);
        Assert.Equal("", state.RecipientNpcName);
        Assert.False(state.CanConfirm);
    }

    [Fact]
    public void RecipientSelection_IsRequiredBeforeConfirmation()
    {
        var state = new WorldCommercePageState(Catalog(Offer("camera", "gift")), "en");
        state.SelectProduct("camera");

        state.OpenRecipientPicker();
        bool selected = state.SelectRecipient("Haley", "\u6D77\u8389");

        Assert.True(selected);
        Assert.Equal(WorldCommercePage.Confirm, state.Page);
        Assert.True(state.CanConfirm);
        Assert.Equal("\u6D77\u8389", state.RecipientDisplayName);
    }

    [Fact]
    public void Back_ReturnsOneStepWithoutLosingProduct()
    {
        var state = new WorldCommercePageState(Catalog(Offer("camera", "gift")), "en");
        state.SelectProduct("camera");
        state.OpenRecipientPicker();
        state.SelectRecipient("Haley", "\u6D77\u8389");

        state.Back();
        state.Back();

        Assert.Equal(WorldCommercePage.Detail, state.Page);
        Assert.Equal("camera", state.SelectedProduct?.Definition.ProductId);
    }

    [Fact]
    public void Result_StoresOnlyTheActualPurchaseResult()
    {
        var state = new WorldCommercePageState(Catalog(Offer("camera", "gift")), "en");
        var order = new VirtualGiftOrder
        {
            OrderId = "order-1",
            ProductNameSnapshot = "Camera",
            DeliveryDateText = "Spring 11"
        };
        var result = new PurchaseResult
        {
            Status = PurchaseStatus.Success,
            Order = order
        };

        state.ShowPurchaseResult(result);

        Assert.Equal(WorldCommercePage.Result, state.Page);
        Assert.Equal(PurchaseStatus.Success, state.LastPurchase?.Status);
        Assert.Equal("order-1", state.LastPurchase?.Order?.OrderId);
    }

    private static ProductCatalog Catalog(params ProductOffer[] offers)
    {
        var definitions = new List<ProductDefinition>();
        var products = new Dictionary<string, ProductContent>();
        foreach (ProductOffer offer in offers)
        {
            definitions.Add(offer.Definition);
            products[offer.Definition.ProductId] = offer.Content;
        }

        return ProductCatalog.Create(
            new ProductCatalogData
            {
                Categories = new List<string> { "gift", "adventure" },
                Products = definitions
            },
            new WorldCommerceContentData { Products = products },
            new Dictionary<string, WorldCommerceContentData>());
    }

    private static ProductOffer Offer(string id, string category)
    {
        return new ProductOffer
        {
            Definition = new ProductDefinition
            {
                ProductId = id,
                CategoryId = category,
                Price = 100,
                DeliveryDays = 1,
                RetentionDays = 7,
                KnowledgeId = "world-commerce.product." + id,
                Enabled = true
            },
            Content = new ProductContent
            {
                Name = id,
                Description = "Description",
                StyleName = "Style",
                KnowledgeSummary = "Background",
                KnowledgeTitle = "Title",
                Keywords = new List<string> { id },
                MemoryTemplate = "{player} gave {npc} {product}."
            }
        };
    }
}