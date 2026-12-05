using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeTextEditorTests
{
    [Fact]
    public void InsertUsesTheCaretInsteadOfAppendingToTheEnd()
    {
        var editor = new WorldKnowledgeTextEditBuffer(multiline: false, maxLength: 100);
        editor.SetText("Hello world");
        editor.MoveTo(5);

        editor.Insert(",");

        Assert.Equal("Hello, world", editor.Text);
        Assert.Equal(6, editor.CaretIndex);
    }

    [Fact]
    public void BackspaceAndDeleteRemoveTextBesideTheCaret()
    {
        var editor = new WorldKnowledgeTextEditBuffer(multiline: false, maxLength: 100);
        editor.SetText("abcd");
        editor.MoveTo(2);

        editor.Backspace();
        Assert.Equal("acd", editor.Text);
        Assert.Equal(1, editor.CaretIndex);

        editor.MoveTo(1);
        editor.Delete();
        Assert.Equal("ad", editor.Text);
        Assert.Equal(1, editor.CaretIndex);
    }

    [Fact]
    public void SingleLineFieldsFlattenLineBreaks()
    {
        var editor = new WorldKnowledgeTextEditBuffer(multiline: false, maxLength: 100);

        editor.Insert("first\r\nsecond\nthird");

        Assert.Equal("first second third", editor.Text);
    }

    [Fact]
    public void LayoutKeepsOriginalOffsetsForWrappedChineseText()
    {
        var lines = WorldKnowledgeTextLayout.Build("祖祖城是山谷外最大的城市", Measure, 10);

        Assert.Equal(new[] { "祖祖城是山", "谷外最大的", "城市" }, lines.Select(line => line.Text));
        Assert.Equal(new[] { 0, 5, 10 }, lines.Select(line => line.StartIndex));
        Assert.Equal("祖祖城是山谷外最大的城市", string.Concat(lines.Select(line => line.Text)));
    }

    [Fact]
    public void ClickingTheMiddleOfALineMapsToTheNearestCharacterBoundary()
    {
        string text = "祖祖城是山谷外最大的城市";
        var line = WorldKnowledgeTextLayout.Build(text, Measure, 10)[0];

        int caret = WorldKnowledgeTextLayout.FindCaretIndex(text, line, 4, Measure);

        Assert.Equal(2, caret);
    }

    private static float Measure(string text) =>
        text.Sum(c => c is >= '⺀' and <= '鿿' or >= '＀' and <= '￯' ? 2 : 1);
}