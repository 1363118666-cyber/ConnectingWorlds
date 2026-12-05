using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Native text receiver so IME pre-edit is drawn by the game TextBox.</summary>
internal sealed class WorldCommerceTextInput
{
    private readonly TextBox box;
    private readonly Action<string> commit;
    private readonly Action<string>? onChanged;
    private string lastNotifiedValue;

    public WorldCommerceTextInput(
        string label,
        Rectangle bounds,
        string value,
        Action<string> commit,
        int maxLength = 0,
        Action<string>? onChanged = null)
    {
        this.Label = label ?? "";
        this.Bounds = bounds;
        this.commit = commit;
        this.onChanged = onChanged;
        this.lastNotifiedValue = value ?? "";

        Texture2D texture = Game1.content.Load<Texture2D>("LooseSprites\\textBox");
        this.box = new TextBox(texture, null, Game1.smallFont, new Color(61, 42, 25))
        {
            X = bounds.X,
            Y = bounds.Y + 22,
            Width = Math.Max(24, bounds.Width),
            Height = Math.Max(30, bounds.Height - 22)
        };
        this.box.limitWidth = false;
        if (maxLength > 0)
            this.box.textLimit = maxLength;
        this.box.Text = value ?? "";
        this.box.OnEnterPressed += _ => this.Blur();
    }

    public string Label { get; }
    public Rectangle Bounds { get; }
    public bool IsFocused { get; private set; }
    public string Value => this.box.Text ?? "";

    public void Update()
    {
        string value = this.box.Text ?? "";
        if (string.Equals(value, this.lastNotifiedValue, StringComparison.Ordinal))
            return;

        this.lastNotifiedValue = value;
        this.onChanged?.Invoke(value);
    }

    public void Draw(SpriteBatch b, float alpha = 1f)
    {
        DrawSmallText(
            b,
            this.Label,
            new Vector2(this.Bounds.X, this.Bounds.Y),
            new Color(61, 42, 25) * alpha,
            0.9f);

        // TextBox owns text, caret, selection and IME pre-edit drawing.
        this.box.Draw(b, false);
    }

    public bool Contains(int x, int y)
    {
        return this.Bounds.Contains(x, y);
    }

    public void SetText(string? value)
    {
        this.box.Text = value ?? "";
    }

    public void Focus()
    {
        if (this.IsFocused)
            return;

        this.IsFocused = true;
        if (Game1.keyboardDispatcher is not null)
            Game1.keyboardDispatcher.Subscriber = this.box;
        else
            this.box.Selected = true;
    }

    public void Blur()
    {
        if (!this.IsFocused)
            return;

        this.IsFocused = false;
        if (Game1.keyboardDispatcher is not null && ReferenceEquals(Game1.keyboardDispatcher.Subscriber, this.box))
            Game1.keyboardDispatcher.Subscriber = null;
        this.box.Selected = false;
        this.commit(Sanitize(this.box.Text));
    }

    public static string Sanitize(string? text)
    {
        return (text ?? "")
            .Replace("\r", " ")
            .Replace("\n", " ")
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
        b.DrawString(Game1.smallFont, text, position + new Vector2(1f, 1f), Color.Black * 0.18f, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }
}
