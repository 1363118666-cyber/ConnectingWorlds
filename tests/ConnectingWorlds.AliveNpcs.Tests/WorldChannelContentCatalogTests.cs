using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldChannelContentCatalogTests
{
    [Fact]
    public void Apply_LocalizesAllLongTextWithoutChangingStableValues()
    {
        WorldChannelContentCatalog catalog = LoadCatalog("zh");
        WorldLocation location = CreateLocation();
        WorldEffectDefinition effect = CreateEffect();
        LocationEffectBinding binding = CreateBinding();
        EconomyEffectConfig economy = EconomyEffectConfig.CreateDefault();

        catalog.Apply(location);
        catalog.Apply(effect);
        catalog.Apply(binding);
        catalog.Apply(economy);

        Assert.Equal("祖祖城", location.Name);
        Assert.Equal("山谷外最大的城市，商业、金融、媒体和交通中心。", location.Summary);
        Assert.Equal("zuzu_city", location.Id);
        Assert.Equal("city", location.Type);
        Assert.Equal("luxury_mall", Assert.Single(location.Landmarks).Id);
        Assert.Equal("retail", Assert.Single(location.Landmarks).Tags.Single());
        Assert.Equal("corporate_executives", Assert.Single(location.Groups).Id);
        Assert.Equal("zuzu_retail_trend", Assert.Single(location.NewsAngles).Id);
        Assert.Equal(2, Assert.Single(location.NewsAngles).ImportanceMin);
        Assert.Equal(4, Assert.Single(location.NewsAngles).ImportanceMax);
        Assert.Equal("retail", Assert.Single(location.NewsAngles).Tags.Single());

        Assert.Equal("农作物出售价上涨", effect.DisplayName);
        Assert.Equal("农作物需求上升，出售价随之上涨", effect.MemoryFact);
        Assert.Equal("sell_crops", effect.Id);
        Assert.Equal("price", effect.HandlerId);
        Assert.Equal("SellBonus", effect.Kind);
        Assert.Equal("crops", effect.CategoryGroupId);
        Assert.Equal(1, effect.ImportanceMin);
        Assert.Equal(5, effect.ImportanceMax);
        Assert.Equal("farming", effect.MatchTags.Single());

        Assert.Equal("城市消费潮流、展览订单或外地买家抢购手工艺品", binding.CauseHint);
        Assert.Equal("zuzu_artisan_demand", binding.Id);
        Assert.Equal("sell_artisan", binding.EffectId);
        Assert.Equal("zuzu_city", binding.LocationId);
        Assert.Equal("zuzu_retail_trend", binding.AngleIds.Single());
        Assert.Equal(14, binding.Weight);

        Assert.Equal("农作物", economy.CategoryLabels["crops"]);
        Assert.Equal(0.20, economy.GetChance(3), 3);
        Assert.Equal(70, economy.EffectKindWeights[EconomicEffectKinds.SellBonus]);
        Assert.Equal(2.2, economy.SellRanges.Last().MinMultiplier, 3);
    }

    [Fact]
    public void Apply_FallsBackToDefaultWhenLocalizedFieldIsMissing()
    {
        WorldChannelContentFile fallback = ReadContent("default");
        WorldChannelContentFile localized = ReadContent("zh");
        localized.Locations["zuzu_city"].Summary = "";
        var catalog = WorldChannelContentCatalog.Create(fallback, localized);
        WorldLocation location = CreateLocation();

        catalog.Apply(location);

        Assert.Equal("祖祖城", location.Name);
        Assert.Equal("The largest city beyond the valley, and its center of commerce, finance, media, and transport.", location.Summary);
    }

    [Fact]
    public void Apply_UsesDefaultWhenNoLocalizedFileExists()
    {
        WorldChannelContentFile fallback = ReadContent("default");
        var catalog = WorldChannelContentCatalog.Create(fallback, localized: null);
        WorldLocation location = CreateLocation();

        catalog.Apply(location);

        Assert.Equal("Zuzu City", location.Name);
        Assert.Equal("Luxury Shopping Mall", location.Landmarks.Single().Name);
    }

    private static WorldChannelContentCatalog LoadCatalog(string locale)
    {
        WorldChannelContentFile fallback = ReadContent("default");
        WorldChannelContentFile? localized = string.Equals(locale, "default", StringComparison.OrdinalIgnoreCase)
            ? null
            : ReadContent(locale);
        return WorldChannelContentCatalog.Create(fallback, localized);
    }

    private static WorldChannelContentFile ReadContent(string locale)
    {
        string path = FindRepoFile(
            "src",
            "ConnectingWorlds.AliveNpcs",
            "assets",
            "world-channel",
            "content",
            locale,
            "world_channel.json");
        return JsonSerializer.Deserialize<WorldChannelContentFile>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException($"Could not read {path}.");
    }

    private static WorldLocation CreateLocation()
    {
        return new WorldLocation
        {
            Id = "zuzu_city",
            Type = "city",
            Landmarks = new List<WorldLandmark>
            {
                new() { Id = "luxury_mall", Tags = new List<string> { "retail" } }
            },
            Groups = new List<WorldGroup>
            {
                new() { Id = "corporate_executives", Tags = new List<string> { "corporate" } }
            },
            NewsAngles = new List<WorldNewsAngle>
            {
                new()
                {
                    Id = "zuzu_retail_trend",
                    ImportanceMin = 2,
                    ImportanceMax = 4,
                    Tags = new List<string> { "retail" }
                }
            }
        };
    }

    private static WorldEffectDefinition CreateEffect()
    {
        return new WorldEffectDefinition
        {
            Id = "sell_crops",
            HandlerId = "price",
            Kind = "SellBonus",
            CategoryGroupId = "crops",
            ImportanceMin = 1,
            ImportanceMax = 5,
            MatchTags = new List<string> { "farming" }
        };
    }

    private static LocationEffectBinding CreateBinding()
    {
        return new LocationEffectBinding
        {
            Id = "zuzu_artisan_demand",
            EffectId = "sell_artisan",
            LocationId = "zuzu_city",
            AngleIds = new List<string> { "zuzu_retail_trend" },
            Weight = 14
        };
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
}
