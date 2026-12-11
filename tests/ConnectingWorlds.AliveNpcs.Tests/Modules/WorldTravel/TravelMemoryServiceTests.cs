using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelMemoryServiceTests
{
    private static readonly Func<string, string> Translate = key => key switch
    {
        "world-travel.memory.trip" => "I traveled with the farmer to {destination}. {knowledge}",
        "world-travel.memory.no-show" => "The farmer missed the trip to {destination}.",
        _ => ""
    };

    [Fact]
    public void InjectTripMemories_WritesOneStableTwoDayMemoryPerCompanion()
    {
        TravelOrder order = Order();
        var sink = new FakeSink();

        int injected = TravelMemoryService.InjectTripMemories(order, sink, Translate);

        Assert.Equal(2, injected);
        Assert.Equal(2, sink.Injected.Count);
        Assert.Equal("world_travel.trip.trip-1.Abigail", sink.Injected[0].MemoryId);
        Assert.Equal("world_travel.trip", sink.Injected[0].SourceType);
        Assert.All(sink.Injected, memory => Assert.Equal(80, memory.Priority));
        Assert.Equal(2, sink.Injected[0].RetentionDays);
        Assert.Equal("I traveled with the farmer to Desert. Zuzu City: A hot desert.", sink.Injected[0].Text);
        Assert.Equal("world_travel.trip.trip-1.Sebastian", sink.Injected[1].MemoryId);
    }

    [Fact]
    public void InjectNoShowMemories_WritesFourteenDayMemoryOnce()
    {
        TravelOrder order = Order();
        var sink = new FakeSink();

        int injected = TravelMemoryService.InjectNoShowMemories(order, sink, Translate);
        int repeated = TravelMemoryService.InjectNoShowMemories(order, sink, Translate);

        Assert.Equal(2, injected);
        Assert.Equal(0, repeated);
        Assert.All(order.Companions, companion => Assert.True(companion.NoShowMemoryInjected));
        Assert.Equal(2, sink.Injected.Count);
        Assert.Equal("world_travel.no_show.trip-1.Abigail", sink.Injected[0].MemoryId);
        Assert.Equal("world_travel.no_show", sink.Injected[0].SourceType);
        Assert.Equal(14, sink.Injected[0].RetentionDays);
        Assert.All(sink.Injected, memory => Assert.Equal(90, memory.Priority));
        Assert.Contains("to Desert", sink.Injected[0].Text);
    }

    [Fact]
    public void InjectReturnedTripMemories_RetriesOnlyFailedCompanionsWithoutExtendingExpiry()
    {
        TravelOrder order = Order();
        order.Status = TravelOrderStatus.Completed;
        order.CompletedTotalDay = 10;
        var sink = new FakeSink();
        sink.FailForNpc.Add("Abigail");

        int first = TravelMemoryService.InjectReturnedTripMemories(order, sink, Translate, 10);

        Assert.Equal(1, first);
        Assert.False(order.Companions[0].ReturnedTripMemoryInjected);
        Assert.True(order.Companions[1].ReturnedTripMemoryInjected);
        Assert.Equal(2, sink.Injected[0].RetentionDays);

        sink.FailForNpc.Clear();
        int retry = TravelMemoryService.InjectReturnedTripMemories(order, sink, Translate, 11);

        Assert.Equal(1, retry);
        Assert.True(order.Companions[0].ReturnedTripMemoryInjected);
        Assert.Equal(2, sink.Injected.Count);
        Assert.Equal(1, sink.Injected[1].RetentionDays);
    }

    [Fact]
    public void InjectReturnedTripMemories_DoesNotResurrectLegacyCompletedOrder()
    {
        TravelOrder order = Order();
        order.Status = TravelOrderStatus.Completed;
        order.CompletedTotalDay = 0;
        var sink = new FakeSink();

        int injected = TravelMemoryService.InjectReturnedTripMemories(order, sink, Translate, 10);

        Assert.Equal(0, injected);
        Assert.Empty(sink.Injected);
    }

    [Fact]
    public void InjectReturnedTripMemories_SkipsExpiredOrder()
    {
        TravelOrder order = Order();
        order.Status = TravelOrderStatus.Completed;
        order.CompletedTotalDay = 10;
        var sink = new FakeSink();

        int injected = TravelMemoryService.InjectReturnedTripMemories(order, sink, Translate, 12);

        Assert.Equal(0, injected);
        Assert.Empty(sink.Injected);
    }
    private static TravelOrder Order()
    {
        var order = new TravelOrder
        {
            OrderId = "trip-1",
            DestinationId = "destination-desert",
            DestinationNameSnapshot = "Desert",
            KnowledgeTitleSnapshot = "Zuzu City",
            KnowledgeTextSnapshot = "A hot desert.",
            Status = TravelOrderStatus.Active,
            CompanionNpcNames = new List<string> { "Abigail", "Sebastian" }
        };
        order.Normalize();
        return order;
    }

    private sealed class FakeSink : ITargetedMemorySink
    {
        public bool IsAvailable => true;
        public List<InjectedMemory> Injected { get; } = new();
        public HashSet<string> FailForNpc { get; } = new(StringComparer.OrdinalIgnoreCase);

        public bool TryInjectTargetedMemory(
            string npcName,
            string memoryId,
            string text,
            string sourceType,
            int retentionDays, int priority = 50)
        {
            if (this.FailForNpc.Contains(npcName))
                return false;

            this.Injected.Add(new InjectedMemory(
                npcName,
                memoryId,
                text,
                sourceType,
                retentionDays,
                priority));
            return true;
        }
    }

    private sealed record InjectedMemory(
        string NpcName,
        string MemoryId,
        string Text,
        string SourceType,
        int RetentionDays,
        int Priority);
}