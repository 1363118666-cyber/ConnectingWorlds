using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Stable catalog data. Display text lives in the language content layer.</summary>
public sealed class ProductCatalogData
{
    public int SchemaVersion { get; set; }
    public List<string> Categories { get; set; } = new();
    public List<ProductDefinition> Products { get; set; } = new();
}

public sealed class ProductDefinition
{
    public string ProductId { get; set; } = "";
    public string CategoryId { get; set; } = "";
    public int Price { get; set; }
    public string IconPath { get; set; } = "";
    public int DeliveryDays { get; set; }
    public bool Enabled { get; set; } = true;
    public bool MatureContent { get; set; }
    public string KnowledgeId { get; set; } = "";
    public int KnowledgeVersion { get; set; } = 1;
    public string KnowledgeMatchMode { get; set; } = "Any";
    public int RetentionDays { get; set; } = 14;
}

public sealed class WorldCommerceContentData
{
    public Dictionary<string, ProductContent> Products { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);
}

public sealed class ProductContent
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string StyleName { get; set; } = "";
    public string KnowledgeSummary { get; set; } = "";
    public string KnowledgeTitle { get; set; } = "";
    public List<string> Keywords { get; set; } = new();
    public List<string> PreviousKnowledgeSummaries { get; set; } = new();
    public string MemoryTemplate { get; set; } = "";
}

public sealed class ProductOffer
{
    public ProductDefinition Definition { get; init; } = new();
    public ProductContent Content { get; init; } = new();
    public string ContentLocale { get; init; } = "";
}

/// <summary>Validated product catalog with English content as the visible baseline.</summary>
public sealed class ProductCatalog
{
    private readonly Dictionary<string, ProductOffer> defaultOffers;
    private readonly IReadOnlyDictionary<string, WorldCommerceContentData> localizedContent;

