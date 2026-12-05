using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeTextWrapTests
{
    private static float Measure(string text) =>
        text.Sum(c => c is >= '⺀' and <= '鿿' or >= '＀' and <= '￯' ? 2 : 1);

    [Fact]
    public void ChineseTextWithoutSpacesBreaksBetweenCharacters()
    {
        var lines = WorldKnowledgeTextWrap.Wrap("祖祖城是山谷外最大的城市", Measure, 10);

        Assert.Equal(new[] { "祖祖城是山", "谷外最大的", "城市" }, lines);
    }

    [Fact]
    public void LatinTextStillBreaksAtSpaces()
    {
        var lines = WorldKnowledgeTextWrap.Wrap("The quick brown fox", Measure, 10);

        Assert.Equal(new[] { "The quick", "brown fox" }, lines);
    }

    [Fact]
    public void ClosingPunctuationDoesNotStartALine()
    {
        var lines = WorldKnowledgeTextWrap.Wrap("我去了矿井，然后「你好」。", Measure, 10);

        Assert.DoesNotContain(lines, line => "，。」".Contains(line[0]));
        Assert.Equal("我去了矿井，然后「你好」。", string.Concat(lines));
    }

    [Fact]
    public void ExplicitLineBreaksAndBlankLinesAreKept()
    {
        var lines = WorldKnowledgeTextWrap.Wrap("第一行\r\n\n第二行", Measure, 20);

        Assert.Equal(new[] { "第一行", "", "第二行" }, lines);
    }
}