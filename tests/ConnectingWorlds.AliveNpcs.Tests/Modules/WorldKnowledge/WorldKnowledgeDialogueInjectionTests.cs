using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeDialogueInjectionTests
{
    [Fact]
    public void ActivateRegistersAndReturnsTheMatchingPromptBlock()
    {
        var registrar = new FakeRegistrar();
        WorldKnowledgeEntry entry = Entry("farmhouse", "The farmhouse has a blue roof.", "farmhouse");
        var injection = new WorldKnowledgeDialogueInjection(
            registrar,
            () => new[] { entry },
            "world-knowledge");

        injection.Activate();
        string? result = Provider(registrar)(new WorldKnowledgeDialogueContext
        {
            NpcName = "Abigail",
            PlayerMessage = "My farmhouse has a blue roof."
        });

        Assert.Equal(1, registrar.RegisterCalls);
        Assert.Contains("The farmhouse has a blue roof.", result!);
    }

    [Fact]
    public void NoMatchReturnsAnEmptyString()
    {
        var registrar = new FakeRegistrar();
        var injection = new WorldKnowledgeDialogueInjection(
            registrar,
            () => new[] { Entry("farmhouse", "The farmhouse has a blue roof.", "farmhouse") },
            "world-knowledge");

        injection.Activate();
        string? result = Provider(registrar)(new WorldKnowledgeDialogueContext
        {
            PlayerMessage = "The weather is nice."
        });

        Assert.Equal("", result);
    }

    [Fact]
    public void RepeatedActivateRegistersOnlyOnce()
    {
        var registrar = new FakeRegistrar();
        var injection = new WorldKnowledgeDialogueInjection(
            registrar,
            () => Array.Empty<WorldKnowledgeEntry>(),
            "world-knowledge");

        injection.Activate();
        injection.Activate();

        Assert.Equal(1, registrar.RegisterCalls);
    }

    [Fact]
    public void DeactivateDisposesTheRegistrationAndAllowsReactivate()
    {
        var registrar = new FakeRegistrar();
        var injection = new WorldKnowledgeDialogueInjection(
            registrar,
            () => Array.Empty<WorldKnowledgeEntry>(),
            "world-knowledge");

        injection.Activate();
        FakeHandle first = registrar.LastHandle!;
        injection.Deactivate();

        Assert.True(first.Disposed);
        injection.Activate();
        Assert.Equal(2, registrar.RegisterCalls);
    }

    [Fact]
    public void UnavailableHostDoesNotRegister()
    {
        var registrar = new FakeRegistrar { IsAvailable = false };
        var injection = new WorldKnowledgeDialogueInjection(
            registrar,
            () => Array.Empty<WorldKnowledgeEntry>(),
            "world-knowledge");

        injection.Activate();

        Assert.Equal(0, registrar.RegisterCalls);
        Assert.False(injection.IsActive);
    }

    [Fact]
    public void ProviderReadsTheLatestEntriesSnapshotOnEveryCall()
    {
        var registrar = new FakeRegistrar();
        IReadOnlyList<WorldKnowledgeEntry> entries = Array.Empty<WorldKnowledgeEntry>();
        var injection = new WorldKnowledgeDialogueInjection(
            registrar,
            () => entries,
            "world-knowledge");

        injection.Activate();
        string? before = Provider(registrar)(new WorldKnowledgeDialogueContext
        {
            PlayerMessage = "The farmhouse is old."
        });
        entries = new[] { Entry("farmhouse", "The farmhouse has a blue roof.", "farmhouse") };
        string? after = Provider(registrar)(new WorldKnowledgeDialogueContext
        {
            PlayerMessage = "The farmhouse is old."
        });

        Assert.Equal("", before);
        Assert.Contains("blue roof", after!);
    }

    [Fact]
    public void ResetConversationClearsStickyKnowledgeWithoutUnregistering()
    {
        var registrar = new FakeRegistrar();
        WorldKnowledgeEntry entry = Entry("farmhouse", "The farmhouse has a blue roof.", "farmhouse");
        var injection = new WorldKnowledgeDialogueInjection(
            registrar,
            () => new[] { entry },
            "world-knowledge");

        injection.Activate();
        Provider(registrar)(new WorldKnowledgeDialogueContext
        {
            NpcName = "Abigail",
            PlayerMessage = "My farmhouse is old."
        });
        injection.ResetConversation();

        string? afterReset = Provider(registrar)(new WorldKnowledgeDialogueContext
        {
            NpcName = "Abigail",
            PlayerMessage = "What else?"
        });

        Assert.Equal(1, registrar.RegisterCalls);
        Assert.Equal("", afterReset);
    }

    [Fact]
    public void ReactivateClearsStickyKnowledgeFromThePreviousSave()
    {
        var registrar = new FakeRegistrar();
        WorldKnowledgeEntry entry = Entry("farmhouse", "The farmhouse has a blue roof.", "farmhouse");
        var injection = new WorldKnowledgeDialogueInjection(
            registrar,
            () => new[] { entry },
            "world-knowledge");

        injection.Activate();
        Provider(registrar)(new WorldKnowledgeDialogueContext
        {
            NpcName = "Abigail",
            PlayerMessage = "My farmhouse is old."
        });
        injection.Deactivate();
        injection.Activate();

        string? afterReload = Provider(registrar)(new WorldKnowledgeDialogueContext
        {
            NpcName = "Abigail",
            PlayerMessage = "What else?"
        });

        Assert.Equal("", afterReload);
    }

    private static Func<WorldKnowledgeDialogueContext, string?> Provider(FakeRegistrar registrar)
    {
        return Assert.IsType<Func<WorldKnowledgeDialogueContext, string?>>(registrar.Provider);
    }

    private static WorldKnowledgeEntry Entry(string id, string content, params string[] keywords)
    {
        return new WorldKnowledgeEntry
        {
            Id = id,
            Content = content,
            Keywords = keywords.ToList()
        };
    }

    private sealed class FakeRegistrar : IDialogueContextRegistrar
    {
        public bool IsAvailable { get; set; } = true;
        public int RegisterCalls { get; private set; }
        public Func<WorldKnowledgeDialogueContext, string?>? Provider { get; private set; }
        public FakeHandle? LastHandle { get; private set; }

        public IDisposable? Register(
            string providerId,
            Func<WorldKnowledgeDialogueContext, string?> provider)
        {
            this.RegisterCalls++;
            this.Provider = provider;
            this.LastHandle = new FakeHandle();
            return this.LastHandle;
        }
    }

    private sealed class FakeHandle : IDisposable
    {
        public bool Disposed { get; private set; }

        public void Dispose()
        {
            this.Disposed = true;
        }
    }
}