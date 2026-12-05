using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Multiline commerce editor with click-to-place caret and keyboard navigation.</summary>
internal sealed class WorldCommerceMultilineTextInput : IKeyboardSubscriber
{
    private static readonly Color Ink = new(61, 42, 25);
    private const float TextScale = 0.92f;
    private const int LineHeight = 22;
    private const int TextPaddingX = 10;
    private const int MinimumTextTopPadding = 2;
    private const int MaximumTextTopPadding = 8;

    private readonly string label;
    private readonly Action<string> commit;
    private readonly WorldCommerceTextEditBuffer editor;
    private bool selected;
    private int scrollLine;

    public WorldCommerceMultilineTextInput(
        string label,
        Rectangle bounds,
        string value,
        Action<string> commit,
        int maxLength)
    {
        this.label = label ?? "";
        this.Bounds = bounds;
        this.commit = commit;
        this.editor = new WorldCommerceTextEditBuffer(multiline: true, maxLength);
        this.editor.SetText(value);
    }

    public Rectangle Bounds { get; }
    public bool IsFocused => this.selected;
    public string Value => this.editor.Text;

    public bool Selected
    {
        get => this.selected;
        set => this.selected = value;
    }

    public void Draw(SpriteBatch b)
    {
        DrawSmallText(
            b,
            this.label,
            new Vector2(this.Bounds.X, this.Bounds.Y),
            new Color(61, 42, 25),
            0.9f);
        Rectangle box = BoxBounds();
        b.Draw(Game1.staminaRect, box, Ink);
        b.Draw(
            Game1.staminaRect,
            new Rectangle(box.X + 2, box.Y + 2, Math.Max(1, box.Width - 4), Math.Max(1, box.Height - 4)),
            new Color(255, 249, 235));
        b.Draw(
            Game1.staminaRect,
            new Rectangle(box.X + 4, box.Y + 4, Math.Max(1, box.Width - 8), 2),
            new Color(241, 211, 144));

        int textX = box.X + TextPaddingX;
        int textY = TextTop(box);
        int textWidth = TextWidth();
        List<WorldCommerceTextLine> lines = WorldCommerceTextLayout.Build(
            this.Value,
            Measure,
            textWidth);
        int visible = VisibleLineCount();
        this.scrollLine = Math.Clamp(this.scrollLine, 0, Math.Max(0, lines.Count - visible));
        for (int row = 0; row < visible && this.scrollLine + row < lines.Count; row++)
        {
            DrawSmallText(
                b,
                lines[this.scrollLine + row].Text,
                new Vector2(textX, textY + row * LineHeight),
                new Color(61, 42, 25),
                TextScale);
        }

        if (!ShouldDrawCaret())
            return;

        int caretLineIndex = FindCaretLine(lines);
        if (caretLineIndex < this.scrollLine || caretLineIndex >= this.scrollLine + visible)
            return;

        WorldCommerceTextLine caretLine = lines[caretLineIndex];
        int local = Math.Clamp(this.editor.CaretIndex - caretLine.StartIndex, 0, caretLine.Length);
        int caretX = textX + (int)Math.Ceiling(Measure(caretLine.Text[..local]));
        int caretY = textY + (caretLineIndex - this.scrollLine) * LineHeight;
        b.Draw(Game1.staminaRect, new Rectangle(caretX, caretY + 1, 2, 19), Ink);
    }

    public bool Contains(int x, int y)
    {
        return this.Bounds.Contains(x, y);
    }

    public void Focus(int x, int y)
    {
        this.selected = true;
        if (Game1.keyboardDispatcher is not null)
            Game1.keyboardDispatcher.Subscriber = this;
        this.SetCaretFromPoint(x, y);
        this.EnsureCaretVisible();
    }

    public void Blur()
    {
        if (!this.selected)
            return;

        this.selected = false;
        if (Game1.keyboardDispatcher is not null && ReferenceEquals(Game1.keyboardDispatcher.Subscriber, this))
            Game1.keyboardDispatcher.Subscriber = null;
        this.commit(Sanitize(this.Value));
    }

    public void Scroll(int direction)
    {
        List<WorldCommerceTextLine> lines = WorldCommerceTextLayout.Build(this.Value, Measure, TextWidth());
        int visible = VisibleLineCount();
        this.scrollLine = Math.Clamp(
            this.scrollLine - Math.Sign(direction),
            0,
            Math.Max(0, lines.Count - visible));
    }

    public void RecieveTextInput(char inputChar)
    {
        if (!this.selected)
            return;

        this.editor.Insert(inputChar.ToString());
        this.EnsureCaretVisible();
    }

    public void RecieveTextInput(string text)
    {
        if (!this.selected)
            return;

        this.editor.Insert(text);
        this.EnsureCaretVisible();
    }

    public void RecieveCommandInput(char command)
    {
        if (!this.selected)
            return;

        switch (command)
        {
            case '\b':
                this.editor.Backspace();
                this.EnsureCaretVisible();
                break;
            case '\r':
                this.editor.Insert("\n");
                this.EnsureCaretVisible();
                break;
            case '\t':
                this.Blur();
                break;
        }
    }