    private ProductCatalog(
        Dictionary<string, ProductOffer> defaultOffers,
        IReadOnlyDictionary<string, WorldCommerceContentData> localizedContent,
        IReadOnlyList<string> categories,
        IReadOnlyList<string> errors)
    {
        this.defaultOffers = defaultOffers;
        this.localizedContent = localizedContent;
        this.Categories = categories;
        this.Errors = errors;
        this.Products = defaultOffers.Values
            .OrderBy(offer => offer.Definition.ProductId, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public IReadOnlyList<ProductOffer> Products { get; }
    public IReadOnlyList<string> Categories { get; }
    public IReadOnlyList<string> Errors { get; }

    public static ProductCatalog Create(
        ProductCatalogData? data,
        WorldCommerceContentData? defaultContent,
        IReadOnlyDictionary<string, WorldCommerceContentData>? localizedContent)
    {
        data ??= new ProductCatalogData();
        defaultContent ??= new WorldCommerceContentData();
        localizedContent ??= new Dictionary<string, WorldCommerceContentData>();

        var categoryList = new List<string>();
        var categorySeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string? rawCategory in data.Categories ?? new List<string>())
        {
            string category = (rawCategory ?? "").Trim();
            if (category.Length > 0 && categorySeen.Add(category))
                categoryList.Add(category);
        }

        var categories = new HashSet<string>(categoryList, StringComparer.OrdinalIgnoreCase);
        var offers = new Dictionary<string, ProductOffer>(StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();
        var duplicateIds = new HashSet<string>(
            (data.Products ?? new List<ProductDefinition>())
                .Where(product => product is not null && !string.IsNullOrWhiteSpace(product.ProductId))
                .GroupBy(product => product.ProductId.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key),
            StringComparer.OrdinalIgnoreCase);

        foreach (ProductDefinition? raw in data.Products ?? new List<ProductDefinition>())
        {
            if (raw is null)
            {
                errors.Add("Null product definition.");
                continue;
            }

            ProductDefinition definition = Clone(raw);
            if (duplicateIds.Contains((definition.ProductId ?? "").Trim()))
            {
                errors.Add($"{definition.ProductId}: duplicate product ID.");
                continue;
            }
            if (!ValidateDefinition(definition, categories, out string error))
            {
                errors.Add($"{definition.ProductId}: {error}");
                continue;
            }

            string productId = definition.ProductId ?? "";
            if (!defaultContent.Products.TryGetValue(productId, out ProductContent? content)
                || !IsValidContent(content))
            {
                errors.Add($"{definition.ProductId}: missing or invalid default content.");
                continue;
            }

            if (!definition.Enabled)
                continue;

            offers[productId] = new ProductOffer
            {
                Definition = definition,
                Content = Clone(content),
                ContentLocale = "en"
            };
        }

        var validatedLocalized = new Dictionary<string, WorldCommerceContentData>(StringComparer.OrdinalIgnoreCase);
        foreach ((string locale, WorldCommerceContentData contentData) in localizedContent)
        {
            var validated = new WorldCommerceContentData();
            foreach ((string productId, ProductContent content) in contentData.Products ?? new Dictionary<string, ProductContent>())
            {
                if (IsValidContent(content))
                {
                    validated.Products[productId] = Clone(content);
                }
                else
                {
                    errors.Add($"{locale}/{productId}: invalid localized content.");
                }
            }

            validatedLocalized[locale] = validated;
        }

        return new ProductCatalog(offers, validatedLocalized, categoryList, errors);
    }

    public bool TryGet(string productId, string locale, out ProductOffer? offer)
    {
        offer = null;
        string id = (productId ?? "").Trim();
        if (id.Length == 0 || !this.defaultOffers.TryGetValue(id, out ProductOffer? baseline))
            return false;

        WorldCommerceContentData? content = ResolveContent(locale);
        if (content is not null
            && content.Products.TryGetValue(id, out ProductContent? localized)
            && IsValidContent(localized))
        {
            offer = new ProductOffer
            {
                Definition = Clone(baseline.Definition),
                Content = Clone(localized),
                ContentLocale = NormalizeLocale(locale)
            };
            return true;
        }

        offer = new ProductOffer
        {
            Definition = Clone(baseline.Definition),
            Content = Clone(baseline.Content),
            ContentLocale = baseline.ContentLocale
        };
        return true;
    }

    private WorldCommerceContentData? ResolveContent(string locale)
    {
        string normalized = NormalizeLocale(locale);
        if (normalized.Length == 0)
            return null;

        if (this.localizedContent.TryGetValue(normalized, out WorldCommerceContentData? exact))
            return exact;

        string language = normalized.Split('-')[0];
        return this.localizedContent.TryGetValue(language, out WorldCommerceContentData? main)
            ? main
            : null;
    }

    private static bool ValidateDefinition(
        ProductDefinition definition,
        HashSet<string> categories,
        out string error)
    {
        definition.ProductId = (definition.ProductId ?? "").Trim();
        definition.CategoryId = (definition.CategoryId ?? "").Trim();
        definition.KnowledgeId = (definition.KnowledgeId ?? "").Trim();
        string matchMode = (definition.KnowledgeMatchMode ?? "Any").Trim();
        if (string.Equals(matchMode, "All", StringComparison.OrdinalIgnoreCase))
            definition.KnowledgeMatchMode = "All";
        else if (string.Equals(matchMode, "Any", StringComparison.OrdinalIgnoreCase))
            definition.KnowledgeMatchMode = "Any";
        else
        {
            error = "knowledge match mode must be Any or All.";
            return false;
        }

        if (definition.ProductId.Length == 0)
        {
            error = "empty product ID.";
            return false;
        }

        if (definition.CategoryId.Length == 0 || !categories.Contains(definition.CategoryId))
        {
            error = "unknown category.";
            return false;
        }

        if (definition.Price <= 0)
        {
            error = "price must be positive.";
            return false;
        }

        if (definition.DeliveryDays is < 1 or > 7)
        {
            error = "delivery days must be between 1 and 7.";
            return false;
        }

        if (definition.RetentionDays is < 1 or > 60)
        {
            error = "retention days must be between 1 and 60.";
            return false;
        }

        if (definition.KnowledgeId.Length == 0)
        {
            error = "empty knowledge ID.";
            return false;
        }

        error = "";
        return true;
    }

    private static bool IsValidContent(ProductContent? content)
    {
        return content is not null
            && !string.IsNullOrWhiteSpace(content.Name)
            && !string.IsNullOrWhiteSpace(content.Description)
            && !string.IsNullOrWhiteSpace(content.StyleName)
            && !string.IsNullOrWhiteSpace(content.KnowledgeSummary)
            && !string.IsNullOrWhiteSpace(content.KnowledgeTitle)
            && (content.Keywords?.Any(keyword => !string.IsNullOrWhiteSpace(keyword)) ?? false)
            && !string.IsNullOrWhiteSpace(content.MemoryTemplate);
    }

    private static string NormalizeLocale(string? locale)
    {
        return (locale ?? "").Trim().Replace('_', '-');
    }

    private static ProductDefinition Clone(ProductDefinition definition)
    {
        return new ProductDefinition
        {
            ProductId = definition.ProductId,
            CategoryId = definition.CategoryId,
            Price = definition.Price,
            IconPath = definition.IconPath,
            DeliveryDays = definition.DeliveryDays,
            Enabled = definition.Enabled,
            MatureContent = definition.MatureContent,
            KnowledgeId = definition.KnowledgeId,
            KnowledgeVersion = definition.KnowledgeVersion,
            KnowledgeMatchMode = definition.KnowledgeMatchMode,
            RetentionDays = definition.RetentionDays
        };
    }

    private static ProductContent Clone(ProductContent content)
    {
        return new ProductContent
        {
            Name = content.Name,
            Description = content.Description,
            StyleName = content.StyleName,
            KnowledgeSummary = content.KnowledgeSummary,
            KnowledgeTitle = content.KnowledgeTitle,
            Keywords = new List<string>(content.Keywords ?? new List<string>()),
            PreviousKnowledgeSummaries = new List<string>(content.PreviousKnowledgeSummaries ?? new List<string>()),
            MemoryTemplate = content.MemoryTemplate
        };
    }
}