using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldChannelLongContentLocalizationTests
{
    private static readonly Regex Cjk = new(@"[\u3400-\u9fff]", RegexOptions.Compiled);

    [Fact]
    public void ContentFiles_MatchCoreStableIdsInBothLanguages()
    {
        using JsonDocument locations = ReadJson("world-channel", "data", "world_locations.json");
        using JsonDocument effects = ReadJson("world-channel", "data", "effect_catalog.json");
        using JsonDocument bindings = ReadJson("world-channel", "data", "location_effect_bindings.json");
        using JsonDocument defaultContent = ReadJson("world-channel", "content", "default", "world_channel.json");
        using JsonDocument chineseContent = ReadJson("world-channel", "content", "zh", "world_channel.json");

        Dictionary<string, ContentLocationIds> coreLocations = ReadCoreLocations(locations.RootElement);
        Dictionary<string, ContentLocationIds> defaultLocations = ReadContentLocations(defaultContent.RootElement);
        Dictionary<string, ContentLocationIds> chineseLocations = ReadContentLocations(chineseContent.RootElement);

        Assert.Equal(new[] { "calico_desert", "fern_islands", "ginger_island", "grampleton", "zuzu_city" },
            coreLocations.Keys.OrderBy(id => id, StringComparer.Ordinal));
        Assert.Equal(5, coreLocations.Count);
        Assert.Equal(24, coreLocations.Values.Sum(location => location.Landmarks.Count));
        Assert.Equal(20, coreLocations.Values.Sum(location => location.Groups.Count));
        Assert.Equal(30, coreLocations.Values.Sum(location => location.Angles.Count));
        AssertSameLocationIds(coreLocations, defaultLocations);
        AssertSameLocationIds(coreLocations, chineseLocations);

        HashSet<string> coreEffects = ReadIds(effects.RootElement.GetProperty("Effects"));
        HashSet<string> defaultEffects = ReadObjectKeys(defaultContent.RootElement.GetProperty("Effects"));
        HashSet<string> chineseEffects = ReadObjectKeys(chineseContent.RootElement.GetProperty("Effects"));
        Assert.Equal(8, coreEffects.Count);
        AssertSameIds(coreEffects, defaultEffects);
        AssertSameIds(coreEffects, chineseEffects);

        HashSet<string> coreBindings = ReadIds(bindings.RootElement.GetProperty("Bindings"));
        HashSet<string> defaultBindings = ReadObjectKeys(defaultContent.RootElement.GetProperty("Bindings"));
        HashSet<string> chineseBindings = ReadObjectKeys(chineseContent.RootElement.GetProperty("Bindings"));
        Assert.Equal(25, coreBindings.Count);
        AssertSameIds(coreBindings, defaultBindings);
        AssertSameIds(coreBindings, chineseBindings);

        HashSet<string> defaultCategories = ReadObjectKeys(defaultContent.RootElement.GetProperty("CategoryLabels"));
        HashSet<string> chineseCategories = ReadObjectKeys(chineseContent.RootElement.GetProperty("CategoryLabels"));
        Assert.Equal(
            new[] { "animal", "artisan", "cooking", "crops", "fish", "minerals" },
            defaultCategories.OrderBy(id => id, StringComparer.Ordinal));
        AssertSameIds(defaultCategories, chineseCategories);
    }

    [Fact]
    public void ContentFiles_DoNotContainBlankTextValues()
    {
        foreach (string locale in new[] { "default", "zh" })
        {
            using JsonDocument content = ReadJson("world-channel", "content", locale, "world_channel.json");
            Assert.DoesNotContain(
                EnumerateStrings(content.RootElement),
                value => string.IsNullOrWhiteSpace(value));
        }
    }

    [Fact]
    public void CoreData_ContainsNoCjkText()
    {
        using JsonDocument locations = ReadJson("world-channel", "data", "world_locations.json");
        using JsonDocument effects = ReadJson("world-channel", "data", "effect_catalog.json");
        using JsonDocument bindings = ReadJson("world-channel", "data", "location_effect_bindings.json");
        using JsonDocument economy = ReadJson("world-channel", "data", "economy_effects.json");

        string[] values = EnumerateStrings(locations.RootElement)
            .Concat(EnumerateStrings(effects.RootElement))
            .Concat(EnumerateStrings(bindings.RootElement))
            .Concat(EnumerateStrings(economy.RootElement))
            .ToArray();

        Assert.DoesNotContain(values, value => Cjk.IsMatch(value));
    }
    [Fact]
    public void DefaultContent_ContainsEnglishTextAndNoCjk()
    {
        using JsonDocument content = ReadJson("world-channel", "content", "default", "world_channel.json");

        string[] cjkValues = EnumerateStrings(content.RootElement)
            .Where(value => Cjk.IsMatch(value))
            .ToArray();

        Assert.Empty(cjkValues);
    }

    [Fact]
    public void ChineseContent_ContainsCjkText()
    {
        using JsonDocument content = ReadJson("world-channel", "content", "zh", "world_channel.json");

        Assert.Contains(
            EnumerateStrings(content.RootElement),
            value => Cjk.IsMatch(value));
    }

    private static void AssertSameLocationIds(
        IReadOnlyDictionary<string, ContentLocationIds> expected,
        IReadOnlyDictionary<string, ContentLocationIds> actual)
    {
        AssertSameIds(expected.Keys, actual.Keys);
        foreach ((string locationId, ContentLocationIds expectedIds) in expected)
        {
            ContentLocationIds actualIds = actual[locationId];
            AssertSameIds(expectedIds.Landmarks, actualIds.Landmarks);
            AssertSameIds(expectedIds.Groups, actualIds.Groups);
            AssertSameIds(expectedIds.Angles, actualIds.Angles);
        }
    }

    private static void AssertSameIds(IEnumerable<string> expected, IEnumerable<string> actual)
    {
        string[] expectedIds = expected.OrderBy(id => id, StringComparer.Ordinal).ToArray();
        string[] actualIds = actual.OrderBy(id => id, StringComparer.Ordinal).ToArray();
        Assert.Equal(expectedIds, actualIds);
    }

    private static Dictionary<string, ContentLocationIds> ReadCoreLocations(JsonElement root)
    {
        var result = new Dictionary<string, ContentLocationIds>(StringComparer.OrdinalIgnoreCase);
        foreach (JsonElement location in root.EnumerateArray())
        {
            string id = location.GetProperty("Id").GetString() ?? "";
            result[id] = new ContentLocationIds(
                ReadIds(location.GetProperty("Landmarks")),
                ReadIds(location.GetProperty("Groups")),
                ReadIds(location.GetProperty("NewsAngles")));
        }

        return result;
    }

    private static Dictionary<string, ContentLocationIds> ReadContentLocations(JsonElement root)
    {
        var result = new Dictionary<string, ContentLocationIds>(StringComparer.OrdinalIgnoreCase);
        foreach (JsonProperty location in root.GetProperty("Locations").EnumerateObject())
        {
            result[location.Name] = new ContentLocationIds(
                ReadObjectKeys(location.Value.GetProperty("Landmarks")),
                ReadObjectKeys(location.Value.GetProperty("Groups")),
                ReadObjectKeys(location.Value.GetProperty("NewsAngles")));
        }

        return result;
    }

    private static HashSet<string> ReadIds(JsonElement array)
    {
        return array.EnumerateArray()
            .Select(item => item.GetProperty("Id").GetString() ?? "")
            .Where(id => id.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static HashSet<string> ReadObjectKeys(JsonElement element)
    {
        return element.EnumerateObject()
            .Select(property => property.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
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
            {
                foreach (string value in EnumerateStrings(item))
                    yield return value;
            }

            yield break;
        }

        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                foreach (string value in EnumerateStrings(property.Value))
                    yield return value;
            }
        }
    }

    private static JsonDocument ReadJson(params string[] relativeParts)
    {
        string path = FindRepoFile(new[] { "src", "ConnectingWorlds.AliveNpcs", "assets" }
            .Concat(relativeParts)
            .ToArray());
        return JsonDocument.Parse(File.ReadAllText(path));
    }

    private static string FindRepoFile(params string[] relativeParts)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(new[] { directory.FullName }.Concat(relativeParts).ToArray());
            if (File.Exists(candidate))
                return candidate;
            directory = directory.Parent;
        }

        throw new FileNotFoundException(string.Join(Path.DirectorySeparatorChar, relativeParts));
    }

    private sealed record ContentLocationIds(
        HashSet<string> Landmarks,
        HashSet<string> Groups,
        HashSet<string> Angles);
}
