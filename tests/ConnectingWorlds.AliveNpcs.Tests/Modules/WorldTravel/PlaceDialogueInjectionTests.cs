using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class PlaceDialogueInjectionTests
{
    [Fact]
    public void PromptContainsOnlyKnowledgeBoundToThePlayersCapturedPlace()
    {
        var context = new PlaceDialogueContext
        {
            Trigger = PlaceDialogueContext.NpcOpeningTrigger,
            LocationUniqueName = "Custom_SeafoodCabin",
            PlayerTileX = 11,
            PlayerTileY = 6,
            ParticipantNpcNames = new[] { "Abigail" }
        };
        var catalog = new[]
        {
            Entry("knowledge-seafood", "Seafood Cabin", "The farmer built this cabin for seafood feasts."),
            Entry("knowledge-other", "Other Place", "This must not appear.")
        };

        string prompt = PlaceKnowledgePromptSelector.Build(State(), catalog, context);

        Assert.Contains("Place: \"Seafood Cabin\".", prompt);
        Assert.Contains("The following facts describe this place.", prompt);
        Assert.DoesNotContain("The farmer is having this conversation", prompt);
        Assert.DoesNotContain("When opening the conversation", prompt);
        Assert.DoesNotContain("Abigail is in", prompt);
        Assert.Contains("The farmer built this cabin for seafood feasts.", prompt);
        Assert.DoesNotContain("This must not appear.", prompt);
    }

    [Fact]
    public void PromptUsesThePlayerSavedPlaceNameInsteadOfTheKnowledgeTopicTitle()
    {
        WorldPlaceSaveData state = State();
        state.Bindings[0].DisplayName = "浴室";
        var entry = Entry("knowledge-bathroom", "Bathroom", "There is a deep bathtub and scented candles.");
        state.Bindings[0].KnowledgeEntryIds = new List<string> { entry.Id };
        var context = new PlaceDialogueContext
        {
            Trigger = PlaceDialogueContext.NpcOpeningTrigger,
            LocationUniqueName = "Custom_SeafoodCabin",
            PlayerTileX = 11,
            PlayerTileY = 6,
            ParticipantNpcNames = new[] { "Jodi" }
        };

        string prompt = PlaceKnowledgePromptSelector.Build(state, new[] { entry }, context);

        Assert.Contains("Place: \"浴室\".", prompt);
        Assert.Contains("The following facts describe this place.", prompt);
        Assert.DoesNotContain("The farmer is having this conversation", prompt);
        Assert.DoesNotContain("let \"浴室\"", prompt);
        Assert.Contains("There is a deep bathtub and scented candles.", prompt);
    }

    [Fact]
    public void PlayerOutsideTheBoundAreaGetsNoPrompt()
    {
        var context = new PlaceDialogueContext
        {
            Trigger = PlaceDialogueContext.NpcOpeningTrigger,
            LocationUniqueName = "Custom_SeafoodCabin",
            PlayerTileX = 99,
            PlayerTileY = 99,
            ParticipantNpcNames = new[] { "Abigail" }
        };

        Assert.Equal("", PlaceKnowledgePromptSelector.Build(
            State(),
            new[] { Entry("knowledge-seafood", "Seafood Cabin", "Facts.") },
            context));
    }

    [Fact]
    public void GroupPromptUsesOnePlayerAnchorRatherThanIndividualNpcPositions()
    {
        var context = new PlaceDialogueContext
        {
            Trigger = PlaceDialogueContext.GroupOpeningTrigger,
            LocationUniqueName = "Custom_SeafoodCabin",
            PlayerTileX = 11,
            PlayerTileY = 6,
            ParticipantNpcNames = new[] { "Abigail", "Sam" }
        };

        string prompt = PlaceKnowledgePromptSelector.Build(
            State(),
            new[] { Entry("knowledge-seafood", "Seafood Cabin", "Facts.") },
            context);

        Assert.Contains("Place: \"Seafood Cabin\".", prompt);
        Assert.DoesNotContain("The farmer is having this conversation", prompt);
        Assert.DoesNotContain("Abigail is in", prompt);
        Assert.DoesNotContain("Sam is in", prompt);
    }

    [Fact]
    public void TargetNpcKnowledgeOnlyAppliesWhenThatNpcParticipates()
    {
        WorldKnowledgeBridgeEntry entry = Entry("seafood-private", "Private", "Only Abigail knows this place.");
        entry.TargetNpcNames = new List<string> { "Abigail" };
        var context = new PlaceDialogueContext
        {
            LocationUniqueName = "Custom_SeafoodCabin",
            PlayerTileX = 11,
            PlayerTileY = 6,
            ParticipantNpcNames = new[] { "Sam" }
        };

        Assert.Equal("", PlaceKnowledgePromptSelector.Build(State(), new[] { entry }, context));
    }

    [Fact]
    public void DisabledKnowledgeIsSkippedSafely()
    {
        WorldKnowledgeBridgeEntry disabled = Entry("knowledge-seafood", "Seafood Cabin", "Facts.");
        disabled.Enabled = false;

        string prompt = PlaceKnowledgePromptSelector.Build(
            State(),
            new[] { disabled },
            new PlaceDialogueContext
            {
                LocationUniqueName = "Custom_SeafoodCabin",
                PlayerTileX = 11,
                PlayerTileY = 6,
                ParticipantNpcNames = new[] { "Abigail" }
            });

        Assert.Equal("", prompt);
    }

    [Fact]
    public void TargetNpcKnowledgeAppliesWhenThatNpcIsOneOfTheGroupParticipants()
    {
        WorldKnowledgeBridgeEntry entry = Entry("knowledge-seafood", "Private", "Only Abigail knows this place.");
        entry.TargetNpcNames = new List<string> { "Abigail" };
        var context = new PlaceDialogueContext
        {
            Trigger = PlaceDialogueContext.GroupOpeningTrigger,
            LocationUniqueName = "Custom_SeafoodCabin",
            PlayerTileX = 11,
            PlayerTileY = 6,
            ParticipantNpcNames = new[] { "Sam", "Abigail" }
        };

        string prompt = PlaceKnowledgePromptSelector.Build(State(), new[] { entry }, context);

        Assert.Contains("Only Abigail knows this place.", prompt);
    }

    [Fact]
    public void ThreeFullKnowledgeEntriesUseTheExpandedPlaceBudgetWithinTheHostCap()
    {
        WorldPlaceSaveData state = State();
        WorldKnowledgeBridgeEntry first = Entry("first", "First", new string('a', WorldKnowledgeBridgeEntry.DefaultMaxChars));
        WorldKnowledgeBridgeEntry second = Entry("second", "Second", new string('b', WorldKnowledgeBridgeEntry.DefaultMaxChars));
        WorldKnowledgeBridgeEntry third = Entry("third", "Third", new string('c', WorldKnowledgeBridgeEntry.DefaultMaxChars));
        state.Bindings[0].KnowledgeEntryIds = new List<string> { first.Id, second.Id, third.Id };
        var context = new PlaceDialogueContext
        {
            Trigger = PlaceDialogueContext.NpcOpeningTrigger,
            LocationUniqueName = "Custom_SeafoodCabin",
            PlayerTileX = 11,
            PlayerTileY = 6,
            ParticipantNpcNames = new[] { "Abigail" }
        };

        string prompt = PlaceKnowledgePromptSelector.Build(state, new[] { first, second, third }, context);

        Assert.Equal(2_000, WorldKnowledgeBridgeEntry.DefaultMaxChars);
        Assert.Equal(6_000, PlaceKnowledgePromptSelector.MaxTotalContentChars);
        Assert.Contains(first.Content, prompt);
        Assert.Contains(second.Content, prompt);
        Assert.Contains(third.Content, prompt);
        Assert.Equal(8192, PlaceKnowledgePromptSelector.HostMaxChars);
        Assert.True(prompt.Length <= PlaceKnowledgePromptSelector.HostMaxChars);
    }


    private static WorldPlaceSaveData State() => new()
    {
        Bindings = new List<WorldPlaceBinding>
        {
            new()
            {
                PlaceId = "place-1",
                LocationUniqueName = "Custom_SeafoodCabin",
                DisplayName = "Seafood Cabin",
                Areas = new List<PlaceTileArea> { new(10, 5, 4, 3) },
                KnowledgeEntryIds = new List<string> { "knowledge-seafood" }
            }
        }
    };

    private static WorldKnowledgeBridgeEntry Entry(string id, string title, string content) =>
        new()
        {
            Id = id,
            Title = title,
            Content = content,
            Keywords = new List<string> { "seafood" },
            Enabled = true
        };
}
