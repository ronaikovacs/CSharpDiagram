using System.Text;
using Microsoft.CodeAnalysis.Text;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Model.Internal;

/// <summary>Text helpers: whitespace normalization and LSP ranges.</summary>
internal static class Text
{
    /// <summary>
    /// Removes whitespace, keeping a single space only between two identifier characters
    /// (<c>Dictionary&lt;string, int&gt;</c> → <c>Dictionary&lt;string,int&gt;</c>, <c>implicit  operator decimal</c> → <c>implicit operator decimal</c>).
    /// </summary>
    public static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Length);
        var pendingSpace = false;
        foreach (var c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                pendingSpace = sb.Length > 0;
                continue;
            }

            if (pendingSpace && IsWord(sb[^1]) && IsWord(c))
            {
                sb.Append(' ');
            }

            pendingSpace = false;
            sb.Append(c);
        }

        return sb.ToString();
    }

    private static bool IsWord(char c) => char.IsLetterOrDigit(c) || c is '_' or '@';

    /// <summary>The LSP range (0-based line, UTF-16 column) of <paramref name="span"/>.</summary>
    public static Range ToRange(SourceText source, TextSpan span)
    {
        var lines = source.Lines.GetLinePositionSpan(span);
        return new Range(
            new Contracts.Position(lines.Start.Line, lines.Start.Character),
            new Contracts.Position(lines.End.Line, lines.End.Character));
    }
}
