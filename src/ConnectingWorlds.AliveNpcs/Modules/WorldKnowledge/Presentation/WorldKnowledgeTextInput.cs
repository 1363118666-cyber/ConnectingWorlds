using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Editable single-line or wrapped field with click-to-place caret support.</summary>
internal sealed class WorldKnowledgeTextInput : IKeyboardSubscriber
{
    private const float TextScale = 0.9f;
    private const int LineHeight = 20;

    private readonly string label;
    private readonly Action<string>? onCommit;
    private readonly bool multiline;
    private readonly WorldKnowledgeTextEditBuffer editor;
    private bool selected;
    private int scrollLine;

    public Rectangle Bounds { get; }
    public bool IsFocused => this.selected;
    public string Value => this.editor.Text;

    public WorldKnowledgeTextInput(
        string label,
        Rectangle bounds,
        string value,
        Action<string>? onCommit = null,
        int maxLength = 0,
        bool multiline = false)
    {
        this.label = label;
        this.Bounds = bounds;
        this.onCommit = onCommit;
        this.multiline = multiline;
        this.editor = new WorldKnowledgeTextEditBuffer(multiline, maxLength);
        this.editor.SetText(value);
    }

    public bool Selected
    {
        get => this.selected;
        set => this.selected = value;
    }

    public void Draw(SpriteBatch b, float alpha = 1f)
    {
        DrawSmallText(b, this.label, new Vector2(this.Bounds.X, this.Bounds.Y), new Color(54, 72, 74) * alpha, 0.88f);
        Rectangle boxBounds = new Rectangle(
            this.Bounds.X,
            this.Bounds.Y + 22,
            this.Bounds.Width,
            Math.Max(38, this.Bounds.Height - 22));
        b.Draw(Game1.staminaRect, boxBounds, new Color(61, 133, 148) * alpha);
        var inner = new Rectangle(
            boxBounds.X + 2,
            boxBounds.Y + 2,
            Math.Max(1, boxBounds.Width - 4),
            Math.Max(1, boxBounds.Height - 4));
        b.Draw(Game1.staminaRect, inner, new Color(255, 252, 240) * alpha);
        b.Draw(Game1.staminaRect, new Rectangle(inner.X, inner.Y, inner.Width, 2), new Color(226, 169, 77) * alpha);

        int textX = boxBounds.X + 10;
        int textY = boxBounds.Y + 8;
        int textWidth = Math.Max(20, boxBounds.Width - 20);
        int textHeight = Math.Max(LineHeight, boxBounds.Height - 14);
        if (this.multiline)
            this.DrawMultiline(b, textX, textY, textWidth, textHeight, alpha);
        else
            this.DrawSingleLine(b, textX, textY, textWidth, alpha);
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

    public void Focus()
    {
        this.Focus(this.Bounds.Right - 12, this.Bounds.Bottom - 12);
    }

    public void Blur()
    {
        if (!this.selected)
            return;

        this.selected = false;
        if (Game1.keyboardDispatcher is not null && ReferenceEquals(Game1.keyboardDispatcher.Subscriber, this))
            Game1.keyboardDispatcher.Subscriber = null;
        this.onCommit?.Invoke(Sanitize(this.Value, this.multiline));
    }

    public void Scroll(int direction)
    {
        if (!this.multiline)
            return;

        int lineCount = WorldKnowledgeTextLayout.Build(
            this.Value,
            this.Measure,
            this.TextWidth()).Count;
        int visible = this.VisibleLineCount();
        this.scrollLine = Math.Clamp(this.scrollLine - Math.Sign(direction), 0, Math.Max(0, lineCount - visible));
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
                if (this.multiline)
                {
                    this.editor.Insert("\n");
                    this.EnsureCaretVisible();
                }
                else
                {
                    this.Blur();
                }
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

    private void DrawMultiline(
        SpriteBatch b,
        int textX,
        int textY,
        int textWidth,
        int textHeight,
        float alpha)
    {
        List<WorldKnowledgeTextLine> lines = WorldKnowledgeTextLayout.Build(this.Value, this.Measure, textWidth);
        int visible = Math.Max(1, (textHeight - 4) / LineHeight);
        this.scrollLine = Math.Clamp(this.scrollLine, 0, Math.Max(0, lines.Count - visible));
        for (int row = 0; row < visible && this.scrollLine + row < lines.Count; row++)
        {
            WorldKnowledgeTextLine line = lines[this.scrollLine + row];
            DrawSmallText(
                b,
                line.Text,
                new Vector2(textX, textY + row * LineHeight),
                new Color(42, 74, 82) * alpha,
                TextScale);
        }

        if (!this.ShouldDrawCaret())
            return;

        int lineIndex = this.FindCaretLine(lines);
        if (lineIndex < this.scrollLine || lineIndex >= this.scrollLine + visible)
            return;

        WorldKnowledgeTextLine caretLine = lines[lineIndex];
        int local = Math.Clamp(this.editor.CaretIndex - caretLine.StartIndex, 0, caretLine.Length);
        int caretX = textX + (int)Math.Ceiling(this.Measure(caretLine.Text[..local]));
        int caretY = textY + (lineIndex - this.scrollLine) * LineHeight;
        b.Draw(Game1.staminaRect, new Rectangle(caretX, caretY + 1, 2, 18), new Color(52, 34, 24) * alpha);
    }

    private void DrawSingleLine(SpriteBatch b, int textX, int textY, int textWidth, float alpha)
    {
        (int start, int end) = this.GetSingleLineWindow(textWidth);
        string display = this.Value[start..end];
        DrawSmallText(b, display, new Vector2(textX, textY + 2), new Color(42, 74, 82) * alpha, TextScale);
        if (!this.ShouldDrawCaret())
            return;

        int caret = Math.Clamp(this.editor.CaretIndex, start, end);
        int caretX = textX + (int)Math.Ceiling(this.Measure(this.Value[start..caret]));
        b.Draw(Game1.staminaRect, new Rectangle(caretX, textY, 2, 22), new Color(52, 34, 24) * alpha);
    }

    private void SetCaretFromPoint(int x, int y)
    {
        int boxTop = this.Bounds.Y + 30;
        int textX = this.Bounds.X + 10;
        int textWidth = this.TextWidth();
        float relativeX = Math.Max(0, x - textX);

        if (this.multiline)
        {
            List<WorldKnowledgeTextLine> lines = WorldKnowledgeTextLayout.Build(this.Value, this.Measure, textWidth);
            int row = Math.Max(0, (y - boxTop) / LineHeight);
            int lineIndex = Math.Clamp(this.scrollLine + row, 0, lines.Count - 1);
            int caret = WorldKnowledgeTextLayout.FindCaretIndex(this.Value, lines[lineIndex], relativeX, this.Measure);
            this.editor.MoveTo(caret);
            return;
        }

        (int start, int end) = this.GetSingleLineWindow(textWidth);
        var line = new WorldKnowledgeTextLine
        {
            StartIndex = start,
            Length = end - start,
            Text = this.Value[start..end]
        };
        this.editor.MoveTo(WorldKnowledgeTextLayout.FindCaretIndex(this.Value, line, relativeX, this.Measure));
    }

    private (int Start, int End) GetSingleLineWindow(int textWidth)
    {
        int caret = Math.Clamp(this.editor.CaretIndex, 0, this.Value.Length);
        int start = caret;
        while (start > 0 && this.Measure(this.Value[(start - 1)..caret]) <= textWidth)
            start--;

        int end = caret;
        while (end < this.Value.Length && this.Measure(this.Value[start..(end + 1)]) <= textWidth)
            end++;

        if (end == start && end < this.Value.Length)
            end++;
        return (start, end);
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

    private void MoveVertical(int direction)
    {
        List<WorldKnowledgeTextLine> lines = WorldKnowledgeTextLayout.Build(
            this.Value,
            this.Measure,
            this.TextWidth());
        int current = this.FindCaretLine(lines);
        int target = Math.Clamp(current + direction, 0, lines.Count - 1);
        if (target == current)
            return;

        WorldKnowledgeTextLine currentLine = lines[current];
        int local = Math.Clamp(this.editor.CaretIndex - currentLine.StartIndex, 0, currentLine.Length);
        float x = this.Measure(currentLine.Text[..local]);
        this.editor.MoveTo(WorldKnowledgeTextLayout.FindCaretIndex(this.Value, lines[target], x, this.Measure));
    }

    private int FindCaretLine(IReadOnlyList<WorldKnowledgeTextLine> lines)
    {
        int found = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            WorldKnowledgeTextLine line = lines[i];
            if (this.editor.CaretIndex < line.StartIndex || this.editor.CaretIndex > line.StartIndex + line.Length)
                continue;
            found = i;
        }

        return found;
    }

    private void EnsureCaretVisible()
    {
        if (!this.multiline)
            return;

        List<WorldKnowledgeTextLine> lines = WorldKnowledgeTextLayout.Build(
            this.Value,
            this.Measure,
            this.TextWidth());
        int caretLine = this.FindCaretLine(lines);
        int visible = this.VisibleLineCount();
        if (caretLine < this.scrollLine)
            this.scrollLine = caretLine;
        else if (caretLine >= this.scrollLine + visible)
            this.scrollLine = caretLine - visible + 1;
    }

    private int VisibleLineCount()
    {
        int height = Math.Max(LineHeight, this.Bounds.Height - 22 - 14);
        return Math.Max(1, (height - 4) / LineHeight);
    }

    private int TextWidth()
    {
        return Math.Max(20, this.Bounds.Width - 20);
    }

    private float Measure(string text)
    {
        return Game1.smallFont.MeasureString(text).X * TextScale;
    }

    private bool ShouldDrawCaret()
    {
        return this.selected
            && Game1.currentGameTime.TotalGameTime.TotalMilliseconds % 1000.0 < 550.0;
    }

    private static string Sanitize(string text, bool multiline)
    {
        string source = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
        if (multiline)
            return source.Replace("^", " ").Trim();
        return source.Replace('\n', ' ').Replace("^", " ").Trim();
    }

    private static void DrawSmallText(
        SpriteBatch b,
        string text,
        Vector2 position,
        Color color,
        float scale)
    {
        b.DrawString(Game1.smallFont, text, position + new Vector2(1f, 1f), Color.Black * 0.18f, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }
}