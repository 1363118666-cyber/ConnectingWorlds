using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommerceTextEditingTests
{
    [Fact]
    public void Buffer_InsertsAndBackspacesAtCaret()
    {
        var buffer = new WorldCommerceTextEditBuffer(multiline: false, maxLength: 40);
        buffer.SetText("abcd");
        buffer.MoveTo(2);

        buffer.Insert("X");
        buffer.Backspace();

        Assert.Equal("abcd", buffer.Text);
        Assert.Equal(2, buffer.CaretIndex);
    }

    [Fact]
    public void Buffer_KeepsNewlinesOnlyInMultilineMode()
    {
        var multiline = new WorldCommerceTextEditBuffer(multiline: true, maxLength: 40);
        multiline.SetText("one\ntwo");

        var singleLine = new WorldCommerceTextEditBuffer(multiline: false, maxLength: 40);
        singleLine.SetText("one\ntwo");

        Assert.Equal("one\ntwo", multiline.Text);
        Assert.Equal("one two", singleLine.Text);
    }

    [Fact]
    public void Layout_KeepsClosingCjkPunctuationOffTheNextLine()
    {
        var lines = WorldCommerceTextLayout.Build(
            "一二三，四",
            text => text.Length * 10f,
            maxWidth: 35f);

        Assert.Equal("一二", lines[0].Text);
        Assert.Equal("三，四", lines[1].Text);
        Assert.Equal(0, lines[0].StartIndex);
        Assert.Equal(2, lines[1].StartIndex);
    }

    [Fact]
    public void Layout_FindsCaretFromClickedHorizontalPosition()
    {
        var line = new WorldCommerceTextLine
        {
            StartIndex = 0,
            Length = 6,
            Text = "abcdef"
        };

        int index = WorldCommerceTextLayout.FindCaretIndex(
            "abcdef",
            line,
            x: 35,
            text => text.Length * 10f);

        Assert.Equal(4, index);
    }
}