using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

/// <summary>One-line native text box so IME pre-edit is handled by the game.</summary>
internal sealed class WorldMapTextInput
{
    private readonly TextBox box;
    private readonly Action<string> commit;

    public WorldMapTextInput(string label, Rectangle bounds, string value, Action<string> commit, int maxLength)
    {
        this.Label = label ?? "";
        this.Bounds = bounds;
        this.commit = commit;
        Texture2D texture = Game1.content.Load<Texture2D>("LooseSprites\\textBox");
        this.box = new TextBox(texture, null, Game1.smallFont, new Color(61, 42, 25))
        {
            X = bounds.X,
            Y = bounds.Y + 22,
            Width = Math.Max(24, bounds.Width),
            Height = Math.Max(30, bounds.Height - 22)
        };
        this.box.limitWidth = false;
        this.box.textLimit = Math.Max(1, maxLength);
        this.box.Text = value ?? "";
        this.box.OnEnterPressed += _ => this.Blur();
    }

    public string Label { get; }
    public Rectangle Bounds { get; }
    public bool IsFocused { get; private set; }
    public string Value => this.box.Text ?? "";

    public void Draw(SpriteBatch b)
    {
        DrawText(b, this.Label, new Vector2(this.Bounds.X, this.Bounds.Y), new Color(80, 57, 37), 0.82f);
        this.box.Draw(b, false);
    }

    public bool Contains(int x, int y) => this.Bounds.Contains(x, y);

    public void Focus()
    {
        if (this.IsFocused) return;
        this.IsFocused = true;
        if (Game1.keyboardDispatcher is not null)
            Game1.keyboardDispatcher.Subscriber = this.box;
        else
            this.box.Selected = true;
    }

    public void Blur()
    {
        if (!this.IsFocused) return;
        this.IsFocused = false;
        if (Game1.keyboardDispatcher is not null && ReferenceEquals(Game1.keyboardDispatcher.Subscriber, this.box))
            Game1.keyboardDispatcher.Subscriber = null;
        this.box.Selected = false;
        this.commit(Sanitize(this.box.Text));
    }

    public void SetText(string value) => this.box.Text = value ?? "";

    private static string Sanitize(string? value) =>
        (value ?? "").Replace("\r", " ").Replace('\n', ' ').Replace("^", " ").Trim();

    private static void DrawText(SpriteBatch b, string text, Vector2 position, Color color, float scale)
    {
        b.DrawString(Game1.smallFont, text, position + new Vector2(1f, 1f), Color.Black * 0.16f,
            0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }
}

/// <summary>Independent wrapped editor for knowledge text; newlines and IME text are supported.</summary>
internal sealed class WorldMapMultilineTextInput : IKeyboardSubscriber
{
    private const float TextScale = 0.84f;
    private const int LineHeight = 20;
    private readonly string label;
    private readonly Action<string> commit;
    private readonly int maxLength;
    private string value;
    private int caret;
    private int scrollLine;
    private bool selected;

    public WorldMapMultilineTextInput(string label, Rectangle bounds, string value,
        Action<string> commit, int maxLength)
    {
        this.label = label ?? "";
        this.Bounds = bounds;
        this.commit = commit;
        this.maxLength = Math.Max(1, maxLength);
        this.value = (value ?? "").Replace("\r\n", "\n");
        this.caret = this.value.Length;
    }

    public Rectangle Bounds { get; }
    public bool IsFocused => this.selected;
    public string Value => this.value;

    public bool Selected
    {
        get => this.selected;
        set => this.selected = value;
    }

