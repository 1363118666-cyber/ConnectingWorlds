using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>
/// Line breaking for English and unspaced scripts. Latin words stay whole at spaces;
/// Chinese, Japanese, Korean and full-width text may break between characters.
/// </summary>
internal static class WorldKnowledgeTextWrap
{
    private const string NoLineStart = "，。、！？；：）」』】》〉〕〗〙〛｝］﹞・ー…‥％,.!?;:)]}”’";
    private const string NoLineEnd = "（「『【《〈〔〖〘〚｛［﹝“‘([{";
    private const string SpacedClosing = "!?;:»";
    private const string SpacedOpening = "«";

    public static List<string> Wrap(string? text, Func<string, float> measure, float maxWidth) =>
        Wrap(text, measure, _ => maxWidth);

    public static List<string> Wrap(string? text, Func<string, float> measure, Func<int, float> widthOf)
    {
        var result = new List<string>();
        foreach (string rawLine in (text ?? "").Replace("\r", "").Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                result.Add("");
                continue;
            }

            WrapParagraph(rawLine, measure, widthOf, result);
        }

        return result;
    }

    private static void WrapParagraph(
        string paragraph,
        Func<string, float> measure,
        Func<int, float> widthOf,
        List<string> result)
    {
        string line = "";
        foreach ((string token, bool spaceBefore) in KeepSpacedPunctuation(Tokenize(paragraph)))
        {
            string candidate = line.Length == 0 ? token : line + (spaceBefore ? " " : "") + token;
            if (line.Length > 0 && measure(candidate) > widthOf(result.Count))
            {
                result.Add(line);
                candidate = token;
            }

            line = SplitOversized(candidate, measure, widthOf, result);
        }

        if (line.Length > 0)
            result.Add(line);
    }

    private static string SplitOversized(
        string line,
        Func<string, float> measure,
        Func<int, float> widthOf,
        List<string> result)
    {
        while (line.Length > 1 && measure(line) > widthOf(result.Count))
        {
            float maxWidth = widthOf(result.Count);
            int cut = 1;
            while (cut < line.Length - 1 && measure(line[..(cut + 1)]) <= maxWidth)
                cut++;
            result.Add(line[..cut]);
            line = line[cut..];
        }

        return line;
    }

    private static IEnumerable<(string Token, bool SpaceBefore)> Tokenize(string paragraph)
    {
        var current = new StringBuilder();
        bool spaceBefore = false;
        bool pendingSpace = false;
        int i = 0;
        while (i < paragraph.Length)
        {
            char c = paragraph[i];
            if (c == ' ')
            {
                if (current.Length > 0)
                {
                    yield return (current.ToString(), spaceBefore);
                    current.Clear();
                }

                pendingSpace = true;
                i++;
                continue;
            }

            bool cjk = IsCjk(c);
            bool closing = NoLineStart.Contains(c);
            bool opening = NoLineEnd.Contains(c);

            if (closing && current.Length > 0)
            {
                current.Append(c);
                i++;
                continue;
            }

            if (cjk && current.Length > 0 && !AllOpening(current))
            {
                yield return (current.ToString(), spaceBefore);
                current.Clear();
            }

            if (current.Length == 0)
            {
                spaceBefore = pendingSpace;
                pendingSpace = false;
            }

            current.Append(c);
            i++;
            if (!cjk || opening)
                continue;

            while (i < paragraph.Length && NoLineStart.Contains(paragraph[i]))
                current.Append(paragraph[i++]);
            yield return (current.ToString(), spaceBefore);
            current.Clear();
        }

        if (current.Length > 0)
            yield return (current.ToString(), spaceBefore);
    }

    private static IEnumerable<(string Token, bool SpaceBefore)> KeepSpacedPunctuation(
        IEnumerable<(string Token, bool SpaceBefore)> tokens)
    {
        (string Token, bool SpaceBefore)? held = null;
        foreach ((string token, bool spaceBefore) in tokens)
        {
            if (held is { } previous)
            {
                bool previousOpens = previous.Token.All(c => SpacedOpening.Contains(c));
                if (spaceBefore && (previousOpens || token.All(c => SpacedClosing.Contains(c))))
                {
                    held = (previous.Token + " " + token, previous.SpaceBefore);
                    continue;
                }

                yield return previous;
            }

            held = (token, spaceBefore);
        }

        if (held is { } last)
            yield return last;
    }

    private static bool AllOpening(StringBuilder text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            if (!NoLineEnd.Contains(text[i]))
                return false;
        }

        return true;
    }

    private static bool IsCjk(char c) =>
        c is >= '⺀' and <= '鿿'
            or >= '가' and <= '힯'
            or >= '豈' and <= '﫿'
            or >= '＀' and <= '￯';
}