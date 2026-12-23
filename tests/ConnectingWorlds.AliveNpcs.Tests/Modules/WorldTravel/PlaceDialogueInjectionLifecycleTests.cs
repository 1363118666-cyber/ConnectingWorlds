using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class PlaceDialogueInjectionLifecycleTests
{
    [Fact]
    public void Registration_UsesImmutableSnapshotAndDisposesExactlyOnce()
    {
        var registrar = new FakeRegistrar();
        WorldPlaceSaveData data = State();
        PlaceSnapshot? snapshot = null;
        var injection = new PlaceDialogueInjection(registrar, () =>
        {
            snapshot ??= new PlaceSnapshot(data, new[] { Entry() });
            return snapshot;
        }, "places");
        injection.Activate();
        Assert.True(injection.IsActive);
        _ = registrar.Provider!(new PlaceDialogueContext
        {
            Trigger = PlaceDialogueContext.NpcOpeningTrigger,
            LocationUniqueName = "Custom_SeafoodCabin",
            PlayerTileX = 11,
            PlayerTileY = 6,
            ParticipantNpcNames = new[] { "Abigail" }
        });
        data.Bindings.Clear();

        string prompt = registrar.Provider!(new PlaceDialogueContext
        {
            Trigger = PlaceDialogueContext.NpcOpeningTrigger,
            LocationUniqueName = "Custom_SeafoodCabin",
            PlayerTileX = 11,
            PlayerTileY = 6,
            ParticipantNpcNames = new[] { "Abigail" }
        }) ?? "";

        Assert.Contains("Seafood Cabin", prompt);
        injection.Deactivate();
        Assert.False(injection.IsActive);
        Assert.Equal(1, registrar.DisposedCount);
    }

    [Fact]
    public void ProviderReturnsNullOutsideABoundArea()
    {
        var registrar = new FakeRegistrar();
        var injection = new PlaceDialogueInjection(registrar, () => new PlaceSnapshot(State(), new[] { Entry() }), "places");
        injection.Activate();
        string? prompt = registrar.Provider!(new PlaceDialogueContext
        {
            LocationUniqueName = "Custom_SeafoodCabin",
            PlayerTileX = 99,
            PlayerTileY = 99,
            ParticipantNpcNames = new[] { "Abigail" }
        });
        Assert.Null(prompt);
    }

    [Fact]
    public void ProviderReportsTheCapturedAnchorAndMatchedPlace()
    {
        PlaceDialogueDiagnostic? diagnostic = null;
        var registrar = new FakeRegistrar();
        var injection = new PlaceDialogueInjection(
            registrar,
            () => new PlaceSnapshot(State(), new[] { Entry() }),
            "places",
            value => diagnostic = value);
        injection.Activate();

        _ = registrar.Provider!(new PlaceDialogueContext
        {
            Trigger = PlaceDialogueContext.NpcOpeningTrigger,
            LocationUniqueName = "Custom_SeafoodCabin",
            PlayerTileX = 11,
            PlayerTileY = 6,
            ParticipantNpcNames = new[] { "Abigail" }
        });

        Assert.NotNull(diagnostic);
        Assert.Equal("Custom_SeafoodCabin", diagnostic!.LocationUniqueName);
        Assert.Equal(11, diagnostic.PlayerTileX);
        Assert.Equal(6, diagnostic.PlayerTileY);
        Assert.Equal(new[] { "Abigail" }, diagnostic.ParticipantNpcNames);
        Assert.Equal("place-1", diagnostic.MatchedPlaceId);
        Assert.Equal("Seafood Cabin", diagnostic.MatchedPlaceName);
        Assert.Equal(1, diagnostic.LocationBindingCount);
        Assert.Equal(1, diagnostic.KnowledgeCatalogCount);
        Assert.Equal(1, diagnostic.BoundKnowledgeCount);
        Assert.Equal(1, diagnostic.IncludedKnowledgeCount);
        Assert.True(diagnostic.PromptChars > 0);
    }
    [Fact]
    public void FailedRegistration_IsNotReportedActive()
    {
        var registrar = new FakeRegistrar { ReturnRegistration = false };
        var injection = new PlaceDialogueInjection(
            registrar, () => PlaceSnapshot.Empty, "places");
        injection.Activate();
        Assert.False(injection.IsActive);
    }

    private static WorldPlaceSaveData State() => new()
    {
        Bindings = new List<WorldPlaceBinding>
        {
            new()
            {
                PlaceId = "place-1",
                DisplayName = "Seafood Cabin",
                LocationUniqueName = "Custom_SeafoodCabin",
                Areas = new List<PlaceTileArea> { new(10, 5, 4, 3) },
                KnowledgeEntryIds = new List<string> { "knowledge-seafood" }
            }
        }
    };

    private static WorldKnowledgeBridgeEntry Entry() => new()
    {
        Id = "knowledge-seafood",
        Title = "Seafood Cabin",
        Content = "The farmer built this cabin for seafood feasts.",
        Enabled = true
    };

    private sealed class FakeRegistrar : IPlaceDialogueContextRegistrar
    {
        public bool ReturnRegistration { get; init; } = true;
        public bool IsAvailable => true;
        public Func<PlaceDialogueContext, string?>? Provider { get; private set; }
        public int DisposedCount { get; private set; }

        public IDisposable? Register(string providerId, Func<PlaceDialogueContext, string?> provider)
        {
            Provider = provider;
            return this.ReturnRegistration ? new Subscription(() => this.DisposedCount++) : null;
        }

        private sealed class Subscription : IDisposable
        {
            private readonly Action dispose;
            public Subscription(Action dispose) => this.dispose = dispose;
            public void Dispose() => this.dispose();
        }
    }
}
