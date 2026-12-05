using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvTypewriterTests
{
    [Fact]
    public void Start_ShowsNothingUntilUpdated()
    {
        var typewriter = new TvTypewriter(20);

        typewriter.Start("day-1", "今天有新闻。");

        Assert.Equal("", typewriter.VisibleText);
        Assert.True(typewriter.IsActive);
        Assert.False(typewriter.IsComplete);
    }

    [Fact]
    public void Update_RevealsCharactersAtConfiguredSpeedAcrossFrames()
    {
        var typewriter = new TvTypewriter(20);
        typewriter.Start("day-1", "abcdefghij");

        typewriter.Update(0.1);
        Assert.Equal("ab", typewriter.VisibleText);

        typewriter.Update(0.1);
        Assert.Equal("abcd", typewriter.VisibleText);
    }

    [Fact]
    public void Update_AtEnd_CompletesAndReportsCompletionOnce()
    {
        var typewriter = new TvTypewriter(20);
        typewriter.Start("day-1", "abc");

        bool firstCompletion = typewriter.Update(10);
        bool secondCompletion = typewriter.Update(10);

        Assert.True(firstCompletion);
        Assert.False(secondCompletion);
        Assert.Equal("abc", typewriter.VisibleText);
        Assert.False(typewriter.IsActive);
        Assert.True(typewriter.IsComplete);
    }

    [Fact]
    public void RevealAll_CompletesImmediatelyAndReportsCompletionOnce()
    {
        var typewriter = new TvTypewriter(20);
        typewriter.Start("day-1", "完整正文");

        bool firstCompletion = typewriter.RevealAll();
        bool secondCompletion = typewriter.RevealAll();

        Assert.True(firstCompletion);
        Assert.False(secondCompletion);
        Assert.Equal("完整正文", typewriter.VisibleText);
        Assert.True(typewriter.IsComplete);
    }
}