    public void Draw(SpriteBatch b)
    {
        DrawText(b, this.label, new Vector2(this.Bounds.X, this.Bounds.Y), new Color(80, 57, 37), 0.82f);
        Rectangle box = this.BoxBounds();
        b.Draw(Game1.staminaRect, box, new Color(113, 82, 55));
        b.Draw(Game1.staminaRect,
            new Rectangle(box.X + 2, box.Y + 2, Math.Max(1, box.Width - 4), Math.Max(1, box.Height - 4)),
            new Color(255, 250, 235));

        int textX = box.X + 8;
        int textY = box.Y + 6;
        List<string> lines = Wrap(this.value, this.TextWidth());
        int visible = this.VisibleLines();
        this.scrollLine = Math.Clamp(this.scrollLine, 0, Math.Max(0, lines.Count - visible));
        for (int row = 0; row < visible && this.scrollLine + row < lines.Count; row++)
        {
            DrawText(b, lines[this.scrollLine + row], new Vector2(textX, textY + row * LineHeight),
                new Color(61, 42, 25), TextScale);
        }

        if (!this.selected || Game1.currentGameTime.TotalGameTime.TotalMilliseconds % 1000.0 >= 550.0)
            return;

        (int line, int local) = this.CaretPosition(lines);
        if (line < this.scrollLine || line >= this.scrollLine + visible)
            return;
        string prefix = lines[line][..Math.Clamp(local, 0, lines[line].Length)];
        int caretX = textX + (int)Math.Ceiling(Game1.smallFont.MeasureString(prefix).X * TextScale);
        int caretY = textY + (line - this.scrollLine) * LineHeight;
        b.Draw(Game1.staminaRect, new Rectangle(caretX, caretY + 1, 2, 18), new Color(61, 42, 25));
    }

    public bool Contains(int x, int y) => this.Bounds.Contains(x, y);

    public void Focus(int x, int y)
    {
        this.selected = true;
        if (Game1.keyboardDispatcher is not null)
            Game1.keyboardDispatcher.Subscriber = this;
        this.SetCaretFromPoint(x, y);
    }

    public void Focus()
    {
        this.Focus(this.Bounds.Right - 10, this.Bounds.Bottom - 10);
    }

    public void Blur()
    {
        if (!this.selected) return;
        this.selected = false;
        if (Game1.keyboardDispatcher is not null &&
            ReferenceEquals(Game1.keyboardDispatcher.Subscriber, this))
        {
            Game1.keyboardDispatcher.Subscriber = null;
        }
        this.commit(this.value.Replace("^", " ").Trim());
    }

    public void Scroll(int direction)
    {
        int lineCount = this.Wrap(this.value, this.TextWidth()).Count;
        this.scrollLine = Math.Clamp(this.scrollLine - Math.Sign(direction), 0,
            Math.Max(0, lineCount - this.VisibleLines()));
    }

    public void RecieveTextInput(char inputChar)
    {
        if (!this.selected) return;
        this.Insert(inputChar.ToString());
    }

    public void RecieveTextInput(string text)
    {
        if (!this.selected) return;
        this.Insert(text);
    }

    public void RecieveCommandInput(char command)
    {
        if (!this.selected) return;
        if (command == '\b') this.Backspace();
        else if (command == '\r') this.Insert("\n");
        else if (command == '\t') this.Blur();
    }

    public void RecieveSpecialInput(Keys key)
    {
        if (!this.selected) return;
        switch (key)
        {
            case Keys.Left: this.caret = Math.Max(0, this.caret - 1); break;
            case Keys.Right: this.caret = Math.Min(this.value.Length, this.caret + 1); break;
            case Keys.Home: this.caret = this.value.LastIndexOf('\n', Math.Max(0, this.caret - 1)) + 1; break;
            case Keys.End:
                int end = this.value.IndexOf('\n', Math.Min(this.value.Length, this.caret));
                this.caret = end < 0 ? this.value.Length : end;
                break;
            case Keys.Delete:
                if (this.caret < this.value.Length) this.value = this.value.Remove(this.caret, 1);
                break;
            case Keys.Up: this.MoveVertical(-1); break;
            case Keys.Down: this.MoveVertical(1); break;
            default: return;
        }
        this.EnsureCaretVisible();
    }

    private void Insert(string text)
    {
        string clean = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
        int room = this.maxLength - this.value.Length;
        if (room <= 0) return;
        if (clean.Length > room) clean = clean[..room];
        this.value = this.value.Insert(this.caret, clean);
        this.caret += clean.Length;
        this.EnsureCaretVisible();
    }

