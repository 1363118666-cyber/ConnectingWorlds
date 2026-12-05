using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class TvTypewriter
{
    private readonly double CharactersPerSecond;
    private string Text = "";
    private int RevealedCharacters;
    private double CharacterCredit;

    public TvTypewriter(double charactersPerSecond)
    {
        this.CharactersPerSecond = charactersPerSecond;
    }

    public string VisibleText => this.Text[..this.RevealedCharacters];

    public bool IsActive { get; private set; }

    public bool IsComplete { get; private set; } = true;

    public void Start(string episodeId, string text)
    {
        this.Text = text ?? "";
        this.RevealedCharacters = 0;
        this.CharacterCredit = 0;
        this.IsActive = this.Text.Length > 0;
        this.IsComplete = !this.IsActive;
    }

    public bool Update(double elapsedSeconds)
    {
        if (!this.IsActive)
            return false;

        this.CharacterCredit += Math.Max(0, elapsedSeconds) * this.CharactersPerSecond;
        int characters = Math.Max(0, (int)Math.Floor(this.CharacterCredit));
        if (characters == 0)
            return false;

        this.CharacterCredit -= characters;
        this.RevealedCharacters = Math.Min(this.Text.Length, this.RevealedCharacters + characters);
        if (this.RevealedCharacters < this.Text.Length)
            return false;

        this.CharacterCredit = 0;
        this.IsActive = false;
        this.IsComplete = true;
        return true;
    }

    public bool RevealAll()
    {
        if (!this.IsActive)
            return false;

        this.RevealedCharacters = this.Text.Length;
        this.CharacterCredit = 0;
        this.IsActive = false;
        this.IsComplete = true;
        return true;
    }
}
