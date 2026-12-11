using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using ConnectingWorlds.AliveNpcs.Shared.Effects;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TargetedNewsDeliveryServiceTests
{
    [Fact]
    public void Deliver_InjectsEachRecipientWithAUniqueMemoryId()
    {
        var sink = new RecordingSink();
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 3);

        bool changed = service.Deliver(episode, DisplayName);

        Assert.True(changed);
        Assert.Equal(2, sink.Calls.Count);
        Assert.Equal(2, sink.Calls.Select(call => call.MemoryId).Distinct(StringComparer.Ordinal).Count());
        Assert.Contains("I care", sink.Calls.Single(call => call.MemoryId.EndsWith(":Emily", StringComparison.Ordinal)).Text);
        Assert.Contains("Emily", sink.Calls.Single(call => call.MemoryId.EndsWith(":Haley", StringComparison.Ordinal)).Text);
        Assert.All(sink.Calls, call => Assert.Equal("world_channel.news_audience", call.SourceType));
        Assert.All(episode.TargetedAudience!.Recipients, recipient => Assert.Equal(TargetedNewsDeliveryStatus.Delivered, recipient.DeliveryStatus));
    }

    [Fact]
    public void Deliver_DoesNotInjectAgainWhenCalledTwice()
    {
        var sink = new RecordingSink();
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 3);

        service.Deliver(episode, DisplayName);
        bool changed = service.Deliver(episode, DisplayName);

        Assert.False(changed);
        Assert.Equal(2, sink.Calls.Count);
    }

    [Fact]
    public void Deliver_RecordsHostRejectionAsFailed()
    {
        var sink = new RecordingSink { Accept = false };
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 2);

        service.Deliver(episode, DisplayName);

        Assert.All(episode.TargetedAudience!.Recipients, recipient => Assert.Equal(TargetedNewsDeliveryStatus.Failed, recipient.DeliveryStatus));
    }

    [Fact]
    public void Deliver_MakesNoCallsWhenSinkIsUnavailable()
    {
        var sink = new RecordingSink { Available = false };
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 3);

        bool changed = service.Deliver(episode, DisplayName);

        Assert.False(changed);
        Assert.Empty(sink.Calls);
        Assert.All(episode.TargetedAudience!.Recipients, recipient => Assert.Equal(TargetedNewsDeliveryStatus.Pending, recipient.DeliveryStatus));
    }

    [Fact]
    public void Deliver_UsesImportanceRetentionMapping()
    {
        var sink = new RecordingSink();
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 5);

        service.Deliver(episode, DisplayName);

        Assert.All(sink.Calls, call => Assert.Equal(30, call.RetentionDays));
    }

    [Theory]
    [InlineData(1, 30)]
    [InlineData(2, 40)]
    [InlineData(3, 50)]
    [InlineData(4, 60)]
    [InlineData(5, 70)]
    public void Deliver_UsesImportancePriorityMapping(int importance, int expectedPriority)
    {
        var sink = new RecordingSink();
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));

        service.Deliver(Episode(importance), DisplayName);

        Assert.All(sink.Calls, call => Assert.Equal(expectedPriority, call.Priority));
    }

    [Fact]
    public void Deliver_KeepsTextWithinHostLimit()
    {
        var sink = new RecordingSink();
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 3);
        episode.EffectMemoryFact = new string('x', 700);

        service.Deliver(episode, DisplayName);

        Assert.All(sink.Calls, call => Assert.True(call.Text.Length <= 500));
    }

    [Fact]
    public void Deliver_FallsBackToInternalNameWhenDisplayNameTokenIsUnresolved()
    {
        var sink = new RecordingSink();
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 3);

        service.Deliver(episode, _ => "[LocalizedText Strings\\NPCNames:Jodi]");

        Assert.All(sink.Calls, call => Assert.DoesNotContain("[LocalizedText", call.Text));
        Assert.Contains(sink.Calls, call => call.Text.Contains("Emily", StringComparison.Ordinal));
    }

    [Fact]
    public void Deliver_UsesHeadlineForEffectlessTargetedEpisode()
    {
        var sink = new RecordingSink();
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 2);
        episode.EffectMemoryFact = "";
        episode.Headline = "The city market reopened early";

        bool changed = service.Deliver(episode, DisplayName);

        Assert.True(changed);
        Assert.Equal(2, sink.Calls.Count);
        Assert.All(sink.Calls, call => Assert.Contains("The city market reopened early", call.Text));
        Assert.All(
            episode.TargetedAudience!.Recipients,
            recipient => Assert.Equal(TargetedNewsDeliveryStatus.Delivered, recipient.DeliveryStatus));
    }
    [Fact]
    public void Deliver_IncludesHeadlineAndExactEffectDetails()
    {
        var sink = new RecordingSink();
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 3);
        episode.Headline = "Zuzu City ore prices jumped";
        episode.Effect = new WorldEffectPlan
        {
            HandlerId = "price",
            Kind = EconomicEffectKinds.SellBonus,
            CategoryGroupId = "minerals",
            Magnitude = 1.70,
            DurationDays = 2,
            DisplayText = "Market effect: Mineral sale price x1.70 for 2 days"
        };

        service.Deliver(episode, DisplayName);

        Assert.All(sink.Calls, call => Assert.Contains("Zuzu City ore prices jumped", call.Text));
        Assert.All(sink.Calls, call => Assert.Contains("x1.70", call.Text));
        Assert.All(sink.Calls, call => Assert.Contains("2 days", call.Text));
    }
    private static string DisplayName(string npcName)
    {
        return npcName == "Emily" ? "Emily" : npcName;
    }

    private static TvEpisode Episode(int importance)
    {
        return new TvEpisode
        {
            Id = "world_news_1_spring_12",
            LocationName = "Zuzu City",
            Importance = importance,
            EffectMemoryFact = "Demand for artisan goods rose",
            TargetedAudience = new TargetedNewsAudiencePlan
            {
                EpisodeId = "world_news_1_spring_12",
                AnchorNpcName = "Emily",
                CircleId = "sisters",
                MatchedInterestTags = new List<string> { "art" },
                Recipients = new List<TargetedNewsAudienceRecipient>
                {
                    new() { NpcName = "Emily", Role = TargetedNewsAudienceRole.Anchor },
                    new() { NpcName = "Haley", Role = TargetedNewsAudienceRole.CircleMember }
                }
            }
        };
    }

    private sealed class RecordingSink : ITargetedMemorySink
    {
        public bool Available { get; set; } = true;
        public bool Accept { get; set; } = true;
        public List<Call> Calls { get; } = new();

        public bool IsAvailable => this.Available;

        public bool TryInjectTargetedMemory(
            string npcName, string memoryId, string text, string sourceType, int retentionDays, int priority = 50)
        {
            this.Calls.Add(new Call(npcName, memoryId, text, sourceType, retentionDays, priority));
            return this.Accept;
        }
    }

    private sealed record Call(
        string NpcName,
        string MemoryId,
        string Text,
        string SourceType,
        int RetentionDays,
        int Priority);

    [Fact]
    public void DeliverPending_RecoversOnlyPendingEpisodes()
    {
        var sink = new RecordingSink();
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode delivered = Episode(importance: 3);
        delivered.TargetedAudience!.Recipients.ForEach(recipient => recipient.DeliveryStatus = TargetedNewsDeliveryStatus.Delivered);
        TvEpisode pending = Episode(importance: 3);
        pending.Id = "world_news_1_spring_13";
        pending.TargetedAudience!.EpisodeId = pending.Id;
        pending.TargetedAudience.Recipients.ForEach(recipient => recipient.DeliveryStatus = TargetedNewsDeliveryStatus.Pending);

        int count = service.DeliverPending(new[] { delivered, pending }, DisplayName);

        Assert.Equal(1, count);
        Assert.Equal(2, sink.Calls.Count);
    }

    [Fact]
    public void DeliverPending_CanRetryAfterSinkBecomesAvailable()
    {
        var sink = new RecordingSink { Available = false };
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 3);

        Assert.Equal(0, service.DeliverPending(new[] { episode }, DisplayName));
        sink.Available = true;
        Assert.Equal(1, service.DeliverPending(new[] { episode }, DisplayName));
        Assert.Equal(2, sink.Calls.Count);
    }

    [Fact]
    public void DeliverPending_MarksExpiredPendingRecipientsSkippedWithoutCallingSink()
    {
        var sink = new RecordingSink();
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 1);
        episode.Year = 1;
        episode.Season = "spring";
        episode.Day = 1;

        bool saved = false;
        int count = service.DeliverPending(
            new[] { episode },
            DisplayName,
            () => saved = true,
            currentTotalDay: 1);

        Assert.Equal(0, count);
        Assert.True(saved);
        Assert.Empty(sink.Calls);
        Assert.All(
            episode.TargetedAudience!.Recipients,
            recipient => Assert.Equal(TargetedNewsDeliveryStatus.Skipped, recipient.DeliveryStatus));
    }

    [Fact]
    public void DeliverPending_RecoversPendingNewsStillInsideRetentionWindow()
    {
        var sink = new RecordingSink();
        var service = new TargetedNewsDeliveryService(sink, TestLongContent.Load("default"));
        TvEpisode episode = Episode(importance: 2);
        episode.Year = 1;
        episode.Season = "spring";
        episode.Day = 1;

        int count = service.DeliverPending(
            new[] { episode },
            DisplayName,
            currentTotalDay: 2);

        Assert.Equal(1, count);
        Assert.Equal(2, sink.Calls.Count);
    }
}