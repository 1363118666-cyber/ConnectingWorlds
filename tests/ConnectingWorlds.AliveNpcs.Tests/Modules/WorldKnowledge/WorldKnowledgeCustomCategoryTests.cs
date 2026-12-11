using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeCustomCategoryTests
{
    [Fact]
    public void CreateCustomCategoryTrimsTheNameAndAssignsAStableId()
    {
        var data = new WorldKnowledgeSaveData();

        WorldKnowledgeCategoryMutationResult result =
            WorldKnowledgeCategoryService.Create(data, "  人物  ");

        Assert.True(result.Success);
        WorldKnowledgeCategoryDefinition category = Assert.Single(data.CustomCategories);
        Assert.Equal("人物", category.Name);
        Assert.StartsWith("custom-", category.Id);
        Assert.Equal(category.Id, result.Category!.Id);
    }

    [Fact]
    public void CreateRejectsDuplicateNamesIgnoringCaseAndWhitespace()
    {
        var data = new WorldKnowledgeSaveData
        {
            CustomCategories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-existing", Name = "People" }
            }
        };

        WorldKnowledgeCategoryMutationResult result =
            WorldKnowledgeCategoryService.Create(data, "  people  ");

        Assert.Equal(WorldKnowledgeCategoryMutationStatus.DuplicateName, result.Status);
        Assert.Single(data.CustomCategories);
    }
    [Fact]
    public void RenameKeepsTheStableIdAndExistingEntryAssignments()
    {
        var data = new WorldKnowledgeSaveData
        {
            CustomCategories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-people", Name = "People" }
            },
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "entry",
                    CategoryId = "custom-people",
                    Content = "Fact",
                    Keywords = new List<string> { "fact" }
                }
            }
        };

        WorldKnowledgeCategoryMutationResult result =
            WorldKnowledgeCategoryService.Rename(data, "custom-people", "人物");

        Assert.True(result.Success);
        Assert.Equal("人物", data.CustomCategories.Single().Name);
        Assert.Equal("custom-people", data.Entries.Single().CategoryId);
    }
    [Fact]
    public void DeleteMovesAssignedEntriesToOtherWithoutDeletingThem()
    {
        var data = new WorldKnowledgeSaveData
        {
            CustomCategories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-people", Name = "People" }
            },
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "people-entry",
                    CategoryId = "custom-people",
                    Content = "Person fact",
                    Keywords = new List<string> { "person" }
                },
                new()
                {
                    Id = "other-entry",
                    CategoryId = "builtin.other",
                    Content = "Other fact",
                    Keywords = new List<string> { "other" }
                }
            }
        };

        WorldKnowledgeCategoryMutationResult result =
            WorldKnowledgeCategoryService.Delete(data, "custom-people");

        Assert.True(result.Success);
        Assert.Equal(1, result.AffectedEntries);
        Assert.Empty(data.CustomCategories);
        Assert.Equal(2, data.Entries.Count);
        Assert.Equal("builtin.other", data.Entries.Single(entry => entry.Id == "people-entry").CategoryId);
    }
    [Fact]
    public void CustomCategoriesOverrideSourceDefaultsWhileUnassignedEntriesKeepTheirDefaultCategory()
    {
        var data = new WorldKnowledgeSaveData
        {
            CustomCategories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-people", Name = "People" }
            }
        };
        var entries = new List<WorldKnowledgeEntry>
        {
            Entry("people", "", "custom-people"),
            Entry("map", "world-map", ""),
            Entry("commerce", "world-commerce", ""),
            Entry("legacy", "", "")
        };

        Assert.Equal("custom-people", WorldKnowledgeCategoryService.ResolveCategoryId(data, entries[0]));
        Assert.Equal("builtin.location", WorldKnowledgeCategoryService.ResolveCategoryId(data, entries[1]));
        Assert.Equal("builtin.commerce", WorldKnowledgeCategoryService.ResolveCategoryId(data, entries[2]));
        Assert.Equal("builtin.other", WorldKnowledgeCategoryService.ResolveCategoryId(data, entries[3]));

        Assert.Equal(
            new[] { "people" },
            WorldKnowledgeCategoryService.Filter(data, entries, "custom-people")
                .Select(entry => entry.Id));
        Assert.Equal(
            new[] { "legacy" },
            WorldKnowledgeCategoryService.Filter(data, entries, "builtin.other")
                .Select(entry => entry.Id));
        Assert.Equal(4, WorldKnowledgeCategoryService.Filter(data, entries, "").Count);
    }

    private static WorldKnowledgeEntry Entry(string id, string source, string categoryId)
    {
        return new WorldKnowledgeEntry
        {
            Id = id,
            CategoryId = categoryId,
            Content = id + " fact",
            Keywords = new List<string> { id },
            SourcePresetId = source
        };
    }
    [Fact]
    public void BuiltInCategoriesCannotBeRenamedOrDeleted()
    {
        var data = new WorldKnowledgeSaveData();

        Assert.Equal(
            WorldKnowledgeCategoryMutationStatus.BuiltInReadOnly,
            WorldKnowledgeCategoryService.Rename(data, "builtin.location", "Places").Status);
        Assert.Equal(
            WorldKnowledgeCategoryMutationStatus.BuiltInReadOnly,
            WorldKnowledgeCategoryService.Delete(data, "builtin.commerce").Status);
    }
    [Fact]
    public void SaveNormalizationKeepsCustomCategoriesAndEntryAssignments()
    {
        var data = new WorldKnowledgeSaveData
        {
            CustomCategories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = " custom-people ", Name = "  People  " }
            },
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "entry",
                    CategoryId = " custom-people ",
                    Content = "Fact",
                    Keywords = new List<string> { "fact" }
                }
            }
        };

        data.Normalize();

        Assert.Equal(3, data.SchemaVersion);
        Assert.Equal("custom-people", data.CustomCategories.Single().Id);
        Assert.Equal("People", data.CustomCategories.Single().Name);
        Assert.Equal("custom-people", data.Entries.Single().CategoryId);
    }
    [Theory]
    [InlineData("地点常识")]
    [InlineData("goods")]
    [InlineData("Locais")]
    public void CreateRejectsNamesReservedByBuiltInCategories(string name)
    {
        var data = new WorldKnowledgeSaveData();

        WorldKnowledgeCategoryMutationResult result =
            WorldKnowledgeCategoryService.Create(data, name);

        Assert.Equal(WorldKnowledgeCategoryMutationStatus.DuplicateName, result.Status);
        Assert.Empty(data.CustomCategories);
    }
    [Fact]
    public void FilteringByACustomCategoryDoesNotChangeKeywordMatching()
    {
        var data = new WorldKnowledgeSaveData
        {
            CustomCategories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-people", Name = "People" }
            }
        };
        var entries = new List<WorldKnowledgeEntry>
        {
            Entry("people", "", "custom-people"),
            Entry("other", "", "builtin.other")
        };
        var context = new WorldKnowledgeDialogueContext { PlayerMessage = "Tell me about people and other." };

        WorldKnowledgeSelection before = WorldKnowledgeSelector.Select(entries, context);
        _ = WorldKnowledgeCategoryService.Filter(data, entries, "custom-people");
        WorldKnowledgeSelection after = WorldKnowledgeSelector.Select(entries, context);

        Assert.Equal(before.Entries.Select(entry => entry.Id), after.Entries.Select(entry => entry.Id));
    }

    [Fact]
    public void ImportedCategoriesReuseAnExistingCaseInsensitiveName()
    {
        var data = new WorldKnowledgeSaveData
        {
            CustomCategories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-existing", Name = "People" }
            }
        };

        Dictionary<string, string> mapping = WorldKnowledgeCategoryService.MergeImportedCategories(
            data,
            new[]
            {
                new WorldKnowledgeCategoryDefinition { Id = "custom-imported", Name = " people " }
            });

        Assert.Single(data.CustomCategories);
        Assert.Equal("custom-existing", mapping["custom-imported"]);
    }

    [Fact]
    public void UnknownCategoryAssignmentsNormalizeSafelyToOther()
    {
        var data = new WorldKnowledgeSaveData
        {
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "entry",
                    CategoryId = "custom-missing",
                    Content = "Fact",
                    Keywords = new List<string> { "fact" }
                }
            }
        };

        data.Normalize();

        Assert.Equal("builtin.other", data.Entries.Single().CategoryId);
    }
}
