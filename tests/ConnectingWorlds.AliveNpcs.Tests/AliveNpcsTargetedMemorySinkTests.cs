using System;
using Xunit;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class AliveNpcsTargetedMemorySinkTests
{
    [Fact]
    public void TryInjectTargetedMemory_ForwardsStableMemoryContract()
    {
        var host = new FakeHostApi();
        var sink = new AliveNpcsTargetedMemorySink(host, "ConnectingWorlds.AliveNpcs");

        bool accepted = sink.TryInjectTargetedMemory(
            "Emily",
            "world_news:world_news_1_spring_12:Emily",
            "Zuzu City had a market shift.",
            "world_channel.news_audience",
            7,
            priority: 80);

        Assert.True(accepted);
        Assert.Equal("ConnectingWorlds.AliveNpcs", host.OwnerModId);
        Assert.NotNull(host.Memory);
        Assert.Equal("Emily", host.Memory!.NpcName);
        Assert.Equal("world_news:world_news_1_spring_12:Emily", host.Memory.MemoryId);
        Assert.Equal("Zuzu City had a market shift.", host.Memory.Text);
        Assert.Equal("world_channel.news_audience", host.Memory.SourceType);
        Assert.Equal(7, host.Memory.RetentionDays);
        Assert.Equal(80, host.Memory.Priority);
    }

    [Fact]
    public void TryInjectTargetedMemory_StillWorksWhenHostHasNoPriorityProperty()
    {
        var sink = new AliveNpcsTargetedMemorySink(
            new LegacyHostApi(),
            "ConnectingWorlds.AliveNpcs");

        bool accepted = sink.TryInjectTargetedMemory(
            "Emily",
            "id",
            "text",
            "world_channel.news_audience",
            7,
            priority: 80);

        Assert.True(accepted);
    }

    [Fact]
    public void TryInjectTargetedMemory_ReturnsFalseWhenHostThrows()
    {
        var sink = new AliveNpcsTargetedMemorySink(new ThrowingHostApi(), "ConnectingWorlds.AliveNpcs");

        bool accepted = sink.TryInjectTargetedMemory(
            "Emily", "id", "text", "world_channel.news_audience", 7);

        Assert.False(accepted);
    }

    [Fact]
    public void IsAvailable_IsFalseWhenHostHasNoTargetedMemoryMethod()
    {
        var sink = new AliveNpcsTargetedMemorySink(new object(), "ConnectingWorlds.AliveNpcs");

        Assert.False(sink.IsAvailable);
    }

    private sealed class FakeHostApi
    {
        public string OwnerModId { get; private set; } = "";
        public FakeNpcMemory? Memory { get; private set; }

        public bool InjectNpcMemory(string ownerModId, FakeNpcMemory memory)
        {
            this.OwnerModId = ownerModId;
            this.Memory = memory;
            return true;
        }
    }

    private sealed class ThrowingHostApi
    {
        public bool InjectNpcMemory(string ownerModId, FakeNpcMemory memory)
        {
            throw new InvalidOperationException("host failure");
        }
    }

    private sealed class FakeNpcMemory
    {
        public string NpcName { get; init; } = "";
        public string MemoryId { get; init; } = "";
        public string Text { get; init; } = "";
        public string SourceType { get; init; } = "";
        public int RetentionDays { get; init; } = 7;
        public int Priority { get; init; } = 50;
    }

    private sealed class LegacyHostApi
    {
        public bool InjectNpcMemory(string ownerModId, LegacyNpcMemory memory)
        {
            return true;
        }
    }

    private sealed class LegacyNpcMemory
    {
        public string NpcName { get; init; } = "";
        public string MemoryId { get; init; } = "";
        public string Text { get; init; } = "";
        public string SourceType { get; init; } = "";
        public int RetentionDays { get; init; } = 7;
    }
}