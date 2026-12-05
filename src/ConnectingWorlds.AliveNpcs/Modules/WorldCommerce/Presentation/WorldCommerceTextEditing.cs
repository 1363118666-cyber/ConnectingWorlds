using System;
using System.Collections.Generic;
using System.Text;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

internal sealed class WorldCommerceTextLine
{
    public int StartIndex { get; init; }
    public int Length { get; init; }
    public string Text { get; init; } = "";
}

/// <summary>Small insert/backspace/delete state machine with an explicit caret.</summary>
public sealed class WorldCommerceTextEditBuffer
{
    private readonly bool multiline;
    private readonly int maxLength;
    private string text = "";

    public WorldCommerceTextEditBuffer(bool multiline, int maxLength)
    {
        this.multiline = multiline;
        this.maxLength = Math.Max(0, maxLength);
    }

    public string Text => this.text;
    public int CaretIndex { get; private set; }

    public void SetText(string? value)
    {
        this.text = Normalize(value, this.multiline);
        if (this.maxLength > 0 && this.text.Length > this.maxLength)
            this.text = this.text[..this.maxLength];
        this.CaretIndex = this.text.Length;
    }

    public void Insert(string? value)
    {
        string normalized = Normalize(value, this.multiline);
        int remaining = this.maxLength <= 0 ? normalized.Length : this.maxLength - this.text.Length;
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
        foreach (char ch in source)
        {
            if (ch == '\n')
            {
                builder.Append(multiline ? '\n' : ' ');
                continue;
            }

            if (char.IsControl(ch))
            {
                builder.Append(' ');
                continue;
            }

            builder.Append(ch == '^' && !multiline ? ' ' : ch);
        }

        return builder.ToString();
    }
}

/// <summary>Wraps editor text while retaining original character offsets for click-to-caret.</summary>
internal static class WorldCommerceTextLayout
{
    private const string NoLineStart = "，。、！？；：）」』】》〉〕〗〙〛｝］﹞・ー…‥％,.!?;:)]}”’";
    private const string NoLineEnd = "（「『【《〈〔〖〘〚｛［﹝“‘([{";

    public static List<WorldCommerceTextLine> Build(
        string? text,
        Func<string, float> measure,
        float maxWidth)
    {
        string source = text ?? "";
        var result = new List<WorldCommerceTextLine>();
        int paragraphStart = 0;
        for (int i = 0; i <= source.Length; i++)
        {
            if (i < source.Length && source[i] != '\n')
                continue;

            AppendParagraph(source, paragraphStart, i, measure, Math.Max(1f, maxWidth), result);
            paragraphStart = i + 1;
        }

        return result;
    }

    public static int FindCaretIndex(
        string text,
        WorldCommerceTextLine line,
        float x,
        Func<string, float> measure)
    {
        int best = line.StartIndex;
        float bestDistance = Math.Abs(x);
        for (int local = 1; local <= line.Length; local++)
        {
            float width = measure(line.Text[..local]);
            float distance = Math.Abs(x - width);
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = line.StartIndex + local;
            }
        }

        return Math.Clamp(best, 0, text.Length);
    }

    private static void AppendParagraph(
        string source,
        int start,
        int end,
        Func<string, float> measure,
        float maxWidth,
        List<WorldCommerceTextLine> result)
    {
        if (start >= end)
        {
            result.Add(new WorldCommerceTextLine
            {
                StartIndex = start,
                Length = 0,
                Text = ""
            });
            return;
        }

        int position = start;
        while (position < end)
        {
            int fittingEnd = position;
            for (int candidateEnd = position + 1; candidateEnd <= end; candidateEnd++)
            {
                float width = measure(source[position..candidateEnd]);
                if (width > maxWidth && candidateEnd > position + 1)
                    break;
                fittingEnd = candidateEnd;
                if (width > maxWidth)
                    break;
            }

            if (fittingEnd <= position)
                fittingEnd = Math.Min(end, position + 1);

            int breakEnd = fittingEnd;
            int nextPosition = fittingEnd;
            if (fittingEnd < end)
            {
                int lastSpace = -1;
                for (int i = fittingEnd - 1; i > position; i--)
                {
                    if (source[i] == ' ')
                    {
                        lastSpace = i;
                        break;
                    }
                }

                if (lastSpace > position)
                {
                    breakEnd = lastSpace;
                    nextPosition = lastSpace + 1;
                }
                else
                {
                    // Keep closing punctuation off the next line and opening
                    // punctuation off the end of the current line.
                    while (breakEnd > position + 1
                        && breakEnd < end
                        && NoLineStart.Contains(source[breakEnd]))
                    {
                        breakEnd--;
                        nextPosition = breakEnd;
                    }

                    while (breakEnd > position + 1
                        && NoLineEnd.Contains(source[breakEnd - 1]))
                    {
                        breakEnd--;
                        nextPosition = breakEnd;
                    }
                }
            }

            result.Add(new WorldCommerceTextLine
            {
                StartIndex = position,
                Length = breakEnd - position,
                Text = source[position..breakEnd]
            });
            position = nextPosition > position ? nextPosition : fittingEnd;
        }
    }
}