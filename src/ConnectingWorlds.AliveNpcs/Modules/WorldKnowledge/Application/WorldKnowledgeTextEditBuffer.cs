using System;
using System.Text;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Small text-editing state machine used by the custom World Knowledge input control.</summary>
internal sealed class WorldKnowledgeTextEditBuffer
{
    private readonly bool multiline;
    private readonly int maxLength;
    private string text = "";

    public WorldKnowledgeTextEditBuffer(bool multiline, int maxLength)
    {
        this.multiline = multiline;
        this.maxLength = Math.Max(0, maxLength);
    }

    public string Text => this.text;
    public int CaretIndex { get; private set; }
    public int MaxLength => this.maxLength;

    public void SetText(string? value)
    {
        this.text = Normalize(value, this.multiline);
        if (this.text.Length > this.maxLength)
            this.text = this.text[..this.maxLength];
        this.CaretIndex = this.text.Length;
    }

    public void Insert(string? value)
    {
        string normalized = Normalize(value, this.multiline);
        int remaining = this.maxLength - this.text.Length;
        if (remaining <= 0 || normalized.Length == 0)
            return;

        if (normalized.Length > remaining)
            normalized = normalized[..remaining];

        this.text = this.text[..this.CaretIndex] + normalized + this.text[this.CaretIndex..];
        this.CaretIndex += normalized.Length;
    }

    public bool Backspace()
    {
        if (this.CaretIndex <= 0)
            return false;

        this.text = this.text.Remove(this.CaretIndex - 1, 1);
        this.CaretIndex--;
        return true;
    }

    public bool Delete()
    {
        if (this.CaretIndex >= this.text.Length)
            return false;

        this.text = this.text.Remove(this.CaretIndex, 1);
        return true;
    }

    public void Move(int delta)
    {
        this.MoveTo(this.CaretIndex + delta);
    }

    public void MoveTo(int index)
    {
        this.CaretIndex = Math.Clamp(index, 0, this.text.Length);
    }

    private static string Normalize(string? value, bool multiline)
    {
        string source = (value ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
        var builder = new StringBuilder(source.Length);
        foreach (char c in source)
        {
            if (c == '\n')
            {
                builder.Append(multiline ? '\n' : ' ');
                continue;
            }

            if (char.IsControl(c))
            {
                builder.Append(' ');
                continue;
            }

            builder.Append(c == '^' && !multiline ? ' ' : c);
        }

        return builder.ToString();
    }
}