    public void RecieveSpecialInput(Keys key)
    {
        if (!this.selected)
            return;

        switch (key)
        {
            case Keys.Left:
                this.editor.Move(-1);
                break;
            case Keys.Right:
                this.editor.Move(1);
                break;
            case Keys.Home:
                this.editor.MoveTo(this.CurrentLineStart());
                break;
            case Keys.End:
                this.editor.MoveTo(this.CurrentLineEnd());
                break;
            case Keys.Delete:
                this.editor.Delete();
                break;
            case Keys.Up:
                this.MoveVertical(-1);
                break;
            case Keys.Down:
                this.MoveVertical(1);
                break;
            default:
                return;
        }

        this.EnsureCaretVisible();
    }

    private Rectangle BoxBounds()
    {
        WorldCommerceRect box = WorldCommercePageLayout.MultilineInputBox(
            new WorldCommerceRect(
                this.Bounds.X,
                this.Bounds.Y,
                this.Bounds.Width,
                this.Bounds.Height));
        return new Rectangle(box.X, box.Y, box.Width, box.Height);
    }

    private void SetCaretFromPoint(int x, int y)
    {
        Rectangle box = BoxBounds();
        int textX = box.X + TextPaddingX;
        int rowHeight = LineHeight;
        List<WorldCommerceTextLine> lines = WorldCommerceTextLayout.Build(this.Value, Measure, TextWidth());
        int row = Math.Max(0, (y - TextTop(box)) / rowHeight);
        int lineIndex = Math.Clamp(this.scrollLine + row, 0, lines.Count - 1);
        int caret = WorldCommerceTextLayout.FindCaretIndex(
            this.Value,
            lines[lineIndex],
            Math.Max(0, x - textX),
            Measure);
        this.editor.MoveTo(caret);
    }

    private void MoveVertical(int direction)
    {
        List<WorldCommerceTextLine> lines = WorldCommerceTextLayout.Build(this.Value, Measure, TextWidth());
        int current = FindCaretLine(lines);
        int target = Math.Clamp(current + direction, 0, lines.Count - 1);
        if (target == current)
            return;

        WorldCommerceTextLine currentLine = lines[current];
        int local = Math.Clamp(this.editor.CaretIndex - currentLine.StartIndex, 0, currentLine.Length);
        float x = Measure(currentLine.Text[..local]);
        this.editor.MoveTo(WorldCommerceTextLayout.FindCaretIndex(
            this.Value,
            lines[target],
            x,
            Measure));
    }

    private int FindCaretLine(IReadOnlyList<WorldCommerceTextLine> lines)
    {
        int found = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            WorldCommerceTextLine line = lines[i];
            if (this.editor.CaretIndex < line.StartIndex
                || this.editor.CaretIndex > line.StartIndex + line.Length)
            {
                continue;
            }

            found = i;
        }

        return found;
    }

    private void EnsureCaretVisible()
    {
        List<WorldCommerceTextLine> lines = WorldCommerceTextLayout.Build(this.Value, Measure, TextWidth());
        int caretLine = FindCaretLine(lines);
        int visible = VisibleLineCount();
        if (caretLine < this.scrollLine)
            this.scrollLine = caretLine;
        else if (caretLine >= this.scrollLine + visible)
            this.scrollLine = caretLine - visible + 1;
    }

    private int VisibleLineCount()
    {
        return Math.Max(1, (BoxBounds().Height - 4) / LineHeight);
    }

    private int TextWidth()
    {
        return Math.Max(20, this.Bounds.Width - TextPaddingX * 2);
    }

    private static int TextTop(Rectangle box)
    {
        int centered = (box.Height - LineHeight) / 2;
        return box.Y + Math.Clamp(centered, MinimumTextTopPadding, MaximumTextTopPadding);
    }

    private float Measure(string text)
    {
        return Game1.smallFont.MeasureString(text).X * TextScale;
    }

    private int CurrentLineStart()
    {
        int index = this.Value.LastIndexOf('\n', Math.Max(0, this.editor.CaretIndex - 1));
        return index < 0 ? 0 : index + 1;
    }

    private int CurrentLineEnd()
    {
        int index = this.Value.IndexOf('\n', this.editor.CaretIndex);
        return index < 0 ? this.Value.Length : index;
    }

    private bool ShouldDrawCaret()
    {
        return this.selected
            && Game1.currentGameTime.TotalGameTime.TotalMilliseconds % 1000.0 < 550.0;
    }

    private static string Sanitize(string text)
    {
        return (text ?? "")
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Replace("^", " ")
            .Trim();
    }

    private static void DrawSmallText(
        SpriteBatch b,
        string text,
        Vector2 position,
        Color color,
        float scale)
    {
        b.DrawString(Game1.smallFont, text, position + new Vector2(1f, 1f), Color.Black * 0.16f, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }
}