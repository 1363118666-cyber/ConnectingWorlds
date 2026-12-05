using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldEffectDataTests
{
    [Fact]
    public void BranchData_NeverAllowsFishEffectsInCalicoDesert()
    {
        List<WorldEffectBranch> branches = LoadBranches();

        Assert.DoesNotContain(branches, branch =>
            branch.CategoryGroupId == "fish"
            && branch.LocationIds.Contains("calico_desert", StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void BranchData_HasLocationCoverageWithoutFallback()
    {
        List<WorldEffectBranch> branches = LoadBranches();
        string[] locations = { "zuzu_city", "calico_desert", "ginger_island", "fern_islands", "grampleton" };

        Assert.DoesNotContain(branches, branch => branch.IsFallback);
        foreach (string location in locations)
        {
            Assert.Contains(branches, branch =>
                !branch.IsFallback
                && branch.HandlerId == "price"
                && branch.LocationIds.Contains(location, StringComparer.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void BranchData_HasZuzuVarietyLotteryAtTheStudioAngle()
    {
        List<WorldEffectBranch> branches = LoadBranches();

        WorldEffectBranch lottery = Assert.Single(
            branches,
            branch => branch.Id == "zuzu_lucky_audience_lottery");
        Assert.Equal("zuzu_city", Assert.Single(lottery.LocationIds));
        Assert.Equal("zuzu_variety_lottery", Assert.Single(lottery.AngleIds));
        Assert.Equal("lottery", lottery.HandlerId);
        Assert.Equal(LotteryEffectKinds.LuckyAudience, lottery.Kind);
        Assert.Contains("幸运观众抽奖", lottery.CauseHint);
        Assert.False(lottery.IsFallback);
    }
    [Fact]
    public void MigratedCatalogAndBindings_PreserveLegacyBranchesExceptRetiredAttention()
    {
        List<WorldEffectBranch> expected = LoadLegacyBranches();
        List<WorldEffectBranch> actual = LoadBranches();
        List<WorldLocation> locations = LoadLocations();
        WorldEffectBranch retired = Assert.Single(expected, branch => branch.Id == "attention_rumor");
        expected = expected.Where(branch => branch.Id != retired.Id).ToList();

        WorldEffectBranch lottery = Assert.Single(
            actual,
            branch => branch.Id == "zuzu_lucky_audience_lottery");
        Assert.Equal("lottery", lottery.HandlerId);
        Assert.Equal(LotteryEffectKinds.LuckyAudience, lottery.Kind);
        Assert.Equal(expected.Count + 1, actual.Count);
        Assert.DoesNotContain(actual, branch => branch.Id == retired.Id);
        foreach (WorldEffectBranch oldBranch in expected)
        {
            WorldEffectBranch newBranch = Assert.Single(actual, branch => branch.Id == oldBranch.Id);
            Assert.Equal(oldBranch.HandlerId, newBranch.HandlerId);
            Assert.Equal(oldBranch.Kind, newBranch.Kind);
            Assert.Equal(oldBranch.CategoryGroupId, newBranch.CategoryGroupId);
            Assert.Equal(oldBranch.CauseHint, newBranch.CauseHint);
            Assert.Equal(oldBranch.LocationIds, newBranch.LocationIds);
            HashSet<string> validAngles = oldBranch.LocationIds.Count == 0
                ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                : locations.Single(location => location.Id == oldBranch.LocationIds[0]).NewsAngles
                    .Select(angle => angle.Id)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.Equal(oldBranch.AngleIds.Where(validAngles.Contains), newBranch.AngleIds);
            Assert.Equal(oldBranch.CauseTags, newBranch.CauseTags);
            Assert.Equal(oldBranch.FollowUpTags, newBranch.FollowUpTags);
            Assert.Equal(oldBranch.InterestTags, newBranch.InterestTags);
            Assert.Equal(oldBranch.ImportanceMin, newBranch.ImportanceMin);
            Assert.Equal(oldBranch.ImportanceMax, newBranch.ImportanceMax);
            Assert.Equal(oldBranch.Weight, newBranch.Weight);
            Assert.Equal(oldBranch.SupportsFollowUp, newBranch.SupportsFollowUp);
            Assert.Equal(oldBranch.IsFallback, newBranch.IsFallback);
        }
    }

    [Fact]
    public void ComposedProductionBranches_UseOnlyRegisteredHandlerShapes()
    {
        List<WorldEffectBranch> branches = LoadBranches();

        Assert.All(branches, branch =>
        {
            if (branch.HandlerId == "price")
            {
                Assert.Contains(branch.Kind, new[] { EconomicEffectKinds.SellBonus, EconomicEffectKinds.ShopDiscount });
                Assert.False(string.IsNullOrWhiteSpace(branch.CategoryGroupId));
            }
            else if (branch.HandlerId == "lottery")
            {
                Assert.Equal(LotteryEffectKinds.LuckyAudience, branch.Kind);
                Assert.True(string.IsNullOrWhiteSpace(branch.CategoryGroupId));
            }
            else
                Assert.Fail($"Unexpected effect handler '{branch.HandlerId}'.");
        });
    }

    [Fact]
    public void NpcProfiles_ContainOnlyTheTwelveMarriageCandidates()
    {
        string path = FindRepoFile("src", "ConnectingWorlds.AliveNpcs", "assets", "world-channel", "data", "npc_interest_profiles.json");
        string json = File.ReadAllText(path);
        var file = JsonSerializer.Deserialize<ProfileFile>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        string[] expected =
        {
            "Abigail", "Alex", "Elliott", "Emily", "Haley", "Harvey",
            "Leah", "Maru", "Penny", "Sam", "Sebastian", "Shane"
        };
        Assert.NotNull(file);
        Assert.Equal(
            expected.OrderBy(name => name, StringComparer.OrdinalIgnoreCase),
            file!.Profiles.Select(profile => profile.NpcName).OrderBy(name => name, StringComparer.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("zuzu_city")]
    [InlineData("calico_desert")]
    [InlineData("ginger_island")]
    [InlineData("fern_islands")]
    [InlineData("grampleton")]
    public void Selector_ProducesAChoiceForEveryImportanceAndLocation(string locationId)
    {
        List<WorldEffectBranch> branches = LoadBranches();
        List<WorldLocation> locations = LoadLocations();
        WorldLocation location = Assert.Single(locations, item => item.Id == locationId);
        var registry = new WorldEffectRegistry();
        registry.Register(new PriceEffectHandler(TestLocalization.Create("en")));

        for (int importance = 1; importance <= 5; importance++)
        {
            var context = new WorldEffectSelectionContext
            {
                Branches = branches,
                Registry = registry,
                Location = location,
                Importance = importance,
                ParentTags = null,
                RecentAngleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                FactId = $"tv:{locationId}:{importance}",
                StartTotalDay = 20,
                History = Array.Empty<EconomicImpact>(),
                ActivePriceCount = 0,
                Economy = EconomyEffectConfig.CreateDefault(),
                IsKindAvailable = _ => true,
                Random = new Random(10)
            };

            NewsEffectChoice? choice = NewsEffectSelector.Select(context);

            Assert.NotNull(choice);
            Assert.Equal("price", choice!.Effect?.HandlerId);
        }
    }

    private static List<WorldEffectBranch> LoadBranches()
    {
        WorldEffectCatalogFile catalog = ReadJson<WorldEffectCatalogFile>(
            FindRepoFile("src", "ConnectingWorlds.AliveNpcs", "assets", "world-channel", "data", "effect_catalog.json"));
        LocationEffectBindingFile bindings = ReadJson<LocationEffectBindingFile>(
            FindRepoFile("src", "ConnectingWorlds.AliveNpcs", "assets", "world-channel", "data", "location_effect_bindings.json"));
        List<WorldLocation> locations = LoadLocations();
        WorldChannelContentCatalog content = TestLongContent.Load("zh");
        foreach (WorldEffectDefinition effect in catalog.Effects)
            content.Apply(effect);
        foreach (LocationEffectBinding binding in bindings.Bindings)
            content.Apply(binding);
        foreach (GlobalEffectBinding binding in bindings.GlobalBindings)
            content.Apply(binding);

        return WorldEffectBranchComposer.Compose(
            catalog.Effects,
            bindings.Bindings,
            bindings.GlobalBindings,
            locations).ToList();
    }

    private static T ReadJson<T>(string path)
    {
        string json = File.ReadAllText(path);
        T? value = JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        Assert.NotNull(value);
        return value!;
    }

    private static List<WorldEffectBranch> LoadLegacyBranches()
    {
        string path = FindRepoFile("tests", "Fixtures", "effect_branches_v1.json");
        BranchFile file = ReadJson<BranchFile>(path);
        foreach (WorldEffectBranch branch in file.Branches)
            branch.Normalize();
        return file.Branches;
    }

    private static List<WorldLocation> LoadLocations()
    {
        string path = FindRepoFile("src", "ConnectingWorlds.AliveNpcs", "assets", "world-channel", "data", "world_locations.json");
        string json = File.ReadAllText(path);
        List<WorldLocation>? locations = JsonSerializer.Deserialize<List<WorldLocation>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        Assert.NotNull(locations);
        WorldChannelContentCatalog content = TestLongContent.Load("zh");
        foreach (WorldLocation location in locations!)
        {
            content.Apply(location);
            location.Normalize();
        }

        return locations;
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

    private sealed class BranchFile
    {
        public List<WorldEffectBranch> Branches { get; set; } = new();
    }

    private sealed class ProfileFile
    {
        public List<ProfileDto> Profiles { get; set; } = new();
    }

    private sealed class ProfileDto
    {
        public string NpcName { get; set; } = "";
    }

    [Fact]
    public void BranchData_AllHaveCodeOwnedMemoryFact()
    {
        Assert.All(LoadBranches(), branch => Assert.False(string.IsNullOrWhiteSpace(branch.MemoryFact)));
    }
}
