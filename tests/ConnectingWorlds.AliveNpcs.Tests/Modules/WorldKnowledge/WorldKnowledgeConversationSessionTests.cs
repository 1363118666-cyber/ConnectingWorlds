using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeConversationSessionTests
{
    [Fact]
    public void PlayerMentionKeepsKnowledgeForThreeRepliesThenExpires()
    {
        var session = new WorldKnowledgeConversationSession();
        WorldKnowledgeEntry house = Entry("house", "The house is blue.", "house");

        Assert.Contains("house", Ids(session.Select(new[] { house }, Context(player: "My house is old."))));
        Assert.Contains("house", Ids(session.Select(new[] { house }, Context(player: "What else?"))));
        Assert.Contains("house", Ids(session.Select(new[] { house }, Context(player: "Go on."))));
        Assert.Empty(Ids(session.Select(new[] { house }, Context(player: "Thanks."))));
    }

    [Fact]
    public void AnotherPlayerMentionRefreshesTheActiveWindow()
    {
        var session = new WorldKnowledgeConversationSession();
        WorldKnowledgeEntry house = Entry("house", "The house is blue.", "house");

        session.Select(new[] { house }, Context(player: "My house is old."));
        session.Select(new[] { house }, Context(player: "What else?"));
        session.Select(new[] { house }, Context(player: "The house needs paint."));

        Assert.Contains("house", Ids(session.Select(new[] { house }, Context(player: "Go on."))));
        Assert.Contains("house", Ids(session.Select(new[] { house }, Context(player: "Really?"))));
        Assert.Empty(Ids(session.Select(new[] { house }, Context(player: "Thanks."))));
    }

    [Fact]
    public void NpcOnlyMentionAppliesNowButDoesNotKeepReinjecting()
    {
        var session = new WorldKnowledgeConversationSession();
        WorldKnowledgeEntry house = Entry("house", "The house is blue.", "house");

        Assert.Contains(
            "house",
            Ids(session.Select(new[] { house }, Context(npcLine: "Is your house nearby?"))));
        Assert.Empty(
            Ids(session.Select(new[] { house }, Context(player: "Yes."))));
    }

    [Fact]
    public void ActiveChildKeepsItsRequiredParentDuringTheShortWindow()
    {
        var session = new WorldKnowledgeConversationSession();
        WorldKnowledgeEntry farmhouse = Entry("farmhouse", "The farmhouse has a blue roof.", "farmhouse");
        WorldKnowledgeEntry kitchen = Entry("kitchen", "The kitchen has an old stove.", "kitchen");
        kitchen.RequiredKnowledgeIds = new List<string> { "farmhouse" };
        WorldKnowledgeEntry[] entries = { farmhouse, kitchen };

        WorldKnowledgeSelection first = session.Select(entries, Context(player: "Tell me about the kitchen."));
        WorldKnowledgeSelection second = session.Select(entries, Context(player: "Go on."));

        Assert.Equal(new[] { "kitchen", "farmhouse" }, first.Entries.Select(entry => entry.Id));
        Assert.Equal(new[] { "kitchen", "farmhouse" }, second.Entries.Select(entry => entry.Id));
    }

    [Fact]
    public void SwitchingNpcOrContextTypeClearsActiveKnowledge()
    {
        var session = new WorldKnowledgeConversationSession();
        WorldKnowledgeEntry house = Entry("house", "The house is blue.", "house");

        session.Select(new[] { house }, new WorldKnowledgeDialogueContext
        {
            NpcName = "Abigail",
            ContextType = "daily",
            PlayerMessage = "My house is old."
        });

        Assert.Empty(Ids(session.Select(new[] { house }, new WorldKnowledgeDialogueContext
        {
            NpcName = "Sam",
            ContextType = "daily",
            PlayerMessage = "What do you think?"
        })));

        session.Select(new[] { house }, new WorldKnowledgeDialogueContext
        {
            NpcName = "Abigail",
            ContextType = "daily",
            PlayerMessage = "My house is old."
        });
        Assert.Empty(Ids(session.Select(new[] { house }, new WorldKnowledgeDialogueContext
        {
            NpcName = "Abigail",
            ContextType = "messenger",
            PlayerMessage = "What do you think?"
        })));
    }

    [Fact]
    public void IdleGapStartsAFreshConversation()
    {
        DateTime now = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        var session = new WorldKnowledgeConversationSession(() => now);
        WorldKnowledgeEntry house = Entry("house", "The house is blue.", "house");

        session.Select(new[] { house }, Context(player: "My house is old."));
        now = now.AddMinutes(2);
        Assert.Contains("house", Ids(session.Select(new[] { house }, Context(player: "Go on."))));
        now = now.AddMinutes(6);
        Assert.Empty(Ids(session.Select(new[] { house }, Context(player: "Hello again."))));
    }

    [Fact]
    public void CurrentTurnDirectMatchesOutrankCarryover()
    {
        var session = new WorldKnowledgeConversationSession();
        WorldKnowledgeEntry first = Entry("first", "First fact.", "first");
        first.Priority = 30;
        WorldKnowledgeEntry second = Entry("second", "Second fact.", "second");
        second.Priority = 20;
        WorldKnowledgeEntry third = Entry("third", "Third fact.", "third");
        third.Priority = 10;
        WorldKnowledgeEntry fresh = Entry("fresh", "Fresh fact.", "fresh");
        fresh.Priority = 1;
        WorldKnowledgeEntry[] entries = { first, second, third, fresh };

        session.Select(entries, Context(player: "first second third"));
        WorldKnowledgeSelection next = session.Select(entries, Context(player: "Tell me about fresh."));

        Assert.Equal("fresh", next.Entries[0].Id);
    }

    [Fact]
    public void ResetClearsActiveKnowledge()
    {
        var session = new WorldKnowledgeConversationSession();
        WorldKnowledgeEntry house = Entry("house", "The house is blue.", "house");

        session.Select(new[] { house }, Context(player: "My house is old."));
        session.Reset();

        Assert.Empty(Ids(session.Select(new[] { house }, Context(player: "What else?"))));
    }

    private static string[] Ids(WorldKnowledgeSelection selection)
    {
        return selection.Entries.Select(entry => entry.Id).ToArray();
    }

    private static WorldKnowledgeDialogueContext Context(string player = "", string npcLine = "")
    {
        return new WorldKnowledgeDialogueContext
        {
            NpcName = "Abigail",
            ContextType = "daily",
            NpcLine = npcLine,
            PlayerMessage = player
        };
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
