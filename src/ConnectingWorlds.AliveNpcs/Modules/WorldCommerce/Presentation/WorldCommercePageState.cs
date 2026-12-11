using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

public enum WorldCommercePage
{
    Browse = 0,
    Detail = 1,
    ChooseRecipient = 2,
    Confirm = 3,
    Result = 4,
    Orders = 5,
    Knowledge = 6
}

/// <summary>Pure page navigation and selection rules for the commerce app.</summary>
public sealed class WorldCommercePageState
{
    private readonly ProductCatalog catalog;
    private readonly string locale;
    private ProductOffer? selectedProduct;

    public WorldCommercePageState(ProductCatalog catalog, string locale)
    {
        this.catalog = catalog ?? ProductCatalog.Create(null, null, null);
        this.locale = (locale ?? "").Trim();
    }

    public WorldCommercePage Page { get; private set; } = WorldCommercePage.Browse;
    public string SelectedCategoryId { get; private set; } = "";
    public string RecipientNpcName { get; private set; } = "";
    public string RecipientDisplayName { get; private set; } = "";
    public string PlayerNote { get; set; } = "";
    public PurchaseResult? LastPurchase { get; private set; }

    public ProductOffer? SelectedProduct => this.selectedProduct;
    public bool CanConfirm => this.selectedProduct is not null
        && this.RecipientNpcName.Length > 0;

    public IReadOnlyList<ProductOffer> VisibleProducts
    {
        get
        {
            IEnumerable<ProductOffer> products = this.catalog.Products;
            if (this.SelectedCategoryId.Length > 0)
            {
                products = products.Where(offer =>
                    string.Equals(
                        offer.Definition.CategoryId,
                        this.SelectedCategoryId,
                        StringComparison.OrdinalIgnoreCase));
            }

            return products.ToArray();
        }
    }

    public void SelectCategory(string? categoryId)
    {
        this.SelectedCategoryId = (categoryId ?? "").Trim();
        if (this.Page is not WorldCommercePage.Browse and not WorldCommercePage.Detail)
            this.Page = WorldCommercePage.Browse;
        this.EnsureProductSelectionVisible(this.VisibleProducts);
    }

    public void CycleCategory(int direction)
    {
        int step = Math.Sign(direction);
        if (step == 0)
            return;

        var categories = new List<string> { "" };
        categories.AddRange(this.catalog.Categories);
        int current = categories.FindIndex(category =>
            string.Equals(category, this.SelectedCategoryId, StringComparison.OrdinalIgnoreCase));
        if (current < 0)
            current = 0;

        int next = (current + step) % categories.Count;
        if (next < 0)
            next += categories.Count;
        this.SelectCategory(categories[next]);
    }

    public void EnsureProductSelectionVisible(IEnumerable<ProductOffer> visibleProducts)
    {
        if (this.selectedProduct is null)
            return;

        if ((visibleProducts ?? Array.Empty<ProductOffer>()).Any(product =>
                string.Equals(
                    product.Definition.ProductId,
                    this.selectedProduct.Definition.ProductId,
                    StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        this.selectedProduct = null;
        this.RecipientNpcName = "";
        this.RecipientDisplayName = "";
        this.PlayerNote = "";
        this.LastPurchase = null;
    }

    public bool PreviewProduct(string? productId)
    {
        if (!this.catalog.TryGet(productId ?? "", this.locale, out ProductOffer? offer)
            || offer is null)
        {
            return false;
        }

        this.selectedProduct = offer;
        this.RecipientNpcName = "";
        this.RecipientDisplayName = "";
        this.PlayerNote = "";
        this.LastPurchase = null;
        return true;
    }

    public bool SelectProduct(string? productId)
    {
        if (!this.PreviewProduct(productId))
            return false;

        this.Page = WorldCommercePage.Detail;
        return true;
    }

    public void OpenRecipientPicker()
    {
        if (this.selectedProduct is not null)
            this.Page = WorldCommercePage.ChooseRecipient;
    }

    public bool SelectRecipient(string? npcName, string? displayName)
    {
        string name = (npcName ?? "").Trim();
        if (name.Length == 0 || this.selectedProduct is null)
            return false;

        this.RecipientNpcName = name;
        this.RecipientDisplayName = (displayName ?? "").Trim();
        this.Page = WorldCommercePage.Confirm;
        return true;
    }

    public void SetPlayerNote(string? note)
    {
        this.PlayerNote = (note ?? "").Trim();
    }

    public void ShowPurchaseResult(PurchaseResult? result)
    {
        this.LastPurchase = result;
        this.Page = WorldCommercePage.Result;
    }

    public void OpenOrders()
    {
        this.Page = WorldCommercePage.Orders;
    }

    public void OpenKnowledge()
    {
        if (this.selectedProduct is not null)
            this.Page = WorldCommercePage.Knowledge;
    }

    public void Back()
    {
        this.Page = this.Page switch
        {
            WorldCommercePage.Detail => WorldCommercePage.Browse,
            WorldCommercePage.ChooseRecipient => WorldCommercePage.Detail,
            WorldCommercePage.Confirm => WorldCommercePage.ChooseRecipient,
            WorldCommercePage.Knowledge => WorldCommercePage.Detail,
            WorldCommercePage.Result => WorldCommercePage.Browse,
            _ => WorldCommercePage.Browse
        };
    }
}