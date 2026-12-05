using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

internal sealed class WorldKnowledgeTextLine
{
    public int StartIndex { get; init; }
    public int Length { get; init; }
    public string Text { get; init; } = "";
}

/// <summary>Wraps editor text while keeping each line's original character offsets.</summary>
internal static class WorldKnowledgeTextLayout
{
    public static List<WorldKnowledgeTextLine> Build(
        string? text,
        Func<string, float> measure,
        float maxWidth)
    {
        string source = text ?? "";
        var result = new List<WorldKnowledgeTextLine>();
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
        WorldKnowledgeTextLine line,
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
        List<WorldKnowledgeTextLine> result)
    {
        if (start >= end)
        {
            result.Add(new WorldKnowledgeTextLine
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
            }

            result.Add(new WorldKnowledgeTextLine
            {
                StartIndex = position,
                Length = breakEnd - position,
                Text = source[position..breakEnd]
            });

            position = nextPosition > position ? nextPosition : fittingEnd;
        }
    }
}