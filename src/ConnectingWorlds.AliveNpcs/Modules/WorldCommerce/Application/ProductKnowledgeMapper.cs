using System;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Maps a commerce product into the World Knowledge owner's DTO.</summary>
public static class ProductKnowledgeMapper
{
    public const string SourcePresetId = WorldKnowledgeBridgeSources.Commerce;

    public static WorldKnowledgeBridgeEntry FromOffer(ProductOffer? offer, string? locale)
    {
        if (offer is null)
            return new WorldKnowledgeBridgeEntry();

        string productId = (offer.Definition.ProductId ?? "").Trim();
        string knowledgeId = (offer.Definition.KnowledgeId ?? "").Trim();
        if (knowledgeId.Length == 0 && productId.Length > 0)
            knowledgeId = "world-commerce.product." + productId;

        return new WorldKnowledgeBridgeEntry
        {
            Id = knowledgeId,
            Title = (offer.Content.KnowledgeTitle ?? offer.Content.Name ?? "").Trim(),
            Content = (offer.Content.KnowledgeSummary ?? "").Trim(),
            Keywords = new System.Collections.Generic.List<string>(offer.Content.Keywords ?? new()),
            MatchMode = string.Equals(offer.Definition.KnowledgeMatchMode, "All", StringComparison.OrdinalIgnoreCase)
                ? WorldKnowledgeBridgeMatchMode.All
                : WorldKnowledgeBridgeMatchMode.Any,
            Enabled = true,
            Priority = 0,
            TargetNpcNames = new System.Collections.Generic.List<string>(),
            MaxChars = WorldKnowledgeBridgeEntry.DefaultMaxChars,
            SourcePresetId = SourcePresetId,
            SourcePresetVersion = Math.Max(1, offer.Definition.KnowledgeVersion),
            SourceLocale = !string.IsNullOrWhiteSpace(offer.ContentLocale)
                ? offer.ContentLocale.Trim()
                : (locale ?? "").Trim()
        };
    }
}