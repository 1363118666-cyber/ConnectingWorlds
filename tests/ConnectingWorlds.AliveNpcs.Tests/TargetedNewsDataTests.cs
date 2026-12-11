using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TargetedNewsDataTests
{
    [Fact]
    public void Profiles_ContainOnlyTheApprovedNpcs()
    {
        TargetedNewsProfileFile file = ReadProfiles();
        TargetedNewsProfileCatalog catalog = TargetedNewsProfileCatalog.FromProfiles(file.Profiles);

        string[] expected =
        {
            "Abigail", "Alex", "Caroline", "Emily", "Evelyn", "George", "Haley",
            "Jas", "Jodi", "Penny", "Robin", "Sam", "Sebastian", "Vincent"
        };
        Assert.Equal(
            expected.OrderBy(name => name, StringComparer.OrdinalIgnoreCase),
            catalog.Profiles.Select(profile => profile.NpcName).OrderBy(name => name, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void Circles_ContainTheFiveApprovedGroupsWithoutRelationLabels()
    {
        TargetedNewsAudienceCircleFile file = ReadCircles();
        TargetedNewsAudienceCircleCatalog catalog = TargetedNewsAudienceCircleCatalog.FromCircles(file.Circles);

        Assert.Equal(
            new[] { "band", "close_friends", "family", "sisters", "teacher_students" },
            catalog.Circles.Select(circle => circle.Id).OrderBy(id => id));
        Assert.Equal(new[] { "Abigail", "Sam", "Sebastian" }, catalog.Circles.Single(circle => circle.Id == "band").NpcNames.OrderBy(name => name));
        Assert.Equal(new[] { "Caroline", "Jodi", "Robin" }, catalog.Circles.Single(circle => circle.Id == "close_friends").NpcNames.OrderBy(name => name));
        Assert.Equal(new[] { "Alex", "Evelyn", "George" }, catalog.Circles.Single(circle => circle.Id == "family").NpcNames.OrderBy(name => name));
        Assert.Equal(new[] { "Emily", "Haley" }, catalog.Circles.Single(circle => circle.Id == "sisters").NpcNames.OrderBy(name => name));
        Assert.Equal(new[] { "Jas", "Penny", "Vincent" }, catalog.Circles.Single(circle => circle.Id == "teacher_students").NpcNames.OrderBy(name => name));

        using JsonDocument json = JsonDocument.Parse(File.ReadAllText(FindRepoFile(
            "src", "ConnectingWorlds.AliveNpcs", "assets", "world-channel", "data", "targeted_news_audience_circles.json")));
        Assert.DoesNotContain(
            "relation",
            EnumeratePropertyNames(json.RootElement),
            StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void OnlyPennyCanAnchorTheTeacherStudentsCircle()
    {
        TargetedNewsProfileCatalog catalog = TargetedNewsProfileCatalog.FromProfiles(ReadProfiles().Profiles);
        var teacherStudents = new[] { "Penny", "Vincent", "Jas" };

        Assert.True(catalog.Profiles.Single(profile => profile.NpcName == "Penny").CanAnchor);
        Assert.False(catalog.Profiles.Single(profile => profile.NpcName == "Vincent").CanAnchor);
        Assert.False(catalog.Profiles.Single(profile => profile.NpcName == "Jas").CanAnchor);
        Assert.All(
            catalog.Profiles.Where(profile => !teacherStudents.Contains(profile.NpcName, StringComparer.OrdinalIgnoreCase)),
            profile => Assert.True(profile.CanAnchor));
        Assert.All(catalog.Profiles, profile => Assert.True(profile.CanReceivePrivateMemory));
    }

    [Fact]
    public void EachNpcBelongsToExactlyOneCircle()
    {
        TargetedNewsProfileCatalog profiles = TargetedNewsProfileCatalog.FromProfiles(ReadProfiles().Profiles);
        TargetedNewsAudienceCircleCatalog circles = TargetedNewsAudienceCircleCatalog.FromCircles(ReadCircles().Circles);

        foreach (TargetedNewsNpcProfile profile in profiles.Profiles)
        {
            List<TargetedNewsAudienceCircle> containing = circles.Circles
                .Where(circle => circle.NpcNames.Contains(profile.NpcName, StringComparer.OrdinalIgnoreCase))
                .ToList();
            TargetedNewsAudienceCircle circle = Assert.Single(containing);
            Assert.Equal(profile.PrimaryCircleId, circle.Id, ignoreCase: true);
        }
    }
    [Fact]
    public void EveryProfileAndCircleReferenceUsesTheApprovedSet()
    {
        TargetedNewsProfileCatalog profiles = TargetedNewsProfileCatalog.FromProfiles(ReadProfiles().Profiles);
        TargetedNewsAudienceCircleCatalog circles = TargetedNewsAudienceCircleCatalog.FromCircles(ReadCircles().Circles);
        var names = profiles.Profiles.Select(profile => profile.NpcName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.All(profiles.Profiles, profile =>
        {
            Assert.Contains(profile.PrimaryCircleId, circles.Circles.Select(circle => circle.Id));
            Assert.NotEmpty(profile.InterestTags);
        });
        Assert.All(circles.Circles.SelectMany(circle => circle.NpcNames), name => Assert.Contains(name, names));
    }

    private static TargetedNewsProfileFile ReadProfiles()
    {
        return JsonSerializer.Deserialize<TargetedNewsProfileFile>(
            File.ReadAllText(FindRepoFile(
                "src", "ConnectingWorlds.AliveNpcs", "assets", "world-channel", "data", "targeted_news_npc_profiles.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Could not read targeted news profiles.");
    }

    private static TargetedNewsAudienceCircleFile ReadCircles()
    {
        return JsonSerializer.Deserialize<TargetedNewsAudienceCircleFile>(
            File.ReadAllText(FindRepoFile(
                "src", "ConnectingWorlds.AliveNpcs", "assets", "world-channel", "data", "targeted_news_audience_circles.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Could not read targeted news audience circles.");
    }

    private static string[] EnumeratePropertyNames(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            return element.EnumerateObject()
                .SelectMany(property => new[] { property.Name }.Concat(EnumeratePropertyNames(property.Value)))
                .ToArray();
        }

        if (element.ValueKind == JsonValueKind.Array)
            return element.EnumerateArray().SelectMany(EnumeratePropertyNames).ToArray();

        return Array.Empty<string>();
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

    [Theory]
    [InlineData("default")]
    [InlineData("zh")]
    public void Content_HasTargetedTemplatesAndInterestLabels(string locale)
    {
        TargetedNewsProfileCatalog profiles = TargetedNewsProfileCatalog.FromProfiles(ReadProfiles().Profiles);
        WorldChannelContentCatalog content = TestLongContent.Load(locale);

        Assert.False(string.IsNullOrWhiteSpace(content.GetTargetedNewsTemplate("fact")));
        Assert.False(string.IsNullOrWhiteSpace(content.GetTargetedNewsTemplate("anchor")));
        Assert.False(string.IsNullOrWhiteSpace(content.GetTargetedNewsTemplate("member")));
        Assert.False(string.IsNullOrWhiteSpace(content.GetTargetedNewsTemplate("solo")));

        foreach (string tag in profiles.Profiles.SelectMany(profile => profile.InterestTags))
            Assert.False(string.IsNullOrWhiteSpace(content.GetTargetedNewsInterestLabel(tag)));
    }

    [Fact]
    public void AngleInterestMap_CoversEveryNewsAngleAndMatchesAtLeastOneProfile()
    {
        List<WorldLocation> locations = JsonSerializer.Deserialize<List<WorldLocation>>(
            File.ReadAllText(FindRepoFile(
                "src", "ConnectingWorlds.AliveNpcs", "assets", "world-channel", "data", "world_locations.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Could not read world locations.");
        TargetedNewsAngleInterestFile map = JsonSerializer.Deserialize<TargetedNewsAngleInterestFile>(
            File.ReadAllText(FindRepoFile(
                "src", "ConnectingWorlds.AliveNpcs", "assets", "world-channel", "data", "targeted_news_angle_interest_map.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Could not read angle interest map.");
        TargetedNewsAngleInterestCatalog catalog = TargetedNewsAngleInterestCatalog.FromMap(map.Angles);
        TargetedNewsProfileCatalog profiles = TargetedNewsProfileCatalog.FromProfiles(ReadProfiles().Profiles);

        List<string> angleIds = locations.SelectMany(location => location.NewsAngles).Select(angle => angle.Id).ToList();
        Assert.Equal(angleIds.OrderBy(id => id), catalog.Angles.Keys.OrderBy(id => id));

        foreach (WorldNewsAngle angle in locations.SelectMany(location => location.NewsAngles))
        {
            IReadOnlyList<string> tags = catalog.Get(angle.Id);
            Assert.NotEmpty(tags);
            Assert.Contains(tags, tag => profiles.Profiles.Any(profile => profile.InterestTags.Contains(tag, StringComparer.OrdinalIgnoreCase)));
        }
    }}