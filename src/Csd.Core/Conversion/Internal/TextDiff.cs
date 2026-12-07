using Csd.Core.Contracts;
using Microsoft.CodeAnalysis.Text;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Conversion.Internal;

/// <summary>One minimal text edit between two texts: the common start and end are left out (D-74).</summary>
internal static class TextDiff
{
    public static IReadOnlyList<TextEdit> Edits(string before, string after)
    {
        if (before == after)
        {
            return [];
        }

        var prefix = 0;
        var max = Math.Min(before.Length, after.Length);
        while (prefix < max && before[prefix] == after[prefix])
        {
            prefix++;
        }

        var suffix = 0;
        while (suffix < max - prefix && before[before.Length - 1 - suffix] == after[after.Length - 1 - suffix])
        {
            suffix++;
        }

        // Never split a \r\n pair.
        if (prefix > 0 && before[prefix - 1] == '\r')
        {
            prefix--;
        }

        if (suffix > 0 && before.Length - suffix < before.Length && before[before.Length - suffix] == '\n' && before.Length - suffix - 1 >= prefix && before[before.Length - suffix - 1] == '\r')
        {
            suffix--;
        }

        var source = SourceText.From(before);
        var start = source.Lines.GetLinePosition(prefix);
        var end = source.Lines.GetLinePosition(before.Length - suffix);
        return [new TextEdit(
            new Range(new Position(start.Line, start.Character), new Position(end.Line, end.Character)),
            after[prefix..(after.Length - suffix)])];
    }
}
