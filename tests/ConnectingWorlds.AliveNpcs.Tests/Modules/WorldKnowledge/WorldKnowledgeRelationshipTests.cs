using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeRelationshipTests
{
    [Fact]
    public void TriggeringChildBringsRequiredParentBeforeTheNextDirectMatch()
    {
        WorldKnowledgeEntry farmhouse = Entry("farmhouse", "The farmhouse has a blue roof.", "farmhouse");
        WorldKnowledgeEntry kitchen = Entry("kitchen", "The kitchen has an old stove.", "kitchen");
        kitchen.Priority = 20;
        kitchen.RequiredKnowledgeIds = new List<string> { "farmhouse" };
        WorldKnowledgeEntry bathroom = Entry("bathroom", "The bathroom has a stone tub.", "bathroom");
        bathroom.Priority = 10;
        bathroom.RequiredKnowledgeIds = new List<string> { "farmhouse" };

        WorldKnowledgeSelection result = WorldKnowledgeSelector.Select(
            new[] { farmhouse, kitchen, bathroom },
            new WorldKnowledgeDialogueContext { PlayerMessage = "Tell me about the kitchen and bathroom." });

        Assert.Equal(new[] { "kitchen", "farmhouse", "bathroom" }, result.Entries.Select(entry => entry.Id));
        Assert.Equal(1, result.Entries.Count(entry => entry.Id == "farmhouse"));
        Assert.Contains("old stove", result.PromptBlock);
        Assert.Contains("blue roof", result.PromptBlock);
        Assert.Contains("stone tub", result.PromptBlock);
    }

    [Fact]
    public void TriggeringParentDoesNotBringItsChildren()
    {
        WorldKnowledgeEntry farmhouse = Entry("farmhouse", "The farmhouse has a blue roof.", "farmhouse");
        WorldKnowledgeEntry kitchen = Entry("kitchen", "The kitchen has an old stove.", "kitchen");
        kitchen.RequiredKnowledgeIds = new List<string> { "farmhouse" };

        WorldKnowledgeSelection result = WorldKnowledgeSelector.Select(
            new[] { farmhouse, kitchen },
            new WorldKnowledgeDialogueContext { PlayerMessage = "Tell me about the farmhouse." });

        Assert.Equal(new[] { "farmhouse" }, result.Entries.Select(entry => entry.Id));
    }

    [Fact]
    public void DisabledWrongNpcAndMissingParentsAreSkipped()
    {
        WorldKnowledgeEntry disabled = Entry("disabled", "Disabled parent.", "disabled-parent");
        disabled.Enabled = false;
        WorldKnowledgeEntry wrongNpc = Entry("wrong-npc", "Sam-only parent.", "sam-parent");
        wrongNpc.TargetNpcNames = new List<string> { "Sam" };
        WorldKnowledgeEntry kitchen = Entry("kitchen", "The kitchen has an old stove.", "kitchen");
        kitchen.RequiredKnowledgeIds = new List<string> { "disabled", "wrong-npc", "missing" };

        WorldKnowledgeSelection result = WorldKnowledgeSelector.Select(
            new[] { disabled, wrongNpc, kitchen },
            new WorldKnowledgeDialogueContext
            {
                NpcName = "Abigail",
                PlayerMessage = "Tell me about the kitchen."
            });

        Assert.Equal(new[] { "kitchen" }, result.Entries.Select(entry => entry.Id));
        Assert.DoesNotContain("Disabled parent", result.PromptBlock);
        Assert.DoesNotContain("Sam-only parent", result.PromptBlock);
    }

    [Fact]
    public void CyclesAreDeduplicatedAndTerminate()
    {
        WorldKnowledgeEntry a = Entry("a", "Entry A.", "alpha");
        WorldKnowledgeEntry b = Entry("b", "Entry B.", "beta");
        a.RequiredKnowledgeIds = new List<string> { "b" };
        b.RequiredKnowledgeIds = new List<string> { "a" };

        WorldKnowledgeSelection result = WorldKnowledgeSelector.Select(
            new[] { a, b },
            new WorldKnowledgeDialogueContext { PlayerMessage = "Tell me about alpha." });

        Assert.Equal(new[] { "a", "b" }, result.Entries.Select(entry => entry.Id));
    }

    [Fact]
    public void RequiredParentsStillShareTheEntryAndCharacterBudget()
    {
        WorldKnowledgeEntry farmhouse = Entry("farmhouse", new string('p', WorldKnowledgeEntry.DefaultMaxChars + 1), "farmhouse");
        farmhouse.RequiredKnowledgeIds = new List<string> { "home" };
        WorldKnowledgeEntry home = Entry("home", new string('h', WorldKnowledgeEntry.DefaultMaxChars + 1), "home");
        WorldKnowledgeEntry kitchen = Entry("kitchen", new string('c', WorldKnowledgeEntry.DefaultMaxChars + 1), "kitchen");
        kitchen.RequiredKnowledgeIds = new List<string> { "farmhouse" };

        WorldKnowledgeSelection result = WorldKnowledgeSelector.Select(
            new[] { farmhouse, home, kitchen },
            new WorldKnowledgeDialogueContext { PlayerMessage = "Tell me about the kitchen." });

        Assert.Equal(new[] { "kitchen", "farmhouse", "home" }, result.Entries.Select(entry => entry.Id));
        Assert.Equal(
            WorldKnowledgeSelector.MaxTotalContentChars,
            result.Entries.Sum(entry => entry.Content.Length));
        Assert.True(result.WasTruncated);
        Assert.True(result.PromptBlock.Length <= WorldKnowledgeSelector.HostMaxChars);
    }

    [Fact]
    public void RelationshipRulesPreventCyclesAndRemoveDeletedReferences()
    {
        WorldKnowledgeEntry a = Entry("a", "A", "a");
        a.RequiredKnowledgeIds = new List<string> { "b" };
        WorldKnowledgeEntry b = Entry("b", "B", "b");
        b.RequiredKnowledgeIds = new List<string> { "c" };
        WorldKnowledgeEntry c = Entry("c", "C", "c");

        Assert.True(WorldKnowledgeRelationshipRules.WouldCreateCycle(new[] { a, b, c }, "c", "a"));
        Assert.False(WorldKnowledgeRelationshipRules.WouldCreateCycle(new[] { a, b, c }, "a", "c"));

        a.RequiredKnowledgeIds.Add("c");
        int removed = WorldKnowledgeRelationshipRules.RemoveReferences(new[] { a, b }, "c");

        Assert.Equal(2, removed);
        Assert.Equal(new[] { "b" }, a.RequiredKnowledgeIds);
        Assert.Empty(b.RequiredKnowledgeIds);
    }

    [Fact]
    public void SaveNormalizationDeduplicatesRelationshipsAndRemovesSelfReference()
    {
        var data = new WorldKnowledgeSaveData
        {
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "kitchen",
                    Content = "Kitchen fact.",
                    Keywords = new List<string> { "kitchen" },
                    RequiredKnowledgeIds = new List<string> { " farmhouse ", "FARMHOUSE", "kitchen", "missing", "" }
                }
            }
        };

        data.Normalize();

        WorldKnowledgeEntry entry = Assert.Single(data.Entries);
        Assert.Equal(new[] { "farmhouse", "missing" }, entry.RequiredKnowledgeIds);
    }

    [Fact]
    public void NullRelationshipCollectionsAreNormalizedSafely()
    {
        var data = new WorldKnowledgeSaveData
        {
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "entry",
                    Content = "Fact.",
                    Keywords = new List<string> { "fact" },
                    RequiredKnowledgeIds = null!
                }
            }
        };

        data.Normalize();
        var bridgeEntry = new ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge.WorldKnowledgeBridgeEntry
        {
            RequiredKnowledgeIds = null!
        };
        bridgeEntry.Normalize();

        Assert.NotNull(Assert.Single(data.Entries).RequiredKnowledgeIds);
        Assert.NotNull(bridgeEntry.RequiredKnowledgeIds);
    }

    private static WorldKnowledgeEntry Entry(string id, string content, string keyword)
    {
        return new WorldKnowledgeEntry
        {
            Id = id,
            Content = content,
            Keywords = new List<string> { keyword }
        };
    }
}
