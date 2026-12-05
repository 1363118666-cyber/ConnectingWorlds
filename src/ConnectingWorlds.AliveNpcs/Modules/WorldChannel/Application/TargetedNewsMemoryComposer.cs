using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Builds one private memory from code-owned facts and localized templates.</summary>
internal static class TargetedNewsMemoryComposer
{
    public const int MaxMemoryChars = 500;

    public static string Build(
        TargetedNewsAudiencePlan? plan,
        TargetedNewsAudienceRecipient? recipient,
        string locationName,
        string effectMemoryFact,
        string anchorDisplayName,
        WorldChannelContentCatalog content,
        string? fallbackFact = null,
        string? headline = null,
        string? effectDisplayText = null)
    {
        if (plan is null || recipient is null || content is null)
            return "";

        string location = (locationName ?? "").Trim();
        string headlineText = (headline ?? "").Trim();
        if (headlineText.Length == 0)
            headlineText = (fallbackFact ?? "").Trim();

        var factParts = new List<string>();
        AddFactPart(factParts, headlineText);
        AddFactPart(factParts, effectMemoryFact);
        AddFactPart(factParts, effectDisplayText);
        string factText = string.Join(" ", factParts);
        if (factText.Length == 0)
            return "";

        string fact = Render(
            content.GetTargetedNewsTemplate("fact"),
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["location"] = location,
                ["effect"] = factText
            }) ?? (location.Length > 0 ? location + ": " + factText : factText);

        if (fact.Length == 0)
            return "";

        string interestId = plan.MatchedInterestTags.FirstOrDefault() ?? "";
        string interest = content.GetTargetedNewsInterestLabel(interestId);
        string anchor = string.IsNullOrWhiteSpace(anchorDisplayName)
            ? plan.AnchorNpcName
            : anchorDisplayName.Trim();

        string templateKey = recipient.Role == TargetedNewsAudienceRole.CircleMember
            ? "member"
            : recipient.Role == TargetedNewsAudienceRole.Solo
                ? "solo"
                : "anchor";
        string? rendered = Render(
            content.GetTargetedNewsTemplate(templateKey),
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["fact"] = fact,
                ["interest"] = interest,
                ["anchor"] = anchor
            });

        return Truncate(string.IsNullOrWhiteSpace(rendered) ? fact : rendered);
    }

    private static void AddFactPart(List<string> parts, string? value)
    {
        string text = (value ?? "").Trim();
        if (text.Length == 0)
            return;
        if (parts.Any(part => string.Equals(part, text, StringComparison.OrdinalIgnoreCase)))
            return;
        parts.Add(text);
    }
    private static string? Render(string? template, IReadOnlyDictionary<string, string> tokens)
    {
        string? rendered = PromptTemplateRenderer.Render(template, tokens);
        return string.IsNullOrWhiteSpace(rendered) ? null : rendered.Trim();
    }

    private static string Truncate(string text)
    {
        string value = (text ?? "").Trim();
        if (value.Length <= MaxMemoryChars)
            return value;
        return value[..(MaxMemoryChars - 1)].TrimEnd() + "…";
    }
}