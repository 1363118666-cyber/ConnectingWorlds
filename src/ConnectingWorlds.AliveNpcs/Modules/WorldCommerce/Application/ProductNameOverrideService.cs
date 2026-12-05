using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

public enum ProductNameOverrideStatus
{
    Saved = 0,
    Cleared = 1,
    Invalid = 2,
    PersistenceFailed = 3
}

public readonly record struct ProductNameOverrideResult(ProductNameOverrideStatus Status);

/// <summary>Per-save display-name overrides owned by World Commerce, separate from knowledge.</summary>
public static class ProductNameOverrideService
{
    public static string Resolve(WorldCommerceSaveData? state, string? productId, string? officialName)
    {
        return Resolve(state?.ProductNameOverrides, productId, officialName);
    }

    public static string Resolve(
        IReadOnlyDictionary<string, string>? overrides,
        string? productId,
        string? officialName)
    {
        string id = (productId ?? "").Trim();
        if (id.Length > 0
            && overrides is not null
            && overrides.TryGetValue(id, out string? custom)
            && !string.IsNullOrWhiteSpace(custom))
        {
            return ProductNameRules.Normalize(custom);
        }

        return ProductNameRules.NormalizeOfficial(officialName);
    }

    public static bool HasOverride(WorldCommerceSaveData? state, string? productId)
    {
        string id = (productId ?? "").Trim();
        return id.Length > 0
            && state?.ProductNameOverrides is not null
            && state.ProductNameOverrides.TryGetValue(id, out string? custom)
            && !string.IsNullOrWhiteSpace(custom);
    }

    public static ProductNameOverrideResult Set(
        WorldCommerceSaveData? state,
        string? productId,
        string? officialName,
        string? customName,
        Func<bool>? persist)
    {
        if (state is null || persist is null)
            return new ProductNameOverrideResult(ProductNameOverrideStatus.Invalid);

        string id = (productId ?? "").Trim();
        if (id.Length == 0)
            return new ProductNameOverrideResult(ProductNameOverrideStatus.Invalid);

        state.ProductNameOverrides ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string normalized = ProductNameRules.Normalize(customName);
        string rawCustom = ProductNameRules.NormalizeOfficial(customName);
        string official = ProductNameRules.NormalizeOfficial(officialName);
        bool hadPrevious = state.ProductNameOverrides.TryGetValue(id, out string? previous);

        if (rawCustom.Length == 0 || string.Equals(rawCustom, official, StringComparison.OrdinalIgnoreCase))
        {
            state.ProductNameOverrides.Remove(id);
            if (!persist())
            {
                Restore(state, id, hadPrevious, previous);
                return new ProductNameOverrideResult(ProductNameOverrideStatus.PersistenceFailed);
            }

            return new ProductNameOverrideResult(ProductNameOverrideStatus.Cleared);
        }

        state.ProductNameOverrides[id] = normalized;
        if (!persist())
        {
            Restore(state, id, hadPrevious, previous);
            return new ProductNameOverrideResult(ProductNameOverrideStatus.PersistenceFailed);
        }

        return new ProductNameOverrideResult(ProductNameOverrideStatus.Saved);
    }

    private static void Restore(WorldCommerceSaveData state, string productId, bool hadPrevious, string? previous)
    {
        if (hadPrevious && !string.IsNullOrWhiteSpace(previous))
            state.ProductNameOverrides[productId] = previous;
        else
            state.ProductNameOverrides.Remove(productId);
    }
}