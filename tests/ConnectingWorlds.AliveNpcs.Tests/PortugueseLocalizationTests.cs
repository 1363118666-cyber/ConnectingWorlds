using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class PortugueseLocalizationTests
{
    private static readonly Regex Placeholder = new(@"\{\{([^{}]+)\}\}", RegexOptions.Compiled);
    private static readonly Regex Cjk = new(@"[\u3400-\u9fff]", RegexOptions.Compiled);

    [Fact]
    public void PortugueseUiTranslations_HaveSameKeysPlaceholdersAndNoEmptyValues()
    {
        Dictionary<string, string> english = ReadStringMap("i18n", "default.json");
        string path = RepoPath("i18n", "pt.json");
        Assert.True(File.Exists(path), $"Missing Portuguese translation file: {path}");
        Dictionary<string, string> portuguese = ReadStringMap("i18n", "pt.json");

        Assert.Equal(
            english.Keys.OrderBy(key => key, StringComparer.Ordinal),
            portuguese.Keys.OrderBy(key => key, StringComparer.Ordinal));

        foreach ((string key, string englishValue) in english)
        {
            string portugueseValue = portuguese[key];
            Assert.False(string.IsNullOrWhiteSpace(portugueseValue), key);
            Assert.Equal(Placeholders(englishValue), Placeholders(portugueseValue));
        }

        Assert.Equal("世界商贸", ReadStringMap("i18n", "zh.json")["world-knowledge.source.world-commerce"]);
        Assert.Equal(", ", portuguese["world-tv.settings.topics-separator"]);
        Assert.False(string.IsNullOrWhiteSpace(portuguese["world-tv.cadence.random_daily"]));
    }

    [Fact]
    public void PortugueseWorldChannelContent_HasSameStructureAndNoBlankValues()
    {
        using JsonDocument english = ReadJson("world-channel", "content", "default", "world_channel.json");
        string path = RepoPath("assets", "world-channel", "content", "pt", "world_channel.json");
        Assert.True(File.Exists(path), $"Missing Portuguese world-channel content: {path}");
        using JsonDocument portuguese = ReadJson("world-channel", "content", "pt", "world_channel.json");

        Assert.Equal(LeafPaths(english.RootElement), LeafPaths(portuguese.RootElement));
        Assert.DoesNotContain(
            EnumerateStrings(portuguese.RootElement),
            value => string.IsNullOrWhiteSpace(value));
        Assert.DoesNotContain(
            EnumerateStrings(portuguese.RootElement),
            value => Cjk.IsMatch(value));
    }

    [Fact]
    public void PortugueseWorldCommerceContent_HasCatalogProductsAndRequiredFields()
    {
        using JsonDocument catalog = ReadJson("world-commerce", "data", "catalog.json");
        using JsonDocument english = ReadJson("world-commerce", "content", "default", "world_commerce.json");
        string path = RepoPath("assets", "world-commerce", "content", "pt", "world_commerce.json");
        Assert.True(File.Exists(path), $"Missing Portuguese world-commerce content: {path}");
        using JsonDocument portuguese = ReadJson("world-commerce", "content", "pt", "world_commerce.json");

        HashSet<string> catalogIds = catalog.RootElement.GetProperty("Products")
            .EnumerateArray()
            .Select(product => product.GetProperty("ProductId").GetString() ?? "")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> englishIds = english.RootElement.GetProperty("Products")
            .EnumerateObject()
            .Select(product => product.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> portugueseIds = portuguese.RootElement.GetProperty("Products")
            .EnumerateObject()
            .Select(product => product.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.Equal(catalogIds.OrderBy(id => id), englishIds.OrderBy(id => id));
        Assert.Equal(catalogIds.OrderBy(id => id), portugueseIds.OrderBy(id => id));

        foreach (string productId in catalogIds)
        {
            JsonElement product = portuguese.RootElement.GetProperty("Products").GetProperty(productId);
            foreach (string field in new[] { "Name", "Description", "StyleName", "KnowledgeSummary", "KnowledgeTitle", "MemoryTemplate" })
                Assert.False(string.IsNullOrWhiteSpace(product.GetProperty(field).GetString()), $"{productId}.{field}");
            Assert.NotEmpty(product.GetProperty("Keywords").EnumerateArray());
        }
    }

    [Theory]
    [InlineData("zh")]
    [InlineData("pt")]
    public void LocalizedCommerceContent_PreservesEnglishGenericKeywordAliases(string locale)
    {
        using JsonDocument english = ReadJson("world-commerce", "content", "default", "world_commerce.json");
        using JsonDocument localized = ReadJson("world-commerce", "content", locale, "world_commerce.json");

        foreach (JsonProperty product in english.RootElement.GetProperty("Products").EnumerateObject())
        {
            HashSet<string> englishAliases = product.Value.GetProperty("Keywords")
                .EnumerateArray()
                .Select(keyword => keyword.GetString() ?? "")
                .Where(keyword => keyword.Length > 0 && keyword.All(ch => ch <= 0x7F))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            HashSet<string> localizedAliases = localized.RootElement.GetProperty("Products")
                .GetProperty(product.Name)
                .GetProperty("Keywords")
                .EnumerateArray()
                .Select(keyword => keyword.GetString() ?? "")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            Assert.All(englishAliases, alias => Assert.Contains(alias, localizedAliases, StringComparer.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void PortugueseCommerceMemoryTemplatesUseMatchingProductArticles()
    {
        using JsonDocument portuguese = ReadJson("world-commerce", "content", "pt", "world_commerce.json");
        JsonElement products = portuguese.RootElement.GetProperty("Products");

        foreach (string id in new[]
        {
            "film.sunmill-400",
            "album.bramble-bay-travel",
            "frame.alder-ember-walnut",
            "haircomb.nightwing-n1",
            "knifeset.grain-gouge-w3",
            "book.little-lantern-b1",
            "telescope.starstring-t1",
            "beadstrand.tide-tassel-s2",
            "guitar.juniper-string-g1",
            "model.nightshift-m2"
        })
        {
            string template = products.GetProperty(id).GetProperty("MemoryTemplate").GetString() ?? "";
            Assert.Contains("um {product}", template);
            Assert.DoesNotContain("uma {product}", template);
        }

        foreach (string id in new[]
        {
            "camera.morrow-vale-m2",
            "dagger.violet-vein-a2",
            "flute.nightingale-f1",
            "barbell.ironfield-b2"
        })
        {
            string template = products.GetProperty(id).GetProperty("MemoryTemplate").GetString() ?? "";
            Assert.Contains("uma {product}", template);
        }
    }

    [Fact]
    public void PortugueseWorldKnowledgePreset_HasSameStructureAndNoBlankValues()
    {
        using JsonDocument english = ReadJson("world-knowledge", "presets", "default", "world_channel_locations.json");
        string path = RepoPath("assets", "world-knowledge", "presets", "pt", "world_channel_locations.json");
        Assert.True(File.Exists(path), $"Missing Portuguese World Knowledge preset: {path}");
        using JsonDocument portuguese = ReadJson("world-knowledge", "presets", "pt", "world_channel_locations.json");

        Assert.Equal(LeafPaths(english.RootElement), LeafPaths(portuguese.RootElement));
        Assert.DoesNotContain(
            EnumerateStrings(portuguese.RootElement),
            value => string.IsNullOrWhiteSpace(value));
        Assert.DoesNotContain(
            EnumerateStrings(portuguese.RootElement),
            value => Cjk.IsMatch(value));
    }

    private static string[] Placeholders(string value)
    {
        return Placeholder.Matches(value)
            .Select(match => match.Groups[1].Value)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }

    private static HashSet<string> LeafPaths(JsonElement element)
    {
        var paths = new HashSet<string>(StringComparer.Ordinal);
        AddLeafPaths(element, "", paths);
        return paths;
    }

    private static void AddLeafPaths(JsonElement element, string prefix, HashSet<string> paths)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
                AddLeafPaths(property.Value, prefix.Length == 0 ? property.Name : prefix + "." + property.Name, paths);
            return;
        }

        if (element.ValueKind == JsonValueKind.Array)
        {
            int index = 0;
            foreach (JsonElement item in element.EnumerateArray())
                AddLeafPaths(item, prefix + "[" + index++ + "]", paths);
            return;
        }

        paths.Add(prefix);
    }

    private static IEnumerable<string> EnumerateStrings(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            yield return element.GetString() ?? "";
            yield break;
        }

        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in element.EnumerateArray())
            foreach (string value in EnumerateStrings(item))
                yield return value;
            yield break;
        }

        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            foreach (string value in EnumerateStrings(property.Value))
                yield return value;
        }
    }

    private static Dictionary<string, string> ReadStringMap(params string[] relativeParts)
    {
        using JsonDocument json = JsonDocument.Parse(File.ReadAllText(RepoPath(relativeParts)));
        return json.RootElement.EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetString() ?? "");
    }

    private static JsonDocument ReadJson(params string[] relativeParts)
    {
        string[] assetParts = new[] { "assets" }.Concat(relativeParts).ToArray();
        return JsonDocument.Parse(File.ReadAllText(RepoPath(assetParts)));
    }

    private static string RepoPath(params string[] relativeParts)
    {
        string[] withSource = new[] { "src", "ConnectingWorlds.AliveNpcs" }
            .Concat(relativeParts)
            .ToArray();
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(new[] { directory.FullName }.Concat(withSource).ToArray());
            if (File.Exists(candidate))
                return candidate;
            directory = directory.Parent;
        }

        return Path.Combine(new[] { AppContext.BaseDirectory }.Concat(withSource).ToArray());
    }
}
