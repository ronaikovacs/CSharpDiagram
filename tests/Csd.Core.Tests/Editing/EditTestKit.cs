using System.Text;
using Csd.Core.Contracts;
using Csd.Core.Editing;
using Csd.Core.Model;

namespace Csd.Core.Tests.Editing;

/// <summary>Applies edits through <see cref="EditApplier"/> and checks the result text.</summary>
internal static class EditTestKit
{
    public static EditSettings Settings { get; } = new(TypeLevelEdgeForm.Generic, JogThreshold: 4, MinStub: 10);

    public static string Apply(string text, CanvasEdit edit, EditSettings? settings = null)
    {
        var outcome = EditApplier.Apply(text, edit, settings ?? Settings, TextMetrics.Default);
        Assert.Null(outcome.Error);
        var result = ApplyEdits(text, outcome.Edits);
        var before = CsdParser.Parse(text).Diagnostics.GroupBy(d => d.Code).ToDictionary(g => g.Key, g => g.Count());
        var added = CsdParser.Parse(result).Diagnostics.GroupBy(d => d.Code).Where(g => g.Count() > before.GetValueOrDefault(g.Key)).Select(g => g.Key).ToList();
        Assert.True(added.Count == 0, $"New diagnostics {string.Join(", ", added)}:\n{result}");
        return result;
    }

    public static EditError Fail(string text, CanvasEdit edit)
    {
        var outcome = EditApplier.Apply(text, edit, Settings, TextMetrics.Default);
        Assert.Empty(outcome.Edits);
        return Assert.IsType<EditError>(outcome.Error);
    }

    /// <summary>Applies non-overlapping edits sorted by position (checked).</summary>
    public static string ApplyEdits(string text, IReadOnlyList<TextEdit> edits)
    {
        var offsets = LineOffsets(text);
        int Offset(Position p) => offsets[p.Line] + p.Character;
        var spans = edits.Select(e => (Start: Offset(e.Range.Start), End: Offset(e.Range.End), e.NewText)).ToList();
        for (var i = 1; i < spans.Count; i++)
        {
            Assert.True(spans[i - 1].End <= spans[i].Start, "Edits overlap or are not sorted.");
        }

        var sb = new StringBuilder(text);
        foreach (var (start, end, newText) in Enumerable.Reverse(spans))
        {
            sb.Remove(start, end - start).Insert(start, newText);
        }

        return sb.ToString();
    }

    private static List<int> LineOffsets(string text)
    {
        var offsets = new List<int> { 0 };
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                offsets.Add(i + 1);
            }
        }

        return offsets;
    }
}
