using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommercePageLayoutTests
{
    [Theory]
    [InlineData(640, 360)]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    public void ConfirmLayout_KeepsNoteAndPrimaryActionSeparate(int width, int height)
    {
        WorldCommerceLayout shell = WorldCommerceLayout.Calculate(new WorldCommerceRect(0, 0, width, height));
        WorldCommerceRect body = WorldCommercePageLayout.BodySurface(shell);
        WorldCommerceRect primary = WorldCommercePageLayout.PrimaryButton(body);
        WorldCommerceRect note = WorldCommercePageLayout.NoteInput(body);

        AssertInside(body, primary);
        AssertInside(body, note);
        Assert.False(Intersects(primary, note));
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    public void BrowseLayout_KeepsSearchAboveGrid(int width, int height)
    {
        WorldCommerceLayout shell = WorldCommerceLayout.Calculate(new WorldCommerceRect(0, 0, width, height));
        WorldCommerceRect content = ToRectangle(shell.Content);
        WorldCommerceRect search = WorldCommercePageLayout.ProductSearchInput(ToRect(content));
        WorldCommerceRect grid = WorldCommercePageLayout.ProductGridArea(ToRect(content));

        AssertInside(content, search);
        AssertInside(content, grid);
        Assert.False(Intersects(search, grid));
        Assert.True(grid.Height >= 90);
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    public void RecipientLayout_KeepsSearchAboveList(int width, int height)
    {
        WorldCommerceLayout shell = WorldCommerceLayout.Calculate(new WorldCommerceRect(0, 0, width, height));
        WorldCommerceRect body = WorldCommercePageLayout.BodySurface(shell);
        WorldCommerceRect search = WorldCommercePageLayout.RecipientSearchInput(body);
        WorldCommerceRect list = WorldCommercePageLayout.RecipientListArea(body);

        AssertInside(body, search);
        AssertInside(body, list);
        Assert.False(Intersects(search, list));
        Assert.True(list.Height >= 40);
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    public void ButtonLabel_StaysInsideButton(int width, int height)
    {
        WorldCommerceLayout shell = WorldCommerceLayout.Calculate(new WorldCommerceRect(0, 0, width, height));
        WorldCommerceRect body = WorldCommercePageLayout.BodySurface(shell);
        WorldCommerceRect button = WorldCommercePageLayout.PrimaryButton(body);
        WorldCommerceRect label = WorldCommercePageLayout.ButtonLabel(button, hasIcon: true);

        AssertInside(button, label);
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    public void ProductNameEditor_KeepsControlsInsidePanel(int width, int height)
    {
        WorldCommerceLayout shell = WorldCommerceLayout.Calculate(new WorldCommerceRect(0, 0, width, height));
        WorldCommerceRect body = WorldCommercePageLayout.BodySurface(shell);
        WorldCommerceProductNameLayout editor = WorldCommercePageLayout.ProductNameEditor(body);

        AssertInside(body, editor.Panel);
        AssertInside(editor.Panel, editor.Input);
        AssertInside(editor.Panel, editor.Save);
        AssertInside(editor.Panel, editor.Cancel);
        AssertInside(editor.Panel, editor.Reset);
        Assert.False(Intersects(editor.Input, editor.Save));
        Assert.False(Intersects(editor.Save, editor.Cancel));
        Assert.False(Intersects(editor.Cancel, editor.Reset));
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    public void KnowledgeLayout_KeepsCustomNameActionAboveKnowledgeFields(int width, int height)
    {
        WorldCommerceLayout shell = WorldCommerceLayout.Calculate(new WorldCommerceRect(0, 0, width, height));
        WorldCommerceRect body = WorldCommercePageLayout.BodySurface(shell);
        WorldCommerceRect name = WorldCommercePageLayout.ProductNameButton(body);
        WorldCommerceKnowledgeLayout fields = WorldCommercePageLayout.KnowledgeFields(body);

        AssertInside(body, name);
        Assert.False(Intersects(name, fields.Content));
        Assert.True(name.Bottom <= fields.Content.Top);
    }

    [Theory]
    [InlineData(640, 360)]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    public void KnowledgeLayout_KeepsFieldsAndTogglesAboveSave(int width, int height)
    {
        WorldCommerceLayout shell = WorldCommerceLayout.Calculate(new WorldCommerceRect(0, 0, width, height));
        WorldCommerceRect body = WorldCommercePageLayout.BodySurface(shell);
        WorldCommerceRect primary = WorldCommercePageLayout.PrimaryButton(body);
        WorldCommerceKnowledgeLayout fields = WorldCommercePageLayout.KnowledgeFields(body);

        AssertInside(body, fields.Content);
        AssertInside(body, fields.Keywords);
        AssertInside(body, fields.Toggles);
        Assert.False(Intersects(fields.Content, fields.Keywords));
        Assert.False(Intersects(fields.Keywords, fields.Toggles));
        Assert.True(fields.Toggles.Bottom <= primary.Top - 4);
        AssertInside(fields.Toggles, fields.MatchAny);
        AssertInside(fields.Toggles, fields.MatchAll);
        AssertInside(fields.Toggles, fields.Enabled);
        Assert.False(Intersects(fields.MatchAny, fields.MatchAll));
        Assert.False(Intersects(fields.MatchAll, fields.Enabled));

        int minimumContent = width >= 1280 ? 120 : 56;
        int minimumKeywords = width >= 1280 ? 72 : 44;
        Assert.True(fields.Content.Height >= minimumContent);
        Assert.True(fields.Keywords.Height >= minimumKeywords);

        WorldCommerceRect contentBox = WorldCommercePageLayout.MultilineInputBox(fields.Content);
        WorldCommerceRect keywordsBox = WorldCommercePageLayout.MultilineInputBox(fields.Keywords);
        AssertInside(fields.Content, contentBox);
        AssertInside(fields.Keywords, keywordsBox);
        Assert.False(Intersects(contentBox, keywordsBox));
        Assert.True(keywordsBox.Bottom <= fields.Toggles.Top);
    }

    private static WorldCommerceRect ToRect(WorldCommerceRect value)
    {
        return value;
    }

    private static WorldCommerceRect ToRectangle(WorldCommerceRect value)
    {
        return value;
    }

    private static bool Intersects(WorldCommerceRect left, WorldCommerceRect right)
    {
        return left.Left < right.Right
            && right.Left < left.Right
            && left.Top < right.Bottom
            && right.Top < left.Bottom;
    }

    private static void AssertInside(WorldCommerceRect outer, WorldCommerceRect inner)
    {
        Assert.True(inner.Width > 0);
        Assert.True(inner.Height > 0);
        Assert.True(inner.Left >= outer.Left);
        Assert.True(inner.Top >= outer.Top);
        Assert.True(inner.Right <= outer.Right);
        Assert.True(inner.Bottom <= outer.Bottom);
    }
}