    private void Backspace()
    {
        if (this.caret <= 0) return;
        this.value = this.value.Remove(this.caret - 1, 1);
        this.caret--;
        this.EnsureCaretVisible();
    }

    private void MoveVertical(int direction)
    {
        List<string> lines = this.Wrap(this.value, this.TextWidth());
        (int current, int local) = this.CaretPosition(lines);
        int target = Math.Clamp(current + direction, 0, lines.Count - 1);
        if (target == current) return;
        int targetStart = this.LineStart(lines, target);
        string currentPrefix = lines[current][..Math.Clamp(local, 0, lines[current].Length)];
        float x = Game1.smallFont.MeasureString(currentPrefix).X * TextScale;
        string targetText = lines[target];
        int offset = 0;
        while (offset < targetText.Length &&
               Game1.smallFont.MeasureString(targetText[..(offset + 1)]).X * TextScale <= x)
        {
            offset++;
        }
        this.caret = Math.Min(this.value.Length, targetStart + offset);
        this.EnsureCaretVisible();
    }

    private (int Line, int Local) CaretPosition(IReadOnlyList<string> lines)
    {
        int start = 0;
        for (int line = 0; line < lines.Count; line++)
        {
            int length = lines[line].Length;
            if (this.caret <= start + length || line == lines.Count - 1)
                return (line, Math.Clamp(this.caret - start, 0, length));
            start += length + 1;
        }
        return (0, 0);
    }

    private int LineStart(IReadOnlyList<string> lines, int target)
    {
        int start = 0;
        for (int i = 0; i < target; i++) start += lines[i].Length + 1;
        return Math.Min(this.value.Length, start);
    }

    private void SetCaretFromPoint(int x, int y)
    {
        List<string> lines = this.Wrap(this.value, this.TextWidth());
        Rectangle box = this.BoxBounds();
        int row = Math.Clamp((y - (box.Y + 6)) / LineHeight, 0, Math.Max(0, lines.Count - 1));
        int line = Math.Clamp(this.scrollLine + row, 0, lines.Count - 1);
        float wanted = Math.Max(0, x - (box.X + 8));
        int offset = 0;
        while (offset < lines[line].Length &&
               Game1.smallFont.MeasureString(lines[line][..(offset + 1)]).X * TextScale <= wanted)
        {
            offset++;
        }
        this.caret = Math.Min(this.value.Length, this.LineStart(lines, line) + offset);
        this.EnsureCaretVisible();
    }

    private void EnsureCaretVisible()
    {
        List<string> lines = this.Wrap(this.value, this.TextWidth());
        (int line, _) = this.CaretPosition(lines);
        int visible = this.VisibleLines();
        if (line < this.scrollLine) this.scrollLine = line;
        else if (line >= this.scrollLine + visible) this.scrollLine = line - visible + 1;
    }

    private List<string> Wrap(string text, int width)
    {
        var result = new List<string>();
        string source = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
        foreach (string paragraph in source.Split('\n'))
        {
            if (paragraph.Length == 0) { result.Add(""); continue; }
            var current = new StringBuilder();
            foreach (char ch in paragraph)
            {
                string candidate = current.ToString() + ch;
                if (current.Length > 0 &&
                    Game1.smallFont.MeasureString(candidate).X * TextScale > width)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                current.Append(ch);
            }
            result.Add(current.ToString());
        }
        return result.Count == 0 ? new List<string> { "" } : result;
    }

    private Rectangle BoxBounds() => new(
        this.Bounds.X, this.Bounds.Y + 22,
        Math.Max(20, this.Bounds.Width), Math.Max(40, this.Bounds.Height - 22));

    private int TextWidth() => Math.Max(20, this.BoxBounds().Width - 16);
    private int VisibleLines() => Math.Max(1, (this.BoxBounds().Height - 12) / LineHeight);

    private static void DrawText(SpriteBatch b, string text, Vector2 position, Color color, float scale)
    {
        b.DrawString(Game1.smallFont, text, position + new Vector2(1f, 1f), Color.Black * 0.16f,
            0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }
}