using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>One-line native text box so IME pre-edit is handled by the game.</summary>
internal sealed class WorldTravelTextInput
{
    private readonly TextBox box;
    private readonly Action<string> commit;
    private readonly Action<string>? onChanged;
    private string lastNotifiedValue;

    public WorldTravelTextInput(
        Rectangle bounds,
        string value,
        Action<string> commit,
        int maxLength,
        Action<string>? onChanged = null)
    {
        this.Bounds = bounds;
        this.commit = commit;
        this.onChanged = onChanged;
        this.lastNotifiedValue = value ?? "";

        Texture2D texture = Game1.content.Load<Texture2D>("LooseSprites\\textBox");
        this.box = new TextBox(texture, null, Game1.smallFont, new Color(61, 42, 25))
        {
            X = bounds.X,
            Y = bounds.Y,
            Width = Math.Max(24, bounds.Width),
            Height = Math.Max(30, bounds.Height)
        };
        this.box.limitWidth = false;
        this.box.textLimit = Math.Max(1, maxLength);
        this.box.Text = value ?? "";
        this.box.OnEnterPressed += _ => this.Blur();
    }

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

    public void Draw(SpriteBatch b, string placeholder)
    {
        this.box.Draw(b, false);
        if (!string.IsNullOrEmpty(this.box.Text))
            return;

        string hint = placeholder ?? "";
        if (hint.Length == 0)
            return;
        b.DrawString(Game1.smallFont, hint,
            new Vector2(this.BoundsTextX(), this.Bounds.Y + Math.Max(6, (this.Bounds.Height - 20) / 2)),
            new Color(128, 108, 84) * 0.9f, 0f, Vector2.Zero, 0.68f, SpriteEffects.None, 1f);
    }

    public bool Contains(int x, int y) => this.Bounds.Contains(x, y);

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

        string value = Sanitize(this.box.Text);
        this.box.Text = value;
        this.lastNotifiedValue = value;
        this.commit(value);
    }

    public void SetText(string? value)
    {
        this.box.Text = value ?? "";
        this.lastNotifiedValue = this.box.Text;
    }

    public static string Sanitize(string? value) =>
        (value ?? "").Replace("\r", " ").Replace('\n', ' ').Replace("^", " ").Trim();

    private int BoundsTextX() => this.Bounds.X + 10;
}