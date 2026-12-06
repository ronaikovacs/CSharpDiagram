using Csd.Core.Contracts;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Editing.Internal;

/// <summary>
/// Original text + final text → non-overlapping, sorted <see cref="TextEdit"/>s (D-36): a line-based longest common
/// subsequence gives the changed hunks, and each hunk is trimmed to the characters that really differ.
/// </summary>
internal static class TextDiff
{
    public static List<TextEdit> Edits(string original, string final)
    {
        var edits = new List<TextEdit>();
        if (original == final)
        {
            return edits;
        }

        var (a, b) = (Lines(original), Lines(final));
        var (prefix, suffix) = (0, 0);
        while (prefix < a.Count && prefix < b.Count && a[prefix] == b[prefix])
        {
            prefix++;
        }

        while (suffix < a.Count - prefix && suffix < b.Count - prefix && a[^(suffix + 1)] == b[^(suffix + 1)])
        {
            suffix++;
        }

        // Large changed windows (edits far apart in a long file) give one hunk instead of an O(n·m) table.
        var window = (long)(a.Count - suffix - prefix) * (b.Count - suffix - prefix);
        var lcs = window > 4_000_000 ? [] : Lcs(a, b, prefix, a.Count - suffix, prefix, b.Count - suffix);
        var (i, j) = (prefix, prefix);
        foreach (var (mi, mj) in lcs.Append((a.Count - suffix, b.Count - suffix)))
        {
            if (i < mi || j < mj)
            {
                edits.Add(Hunk(a, i, mi, string.Concat(b.Skip(j).Take(mj - j))));
            }

            (i, j) = (mi + 1, mj + 1);
        }

        return edits;
    }

    /// <summary>Lines with their terminators, so joining them gives the text back.</summary>
    private static List<string> Lines(string text)
    {
        var lines = new List<string>();
        var start = 0;
        for (var k = 0; k < text.Length; k++)
        {
            if (text[k] == '\n')
            {
                lines.Add(text[start..(k + 1)]);
                start = k + 1;
            }
        }

        if (start < text.Length)
        {
            lines.Add(text[start..]);
        }

        return lines;
    }

    /// <summary>Matching line pairs in order, within the given windows.</summary>
    private static List<(int, int)> Lcs(List<string> a, List<string> b, int a0, int a1, int b0, int b1)
    {
        var (n, m) = (a1 - a0, b1 - b0);
        var table = new int[n + 1, m + 1];
        for (var x = n - 1; x >= 0; x--)
        {
            for (var y = m - 1; y >= 0; y--)
            {
                table[x, y] = a[a0 + x] == b[b0 + y] ? table[x + 1, y + 1] + 1 : Math.Max(table[x + 1, y], table[x, y + 1]);
            }
        }

        var pairs = new List<(int, int)>();
        var (i, j) = (0, 0);
        while (i < n && j < m)
        {
            if (a[a0 + i] == b[b0 + j])
            {
                pairs.Add((a0 + i, b0 + j));
                (i, j) = (i + 1, j + 1);
            }
            else if (table[i + 1, j] >= table[i, j + 1])
            {
                i++;
            }
            else
            {
                j++;
            }
        }

        return pairs;
    }

    /// <summary>Replaces lines [from, to) of <paramref name="a"/> by <paramref name="replacement"/>, trimmed to the differing characters.</summary>
    private static TextEdit Hunk(List<string> a, int from, int to, string replacement)
    {
        var old = string.Concat(a.Skip(from).Take(to - from));
        var head = 0;
        while (head < old.Length && head < replacement.Length && old[head] == replacement[head])
        {
            head++;
        }

        var tail = 0;
        while (tail < old.Length - head && tail < replacement.Length - head && old[^(tail + 1)] == replacement[^(tail + 1)])
        {
            tail++;
        }

        var start = Advance(new Position(from, 0), old.AsSpan(0, head));
        var end = Advance(start, old.AsSpan(head, old.Length - head - tail));
        return new TextEdit(new Range(start, end), replacement[head..^tail]);
    }

    private static Position Advance(Position p, ReadOnlySpan<char> text)
    {
        var (line, character) = (p.Line, p.Character);
        foreach (var c in text)
        {
            if (c == '\n')
            {
                (line, character) = (line + 1, 0);
            }
            else
            {
                character++;
            }
        }

        return new Position(line, character);
    }
}
