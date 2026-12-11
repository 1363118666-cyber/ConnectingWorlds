using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelDialogueInjectionTests
{
    private static readonly Func<string, string> Translate = key => key switch
    {
        "world-travel.prompt.active" => "ACTIVE {destination} | {knowledge}",
        _ => ""
    };

    [Fact]
    public void Activate_RegistersOnlyTheTravelDialogueProvider()
    {
        WorldTravelSaveData state = State();
        var registrar = new FakeRegistrar();
        var injection = new TravelDialogueInjection(
            registrar,
            () => TravelDialogueSnapshotBuilder.Build(state, Translate),
            "world-travel");
        var context = new TravelDialogueContext
        {
            NpcName = "Abigail",
            PlayerMessage = "Hello!",
            NpcLine = "Hello."
        };

        Assert.False(injection.IsActive);
        injection.Activate();
        Assert.True(injection.IsActive);
        Assert.NotNull(registrar.Provider);
        Assert.Contains("ACTIVE Desert", registrar.Provider!(context));

        injection.Deactivate();
        Assert.False(injection.IsActive);
        Assert.True(registrar.Disposed);
    }

    private static WorldTravelSaveData State()
    {
        var order = new TravelOrder
        {
            OrderId = "trip-1",
            DestinationId = "destination-desert",
            DestinationNameSnapshot = "Desert",
            KnowledgeTitleSnapshot = "Calico Desert",
            KnowledgeTextSnapshot = "A hot desert.",
            Status = TravelOrderStatus.Active,
            CompanionNpcNames = new List<string> { "Abigail" }
        };
        order.Normalize();
        return new WorldTravelSaveData { Orders = new List<TravelOrder> { order } };
    }

    private sealed class FakeRegistrar : ITravelDialogueContextRegistrar
    {
        public bool IsAvailable => true;
        public Func<TravelDialogueContext, string?>? Provider { get; private set; }
        public bool Disposed { get; private set; }

        public IDisposable? Register(
            string providerId,
            Func<TravelDialogueContext, string?> provider)
        {
            this.Provider = provider;
            return new Subscription(() => this.Disposed = true);
        }
    }

    private sealed class Subscription : IDisposable
    {
        private readonly Action dispose;

        public Subscription(Action dispose)
        {
            this.dispose = dispose;
        }

        public void Dispose() => this.dispose();
    }
}