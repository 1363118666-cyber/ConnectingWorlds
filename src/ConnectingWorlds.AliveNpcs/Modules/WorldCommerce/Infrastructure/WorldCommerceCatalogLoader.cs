using System;
using System.Collections.Generic;
using System.Text.Json;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Parses empty or shipped catalog/content JSON without touching game state.</summary>
public static class WorldCommerceCatalogLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static bool TryLoad(
        string? catalogJson,
        string? defaultContentJson,
        IReadOnlyDictionary<string, string>? localizedContentJson,
        out ProductCatalog catalog,
        out IReadOnlyList<string> errors)
    {
        var parsedErrors = new List<string>();
        try
        {
            ProductCatalogData catalogData =
                JsonSerializer.Deserialize<ProductCatalogData>(catalogJson ?? "", Options)
                ?? new ProductCatalogData();
            WorldCommerceContentData defaultContent =
                JsonSerializer.Deserialize<WorldCommerceContentData>(defaultContentJson ?? "", Options)
                ?? new WorldCommerceContentData();
            var localized = new Dictionary<string, WorldCommerceContentData>(StringComparer.OrdinalIgnoreCase);
            foreach ((string locale, string json) in localizedContentJson
                         ?? new Dictionary<string, string>())
            {
                try
                {
                    WorldCommerceContentData? content =
                        JsonSerializer.Deserialize<WorldCommerceContentData>(json ?? "", Options);
                    if (content is not null)
                        localized[locale] = Normalize(content);
                }
                catch (JsonException ex)
                {
                    parsedErrors.Add($"{locale}: {ex.Message}");
                }
            }

            catalog = ProductCatalog.Create(catalogData, Normalize(defaultContent), localized);
            foreach (string catalogError in catalog.Errors)
                parsedErrors.Add(catalogError);
            errors = parsedErrors;
            return true;
        }
        catch (JsonException ex)
        {
            parsedErrors.Add(ex.Message);
            catalog = ProductCatalog.Create(null, null, null);
            errors = parsedErrors;
            return false;
        }
    }

    private static WorldCommerceContentData Normalize(WorldCommerceContentData content)
    {
        var normalized = new WorldCommerceContentData();
        foreach ((string id, ProductContent product) in content.Products ?? new Dictionary<string, ProductContent>())
        {
            if (!string.IsNullOrWhiteSpace(id) && product is not null)
                normalized.Products[id.Trim()] = product;
        }

        return normalized;
    }
}