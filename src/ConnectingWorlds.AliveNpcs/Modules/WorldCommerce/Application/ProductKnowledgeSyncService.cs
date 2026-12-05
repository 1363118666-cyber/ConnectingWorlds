using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

public enum ProductKnowledgeSyncStatus
{
    Completed = 0,
    Unavailable = 1
}

public sealed class ProductKnowledgeSyncResult
{
    public ProductKnowledgeSyncStatus Status { get; init; }
    public int Added { get; init; }
    public int Updated { get; init; }
    public int Skipped { get; init; }
    public int Failed { get; init; }
}

/// <summary>Adds missing commerce knowledge and safely upgrades untouched presets.</summary>
public static class ProductKnowledgeSyncService
{
    public static ProductKnowledgeSyncResult Sync(
        ProductCatalog? catalog,
        string? locale,
        IWorldKnowledgeEntryBridge? bridge)
    {
        if (catalog is null || bridge is null)
            return new ProductKnowledgeSyncResult { Status = ProductKnowledgeSyncStatus.Unavailable };

        if (!bridge.IsAvailable)
            return new ProductKnowledgeSyncResult { Status = ProductKnowledgeSyncStatus.Unavailable };

        int added = 0;
        int updated = 0;
        int skipped = 0;
        int failed = 0;
        foreach (ProductOffer baseline in catalog.Products)
        {
            ProductOffer offer = catalog.TryGet(baseline.Definition.ProductId, locale ?? "", out ProductOffer? localized)
                && localized is not null
                ? localized
                : baseline;
            WorldKnowledgeBridgeEntry entry = ProductKnowledgeMapper.FromOffer(offer, locale);
            if (entry.Id.Length == 0)
            {
                failed++;
                continue;
            }

            try
            {
                WorldKnowledgeBridgeEntry? existing = bridge.GetEntry(entry.Id);
                if (existing is not null)
                {
                    if (!TryUpgradePreset(
                            existing,
                            entry,
                            offer.Content.PreviousKnowledgeSummaries,
                            out WorldKnowledgeBridgeEntry upgraded))
                    {
                        skipped++;
                        continue;
                    }

                    WorldKnowledgeBridgeSaveResult upgradedResult = bridge.SaveEntry(upgraded);
                    if (upgradedResult.Status == WorldKnowledgeBridgeSaveStatus.Saved)
                        updated++;
                    else
                        failed++;
                    continue;
                }

                WorldKnowledgeBridgeSaveResult saved = bridge.SaveEntry(entry);
                if (saved.Status == WorldKnowledgeBridgeSaveStatus.Saved)
                    added++;
                else
                    failed++;
            }
            catch
            {
                failed++;
            }
        }

        return new ProductKnowledgeSyncResult
        {
            Status = ProductKnowledgeSyncStatus.Completed,
            Added = added,
            Updated = updated,
            Skipped = skipped,
            Failed = failed
        };
    }

    private static bool TryUpgradePreset(
        WorldKnowledgeBridgeEntry existing,
        WorldKnowledgeBridgeEntry incoming,
        IEnumerable<string>? previousSummaries,
        out WorldKnowledgeBridgeEntry upgraded)
    {
        upgraded = existing;
        if (!string.Equals(existing.SourcePresetId, ProductKnowledgeMapper.SourcePresetId, StringComparison.OrdinalIgnoreCase)
            || existing.SourcePresetVersion >= incoming.SourcePresetVersion)
        {
            return false;
        }

        string existingContent = (existing.Content ?? "").Trim();
        if (existingContent.Length == 0)
            return false;

        bool untouched = false;
        foreach (string legacy in previousSummaries ?? Array.Empty<string>())
        {
            if (string.Equals(existingContent, (legacy ?? "").Trim(), StringComparison.Ordinal))
            {
                untouched = true;
                break;
            }
        }

        if (!untouched)
            return false;

        upgraded = existing.Clone();
        upgraded.Title = incoming.Title;
        upgraded.Content = incoming.Content;
        upgraded.SourcePresetId = ProductKnowledgeMapper.SourcePresetId;
        upgraded.SourceLocale = incoming.SourceLocale;
        upgraded.SourcePresetVersion = incoming.SourcePresetVersion;
        return true;
    }
}