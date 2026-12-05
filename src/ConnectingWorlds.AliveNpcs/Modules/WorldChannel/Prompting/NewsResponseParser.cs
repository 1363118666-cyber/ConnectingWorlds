using System;
using System.Text.Json;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed record NewsResponse(string Headline, string Body);

internal static class NewsResponseParser
{
    public static NewsResponse? Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        string text = raw.Trim();
        int start = text.IndexOf('{');
        int end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
            return null;

        try
        {
            using JsonDocument document = JsonDocument.Parse(text[start..(end + 1)]);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("headline", out JsonElement headlineElement)
                || !root.TryGetProperty("body", out JsonElement bodyElement))
            {
                return null;
            }

            string headline = (headlineElement.GetString() ?? "").Trim();
            string body = (bodyElement.GetString() ?? "").Trim();
            return headline.Length == 0 || body.Length == 0
                ? null
                : new NewsResponse(headline, body);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
