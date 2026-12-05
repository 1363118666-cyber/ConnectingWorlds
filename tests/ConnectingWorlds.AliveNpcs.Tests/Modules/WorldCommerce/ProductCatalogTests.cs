using System.Collections.Generic;
using System.Linq;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class ProductCatalogTests
{
    [Fact]
    public void Create_AllowsAnEmptyCatalog()
    {
        ProductCatalog catalog = ProductCatalog.Create(
            new ProductCatalogData(),
            new WorldCommerceContentData(),
            new Dictionary<string, WorldCommerceContentData>());

        Assert.Empty(catalog.Products);
        Assert.Empty(catalog.Errors);
    }

    [Fact]
    public void Create_ExposesValidUniqueCategoriesInCatalogOrder()
    {
        var data = new ProductCatalogData
        {
            Categories = new List<string> { "gift", " GIFT ", "", "adventure" }
        };

        ProductCatalog catalog = ProductCatalog.Create(
            data,
            new WorldCommerceContentData(),
            new Dictionary<string, WorldCommerceContentData>());

        Assert.Equal(new[] { "gift", "adventure" }, catalog.Categories);
    }

    [Fact]
    public void Create_RejectsInvalidDefinitionsButKeepsValidProducts()
    {
        ProductCatalogData data = Data(
            Product("good", "gift", 100, 1, 7),
            Product("duplicate", "gift", 100, 1, 7),
            Product("duplicate", "gift", 200, 1, 7),
            Product("price", "gift", 0, 1, 7),
            Product("delivery", "gift", 100, 0, 7),
            Product("retention", "gift", 100, 1, 0),
            Product("category", "missing", 100, 1, 7));

        ProductCatalog catalog = ProductCatalog.Create(
            data,
            Content("good", "duplicate", "price", "delivery", "retention", "category"),
            new Dictionary<string, WorldCommerceContentData>());

        Assert.Single(catalog.Products);
        Assert.Equal("good", catalog.Products[0].Definition.ProductId);
        Assert.NotEmpty(catalog.Errors);
    }

    [Fact]
    public void TryGet_FallsBackToDefaultContentWhenLocaleIsMissing()
    {
        ProductCatalog catalog = ProductCatalog.Create(
            Data(Product("camera", "gift", 1200, 1, 7)),
            Content("camera"),
            new Dictionary<string, WorldCommerceContentData>());

        bool found = catalog.TryGet("camera", "de", out ProductOffer? offer);

        Assert.True(found);
        Assert.NotNull(offer);
        Assert.Equal("Camera", offer!.Content.Name);
        Assert.Equal("en", offer.ContentLocale);
    }

    [Fact]
    public void TryGet_UsesLocalizedContentWhenPresent()
    {
        var localized = new Dictionary<string, WorldCommerceContentData>
        {
            ["zh"] = Content("camera", name: "相机")
        };
        ProductCatalog catalog = ProductCatalog.Create(
            Data(Product("camera", "gift", 1200, 1, 7)),
            Content("camera"),
            localized);

        bool found = catalog.TryGet("camera", "zh", out ProductOffer? offer);

        Assert.True(found);
        Assert.Equal("相机", offer!.Content.Name);
        Assert.Equal("zh", offer.ContentLocale);
    }

    [Fact]
    public void TryGet_FallsBackToDefaultContentWhenLocalizedStyleNameIsMissing()
    {
        var localized = new Dictionary<string, WorldCommerceContentData>
        {
            ["zh"] = Content("camera", name: "相机", styleName: "")
        };
        ProductCatalog catalog = ProductCatalog.Create(
            Data(Product("camera", "gift", 1200, 1, 7)),
            Content("camera"),
            localized);

        bool found = catalog.TryGet("camera", "zh", out ProductOffer? offer);

        Assert.True(found);
        Assert.Equal("Camera", offer!.Content.Name);
        Assert.Equal("Classic", offer.Content.StyleName);
        Assert.Equal("en", offer.ContentLocale);
    }

    [Fact]
    public void Create_ReportsInvalidLocalizedContentAndFallsBackToDefault()
    {
        var localized = new Dictionary<string, WorldCommerceContentData>
        {
            ["zh"] = Content("camera", name: "")
        };
        ProductCatalog catalog = ProductCatalog.Create(
            Data(Product("camera", "gift", 1200, 1, 7)),
            Content("camera"),
            localized);

        Assert.NotEmpty(catalog.Errors);
        Assert.True(catalog.TryGet("camera", "zh", out ProductOffer? offer));
        Assert.Equal("Camera", offer!.Content.Name);
        Assert.Equal("en", offer.ContentLocale);
    }

    [Fact]
    public void TryGet_ReturnsFalseForDisabledOrUnknownProduct()
    {
        ProductDefinition disabled = Product("disabled", "gift", 100, 1, 7);
        disabled.Enabled = false;
        ProductCatalog catalog = ProductCatalog.Create(
            Data(disabled, Product("camera", "gift", 100, 1, 7)),
            Content("disabled", "camera"),
            new Dictionary<string, WorldCommerceContentData>());

        Assert.False(catalog.TryGet("disabled", "en", out _));
        Assert.False(catalog.TryGet("unknown", "en", out _));
    }

    private static ProductCatalogData Data(params ProductDefinition[] products)
    {
        return new ProductCatalogData
        {
            Categories = new List<string> { "gift" },
            Products = products.ToList()
        };
    }

    private static ProductDefinition Product(
        string id,
        string category,
        int price,
        int deliveryDays,
        int retentionDays)
    {
        return new ProductDefinition
        {
            ProductId = id,
            CategoryId = category,
            Price = price,
            DeliveryDays = deliveryDays,
            RetentionDays = retentionDays,
            KnowledgeId = "world-commerce.product." + id,
            Enabled = true,
            IconPath = ""
        };
    }

    private static WorldCommerceContentData Content(params string[] ids)
    {
        return Content(ids, null);
    }

    private static WorldCommerceContentData Content(string id, string? name = null, string? styleName = null)
    {
        return Content(new[] { id }, name, styleName);
    }

    private static WorldCommerceContentData Content(IEnumerable<string> ids, string? name, string? styleName = null)
    {
        var data = new WorldCommerceContentData();
        foreach (string id in ids)
        {
            data.Products[id] = new ProductContent
            {
                Name = name ?? "Camera",
                Description = "A useful camera.",
                StyleName = styleName ?? "Classic",
                KnowledgeSummary = "A light camera for everyday use.",
                KnowledgeTitle = "Camera",
                Keywords = new List<string> { "camera" },
                MemoryTemplate = "{player} gave {npc} {product}, style {style}, price {price}g on {date}. Note: {note}"
            };
        }

        return data;
    }
}