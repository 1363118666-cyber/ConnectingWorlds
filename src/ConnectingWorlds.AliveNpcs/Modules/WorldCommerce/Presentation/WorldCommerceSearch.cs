using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Locale-neutral substring search for commerce products and recipients.</summary>
public static class WorldCommerceSearch
{
    public static IReadOnlyList<ProductOffer> FilterProducts(
        IEnumerable<ProductOffer>? products,
        string? query,
        Func<ProductOffer, string?>? currentDisplayName)
    {
        string[] terms = ParseTerms(query);
        if (terms.Length == 0)
            return (products ?? Enumerable.Empty<ProductOffer>()).ToArray();

        return (products ?? Enumerable.Empty<ProductOffer>())
            .Where(product =>
            {
                string haystack = string.Join(
                    "\n",
                    currentDisplayName?.Invoke(product) ?? "",
                    product?.Content?.Name ?? "",
                    string.Join("\n", product?.Content?.Keywords ?? new List<string>()));
                return MatchesAll(haystack, terms);
            })
            .ToArray();
    }

    public static IReadOnlyList<CommerceRecipient> FilterRecipients(
        IEnumerable<CommerceRecipient>? recipients,
        string? query)
    {
        string[] terms = ParseTerms(query);
        if (terms.Length == 0)
            return (recipients ?? Enumerable.Empty<CommerceRecipient>()).ToArray();

        return (recipients ?? Enumerable.Empty<CommerceRecipient>())
            .Where(recipient => MatchesAll(
                (recipient.DisplayName ?? "") + "\n" + (recipient.NpcName ?? ""),
                terms))
            .ToArray();
    }

    private static string[] ParseTerms(string? query)
    {
        return (query ?? "")
            .Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(term => term.Trim())
            .Where(term => term.Length > 0)
            .ToArray();
    }

    private static bool MatchesAll(string haystack, IEnumerable<string> terms)
    {
        return terms.All(term => haystack.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}