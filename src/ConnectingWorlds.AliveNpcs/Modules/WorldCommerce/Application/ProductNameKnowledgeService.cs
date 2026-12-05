using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

public enum ProductNameKnowledgeSyncStatus
{
    NotRequested = 0,
    Saved = 1,
    Unavailable = 2,
    Failed = 3
}

public sealed class ProductDisplayNameUpdateResult
{
    public ProductNameOverrideStatus NameStatus { get; init; }
    public ProductNameKnowledgeSyncStatus KnowledgeStatus { get; init; }
}

/// <summary>Coordinates the World Commerce name owner with the World Knowledge keyword owner.</summary>
public static class ProductNameKnowledgeService
{
    public static ProductDisplayNameUpdateResult Save(
        WorldCommerceSaveData? state,
        ProductOffer? offer,
        string? customName,
        IWorldKnowledgeEntryBridge? knowledge,
        Func<bool>? persist)
    {
        if (state is null || offer is null)
        {
            return new ProductDisplayNameUpdateResult
            {
                NameStatus = ProductNameOverrideStatus.Invalid,
                KnowledgeStatus = ProductNameKnowledgeSyncStatus.NotRequested
            };
        }

        ProductNameOverrideResult nameResult = ProductNameOverrideService.Set(
            state,
            offer.Definition.ProductId,
            offer.Content.Name,
            customName,
            persist);
        if (nameResult.Status is not ProductNameOverrideStatus.Saved
            and not ProductNameOverrideStatus.Cleared)
        {
            return new ProductDisplayNameUpdateResult
            {
                NameStatus = nameResult.Status,
                KnowledgeStatus = ProductNameKnowledgeSyncStatus.NotRequested
            };
        }

        if (knowledge is null || !knowledge.IsAvailable)
        {
            return new ProductDisplayNameUpdateResult
            {
                NameStatus = nameResult.Status,
                KnowledgeStatus = ProductNameKnowledgeSyncStatus.Unavailable
            };
        }

        try
        {
            string knowledgeId = (offer.Definition.KnowledgeId ?? "").Trim();
            WorldKnowledgeBridgeEntry? existing = knowledgeId.Length > 0
                ? knowledge.GetEntry(knowledgeId)
                : null;
            WorldKnowledgeBridgeEntry entry = existing?.Clone()
                ?? ProductKnowledgeMapper.FromOffer(offer, offer.ContentLocale);
            var before = new List<string>(entry.Keywords ?? new List<string>());
            entry.SourcePresetId = ProductKnowledgeMapper.SourcePresetId;
            string displayName = ProductNameOverrideService.Resolve(
                state,
                offer.Definition.ProductId,
                offer.Content.Name);
            // Prior display names remain aliases so an older name can still
            // retrieve the same product context. Players can remove any alias
            // they no longer want in the World Knowledge keyword editor.
            entry.Keywords = WorldCommerceKeywordParser.Merge(before, displayName);
            if (existing is not null
                && before.Count == entry.Keywords.Count
                && before.SequenceEqual(entry.Keywords, StringComparer.OrdinalIgnoreCase))
            {
                return new ProductDisplayNameUpdateResult
                {
                    NameStatus = nameResult.Status,
                    KnowledgeStatus = ProductNameKnowledgeSyncStatus.Saved
                };
            }

            WorldKnowledgeBridgeSaveResult saved = knowledge.SaveEntry(entry);
            return new ProductDisplayNameUpdateResult
            {
                NameStatus = nameResult.Status,
                KnowledgeStatus = saved.Status switch
                {
                    WorldKnowledgeBridgeSaveStatus.Saved => ProductNameKnowledgeSyncStatus.Saved,
                    WorldKnowledgeBridgeSaveStatus.Unavailable => ProductNameKnowledgeSyncStatus.Unavailable,
                    _ => ProductNameKnowledgeSyncStatus.Failed
                }
            };
        }
        catch
        {
            return new ProductDisplayNameUpdateResult
            {
                NameStatus = nameResult.Status,
                KnowledgeStatus = ProductNameKnowledgeSyncStatus.Failed
            };
        }
    }
}