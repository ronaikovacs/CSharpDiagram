using System.Text;
using Csd.Core.Contracts;

namespace Csd.Core.Diagram.Internal;

/// <summary>Text widths in one monospace font (diagram-contract 8): characters × <c>charWidth</c>; wide characters count twice (D-22).</summary>
internal sealed class TextMeasurer(TextMetrics metrics)
{
    public TextMetrics Metrics => metrics;

    /// <summary>The width of the longest line of <paramref name="text"/>.</summary>
    public double Width(string text) => text.Split('\n').Max(Columns) * metrics.CharWidth;

    /// <summary>Display columns of one line.</summary>
    public static int Columns(string line)
    {
        var columns = 0;
        foreach (var rune in line.EnumerateRunes())
        {
            columns += IsWide(rune) ? 2 : 1;
        }

        return columns;
    }

    /// <summary>East Asian wide and fullwidth characters, and emoji with default emoji presentation.</summary>
    public static bool IsWide(Rune rune) => rune.Value switch
    {
        >= 0x1100 and <= 0x115F => true,
        >= 0x2E80 and <= 0xA4CF and not 0x303F => true,
        >= 0xAC00 and <= 0xD7A3 => true,
        >= 0xF900 and <= 0xFAFF => true,
        >= 0xFE30 and <= 0xFE4F => true,
        >= 0xFF00 and <= 0xFF60 => true,
        >= 0xFFE0 and <= 0xFFE6 => true,
        0x231A or 0x231B or 0x23E9 or 0x23EA or 0x23EB or 0x23EC or 0x23F0 or 0x23F3 => true,
        0x25FD or 0x25FE or 0x2614 or 0x2615 or 0x267F or 0x2693 or 0x26A1 or 0x26AA or 0x26AB or 0x26BD or 0x26BE => true,
        0x26C4 or 0x26C5 or 0x26CE or 0x26D4 or 0x26EA or 0x26F2 or 0x26F3 or 0x26F5 or 0x26FA or 0x26FD => true,
        0x2705 or 0x270A or 0x270B or 0x2728 or 0x274C or 0x274E or 0x2753 or 0x2754 or 0x2755 or 0x2757 => true,
        0x2795 or 0x2796 or 0x2797 or 0x27B0 or 0x27BF or 0x2B1B or 0x2B1C or 0x2B50 or 0x2B55 => true,
        >= 0x2648 and <= 0x2653 => true,
        >= 0x1F000 and <= 0x1F2FF => true,
        >= 0x1F300 and <= 0x1F64F => true,
        >= 0x1F680 and <= 0x1F6FF => true,
        >= 0x1F900 and <= 0x1F9FF => true,
        >= 0x1FA70 and <= 0x1FAFF => true,
        >= 0x20000 and <= 0x3FFFD => true,
        _ => false,
    };
}
