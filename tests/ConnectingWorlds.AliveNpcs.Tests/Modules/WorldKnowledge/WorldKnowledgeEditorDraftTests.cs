using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeEditorDraftTests
{
    [Fact]
    public void NewDraftCreatesAStableNormalizedEntry()
    {
        var draft = new WorldKnowledgeEditorDraft
        {
            Title = "  Farmhouse  ",
            Content = "  The farmhouse has a blue roof.  ",
            KeywordsText = "farmhouse, house，农舍; 农舍",
            TargetNpcNamesText = "Abigail, abigail, Sam",
            MatchMode = WorldKnowledgeMatchMode.Any
        };

        Assert.True(draft.TryCreateEntry(out WorldKnowledgeEntry? entry));
        Assert.NotNull(entry);
        Assert.False(string.IsNullOrWhiteSpace(entry!.Id));
        Assert.Equal("Farmhouse", entry.Title);
        Assert.Equal("The farmhouse has a blue roof.", entry.Content);
        Assert.Equal(new[] { "farmhouse", "house", "农舍" }, entry.Keywords);
        Assert.Equal(new[] { "Abigail", "Sam" }, entry.TargetNpcNames);
        Assert.Equal(WorldKnowledgeEntry.DefaultMaxChars, entry.MaxChars);
    }

    [Fact]
    public void EditingAnExistingEntryKeepsItsId()
    {
        WorldKnowledgeEditorDraft draft = WorldKnowledgeEditorDraft.FromEntry(new WorldKnowledgeEntry
        {
            Id = "farmhouse",
            Content = "Old text.",
            Keywords = new() { "farmhouse" }
        });
        draft.Content = "New text.";

        Assert.True(draft.TryCreateEntry(out WorldKnowledgeEntry? entry));
        Assert.Equal("farmhouse", entry!.Id);
        Assert.Equal("New text.", entry.Content);
    }

    [Fact]
    public void ContentAndKeywordsAreRequired()
    {
        var missingContent = new WorldKnowledgeEditorDraft
        {
            Content = " ",
            KeywordsText = "farmhouse"
        };
        var missingKeywords = new WorldKnowledgeEditorDraft
        {
            Content = "The farmhouse has a blue roof.",
            KeywordsText = " , ; "
        };

        Assert.False(missingContent.TryCreateEntry(out _));
        Assert.False(missingKeywords.TryCreateEntry(out _));
        Assert.Equal(WorldKnowledgeDraftError.MissingContent, missingContent.Validate());
        Assert.Equal(WorldKnowledgeDraftError.MissingKeywords, missingKeywords.Validate());
    }

    [Fact]
    public void ListParsingAcceptsCommasSemicolonsAndNewLines()
    {
        string[] values = WorldKnowledgeEditorDraft.ParseList("one, two，three; four\nfive\r\nONE").ToArray();

        Assert.Equal(new[] { "one", "two", "three", "four", "five" }, values);
    }
    [Fact]
    public void ContentLongerThanTheSingleEntryLimitIsRejectedWithoutChangingTheDraft()
    {
        string longContent = new string('x', WorldKnowledgeEntry.DefaultMaxChars + 1);
        var draft = new WorldKnowledgeEditorDraft
        {
            Content = longContent,
            KeywordsText = "house"
        };

        Assert.Equal(WorldKnowledgeDraftError.ContentTooLong, draft.Validate());
        Assert.False(draft.TryCreateEntry(out _));
        Assert.Equal(longContent, draft.Content);
    }

    [Fact]
    public void EditingPreservesTheSelectedCategory()
    {
        WorldKnowledgeEditorDraft draft = WorldKnowledgeEditorDraft.FromEntry(new WorldKnowledgeEntry
        {
            Id = "entry",
            CategoryId = "custom-people",
            Content = "Fact",
            Keywords = new List<string> { "fact" },
            RequiredKnowledgeIds = new List<string> { "farmhouse" }
        });

        Assert.Equal("custom-people", draft.CategoryId);
        Assert.Equal(new[] { "farmhouse" }, draft.RequiredKnowledgeIds);
        Assert.True(draft.TryCreateEntry(out WorldKnowledgeEntry? entry));
        Assert.Equal("custom-people", entry!.CategoryId);
        Assert.Equal(new[] { "farmhouse" }, entry.RequiredKnowledgeIds);
    }
}
