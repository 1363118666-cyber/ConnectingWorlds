using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>A short one-line setting field. The game TextBox is only the keyboard receiver.</summary>
internal sealed class TvTextInput
{
    public Rectangle Bounds { get; }
    public bool IsFocused { get; private set; }

    private const float InputTextScale = 0.95f;

    private readonly string Label;
    private readonly TextBox Box;
    private readonly Action<string> Commit;

    public TvTextInput(string label, Rectangle bounds, string value, Action<string> commit)
    {
        this.Label = label;
        this.Bounds = bounds;
        this.Commit = commit;

        int labelWidth = Math.Min(240, Math.Max(120, bounds.Width / 3));
        Texture2D texture = Game1.content.Load<Texture2D>("LooseSprites\\textBox");
        this.Box = new TextBox(texture, null, Game1.dialogueFont, new Color(42, 74, 82))
        {
            X = bounds.X + labelWidth,
            Y = bounds.Y + 2,
            Width = Math.Max(80, bounds.Width - labelWidth)
        };
        this.Box.limitWidth = false;
        this.Box.Text = value ?? "";
        this.Box.OnEnterPressed += _ => this.Blur();
    }

    public void Draw(SpriteBatch b)
    {
        DrawSmallText(b, this.Label, new Vector2(this.Bounds.X, this.Bounds.Y + 12), new Color(48, 66, 74), 1f);

        var box = new Rectangle(this.Box.X, this.Box.Y, this.Box.Width, 48);
        b.Draw(Game1.staminaRect, box, new Color(61, 133, 148));
        var inner = new Rectangle(box.X + 2, box.Y + 2, Math.Max(1, box.Width - 4), Math.Max(1, box.Height - 4));
        b.Draw(Game1.staminaRect, inner, new Color(255, 252, 240));
        b.Draw(Game1.staminaRect, new Rectangle(inner.X, inner.Y, inner.Width, 2), new Color(226, 169, 77));
        b.Draw(Game1.staminaRect, new Rectangle(inner.X, inner.Bottom - 2, inner.Width, 2), new Color(177, 126, 55));

        string text = this.Box.Text ?? "";
        string display = FitFromEnd(text, Math.Max(40, this.Box.Width - 24));
        DrawSmallText(
            b,
            display,
            new Vector2(this.Box.X + 12, this.Box.Y + 13),
            new Color(42, 74, 82),
            InputTextScale);

        if (this.IsFocused)
        {
            int caretX = this.Box.X + 12 + (int)Math.Ceiling(Game1.smallFont.MeasureString(display).X * InputTextScale) + 2;
            b.Draw(Game1.staminaRect, new Rectangle(caretX, this.Box.Y + 12, 2, 24), new Color(52, 34, 24));
        }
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

    private static string FitFromEnd(string text, int maxWidth)
    {
        if (text.Length == 0 || Game1.smallFont.MeasureString(text).X * InputTextScale <= maxWidth)
            return text;

        string prefix = "…";
        string result = "";
        for (int i = text.Length - 1; i >= 0; i--)
        {
            string candidate = text[i] + result;
            if (Game1.smallFont.MeasureString(prefix + candidate).X * InputTextScale > maxWidth)
                break;

            result = candidate;
        }

        return prefix + result;
    }

    public bool Contains(int x, int y)
    {
        return this.Bounds.Contains(x, y);
    }

    public void Focus()
    {
        if (this.IsFocused)
            return;

        this.IsFocused = true;
        if (Game1.keyboardDispatcher is not null)
            Game1.keyboardDispatcher.Subscriber = this.Box;
        else
            this.Box.Selected = true;
    }

    public void Blur()
    {
        if (!this.IsFocused)
            return;

        this.IsFocused = false;
        if (Game1.keyboardDispatcher is not null && ReferenceEquals(Game1.keyboardDispatcher.Subscriber, this.Box))
            Game1.keyboardDispatcher.Subscriber = null;
        this.Box.Selected = false;

        this.Commit(Sanitize(this.Box.Text));
    }

    public static string Sanitize(string text)
    {
        return (text ?? "")
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Replace("^", " ")
            .Trim();
    }
}