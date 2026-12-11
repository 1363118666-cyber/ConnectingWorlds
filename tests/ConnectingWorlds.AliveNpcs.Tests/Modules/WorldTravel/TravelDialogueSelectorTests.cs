using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelDialogueSelectorTests
{
    private static readonly Func<string, string> Translate = key => key switch
    {
        "world-travel.prompt.active" => "ACTIVE {destination} | {knowledge}",
        _ => ""
    };

    [Fact]
    public void Select_ReturnsActiveTripContextForCompanion()
    {
        WorldTravelSaveData state = State(
            Order(TravelOrderStatus.Active, "desert", "Calico Desert", "A hot desert.", "沙漠"));

        string prompt = TravelDialogueSelector.Select(
            TravelDialogueSnapshotBuilder.Build(state, Translate),
            Context("Abigail", "Hello!"));

        Assert.Contains("ACTIVE Desert | Calico Desert: A hot desert.", prompt);
    }

    [Fact]
    public void Select_IgnoresNpcWhoIsNotOnTheActiveTrip()
    {
        WorldTravelSaveData state = State(
            Order(TravelOrderStatus.Active, "desert", "Calico Desert", "A hot desert.", "沙漠"));

        string prompt = TravelDialogueSelector.Select(
            TravelDialogueSnapshotBuilder.Build(state, Translate),
            Context("Sebastian", "Hello!"));

        Assert.Equal("", prompt);
    }

    [Fact]
    public void Select_DoesNotInjectReturnedContextAfterTripEnds()
    {
        WorldTravelSaveData state = State(
            Order(TravelOrderStatus.Completed, "desert", "Calico Desert", "A hot desert.", "沙漠"));

        string prompt = TravelDialogueSelector.Select(
            TravelDialogueSnapshotBuilder.Build(state, Translate),
            Context("Abigail", "How was the trip?"));

        Assert.Equal("", prompt);
    }

    [Fact]
    public void SnapshotBuilder_IncludesOnlyActiveTrips()
    {
        TravelOrder active = Order(
            TravelOrderStatus.Active,
            "active",
            "Calico Desert",
            "A hot desert.",
            "沙漠");
        TravelOrder completed = Order(
            TravelOrderStatus.Completed,
            "completed",
            "Calico Desert",
            "A hot desert.",
            "沙漠");
        TravelOrder cancelled = Order(
            TravelOrderStatus.CancelledRefunded,
            "cancelled",
            "Calico Desert",
            "A hot desert.",
            "沙漠");
        WorldTravelSaveData state = State(active, completed, cancelled);

        TravelDialogueStateSnapshot snapshot = TravelDialogueSnapshotBuilder.Build(state, Translate);

        TravelDialogueOrderSnapshot order = Assert.Single(snapshot.Orders);
        Assert.Equal("active", order.OrderId);
        Assert.Contains("ACTIVE Desert", order.ActivePromptBlock);
    }

    private static TravelDialogueContext Context(string npcName, string playerMessage) => new()
    {
        NpcName = npcName,
        PlayerMessage = playerMessage,
        NpcLine = "Hello.",
        ContextType = "daily"
    };

    private static WorldTravelSaveData State(params TravelOrder[] orders) => new()
    {
        Orders = new List<TravelOrder>(orders)
    };

    private static TravelOrder Order(
        TravelOrderStatus status,
        string orderId,
        string title,
        string knowledge,
        string keyword)
    {
        var order = new TravelOrder
        {
            OrderId = orderId,
            DestinationId = "destination-" + orderId,
            DestinationNameSnapshot = "Desert",
            KnowledgeTitleSnapshot = title,
            KnowledgeTextSnapshot = knowledge,
            KeywordSnapshots = new List<string> { keyword },
            Status = status,
            CompletedUtc = status == TravelOrderStatus.Completed ? DateTime.UtcNow : null,
            CompanionNpcNames = new List<string> { "Abigail" }
        };
        order.Normalize();
        return order;
    }
}