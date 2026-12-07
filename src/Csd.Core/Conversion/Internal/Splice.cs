using System.Text;

namespace Csd.Core.Conversion.Internal;

/// <summary>Collects non-overlapping replacements in one text and applies them together. New text uses <c>\n</c>; it is
/// converted to the text's own line break.</summary>
internal sealed class Splice
{
    private readonly List<(int Start, int End, string Text, int Order)> changes = [];

    public bool IsEmpty => changes.Count == 0;

    public void Replace(int start, int end, string text)
    {
        if (start > end)
        {
            throw new ArgumentOutOfRangeException(nameof(start), "Start after end.");
        }

        changes.Add((start, end, text, changes.Count));
    }

    public void Insert(int position, string text) => Replace(position, position, text);

    public string Apply(string text)
    {
        var nl = LineBreak(text);
        var ordered = changes.OrderBy(c => c.Start).ThenBy(c => c.Order).ToList();
        var sb = new StringBuilder(text.Length + 256);
        var at = 0;
        foreach (var (start, end, replacement, _) in ordered)
        {
            if (start < at)
            {
                throw new InvalidOperationException($"Overlapping changes at {start}.");
            }

            sb.Append(text, at, start - at).Append(nl == "\n" ? replacement : replacement.Replace("\n", nl, StringComparison.Ordinal));
            at = end;
        }

        return sb.Append(text, at, text.Length - at).ToString();
    }

    public static string LineBreak(string text) => text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
}
