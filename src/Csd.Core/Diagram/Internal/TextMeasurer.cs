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

    /// <summary>East Asian wide and fullwidth characters, and emoji.</summary>
    public static bool IsWide(Rune rune) => rune.Value switch
    {
        >= 0x1100 and <= 0x115F => true,
        >= 0x2E80 and <= 0xA4CF and not 0x303F => true,
        >= 0xAC00 and <= 0xD7A3 => true,
        >= 0xF900 and <= 0xFAFF => true,
        >= 0xFE30 and <= 0xFE4F => true,
        >= 0xFF00 and <= 0xFF60 => true,
        >= 0xFFE0 and <= 0xFFE6 => true,
        >= 0x1F300 and <= 0x1F64F => true,
        >= 0x1F900 and <= 0x1F9FF => true,
        >= 0x20000 and <= 0x3FFFD => true,
        _ => false,
    };
}
