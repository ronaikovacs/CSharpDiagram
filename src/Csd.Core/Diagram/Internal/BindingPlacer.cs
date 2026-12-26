using Csd.Core.Contracts;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// Places the binding labels (<c>«bind» T → Order</c>, several bindings on a line each, csd-syntax 5.1) once everything else is placed: beside or above a
/// segment of their own line, where they cover no box, note, label or other line, as near to the source as possible (T-0163).
/// </summary>
internal sealed class BindingPlacer(TextMeasurer measurer, LabelPlacer labels)
{
    /// <summary>Distance between the label and its line.</summary>
    private const double Gap = 6;

    // What a place costs: covering a box, a note or another text makes something unreadable, a crossing line only untidy.
    private const double CoversBox = 1000;
    private const double CoversText = 300;
    private const double CrossesLine = 20;
    private const double FurtherAway = 12;

    /// <summary>How many lines of text away from a horizontal segment a label may stand.</summary>
    private const int Steps = 12;

    private static readonly double[] Along = [0.5, 0.25, 0.75, 0.1, 0.9];

    private readonly TextMetrics _m = measurer.Metrics;

    /// <summary>The edges with their binding: one label per line of <paramref name="texts"/> (one list per edge, empty for none).</summary>
    public List<Edge> Place(IReadOnlyList<Edge> edges, IReadOnlyList<IReadOnlyList<string>> texts, IReadOnlyList<Box> boxes, IReadOnlyList<Note> notes)
    {
        var result = edges.ToList();
        if (texts.All(t => t.Count == 0))
        {
            return result;
        }

        var solid = boxes.Select(b => b.Bounds).Concat(boxes.Select(b => b.Template?.Bounds).OfType<Rect>()).Concat(notes.Select(n => n.Bounds)).ToList();
        var written = edges.SelectMany(e => e.Labels.Select(labels.Bounds)).Concat(edges.Select(e => e.Qualifier?.Bounds).OfType<Rect>()).ToList();
        var lines = edges.SelectMany(e => e.Points.Zip(e.Points.Skip(1), Between)).ToList();
        for (var i = 0; i < result.Count; i++)
        {
            if (texts[i].Count == 0 || result[i].Points.Count < 2)
            {
                continue;
            }

            var best = Candidates(texts[i], result[i].Points)
                .Select(c => (c.Lines, c.Bounds, Cost: c.Cost
                    + (CoversBox * solid.Count(r => Overlap(r, c.Bounds)))
                    + (CoversText * written.Count(r => Overlap(r, c.Bounds)))
                    + (CrossesLine * lines.Count(r => Overlap(r, c.Bounds)))))
                .MinBy(c => c.Cost);
            result[i] = result[i] with { Labels = [.. result[i].Labels, .. best.Lines] };
            written.Add(best.Bounds);
        }

        return result;
    }

    /// <summary>Both sides of every segment at several points; later segments, points off the middle and short segments cost a little more.</summary>
    private IEnumerable<(IReadOnlyList<EdgeLabel> Lines, Rect Bounds, double Cost)> Candidates(IReadOnlyList<string> text, IReadOnlyList<Point> points)
    {
        var width = text.Max(measurer.Width);
        var below = (text.Count - 1) * _m.LineHeight; // from the first line to the last
        for (var i = 0; i + 1 < points.Count; i++)
        {
            var (a, b) = (points[i], points[i + 1]);
            var (dx, dy) = (b.X - a.X, b.Y - a.Y);
            var vertical = Math.Abs(dy) >= Math.Abs(dx);
            var room = vertical ? Math.Abs(dy) >= below + _m.LineHeight : Math.Abs(dx) >= width;
            for (var k = 0; k < Along.Length; k++)
            {
                var p = new Point(a.X + (dx * Along[k]), a.Y + (dy * Along[k]));
                foreach (var second in (bool[])[false, true])
                {
                    // Between two boxes side by side there may be no room at the line itself: then further above or below it.
                    for (var away = 0; away < (vertical ? 1 : Steps); away++)
                    {
                        var (position, anchor) = vertical
                            ? (new Point(p.X + (second ? -Gap : Gap), p.Y + (_m.FontSize / 2) - (below / 2)), second ? TextAnchor.End : TextAnchor.Start)
                            : (new Point(p.X, (second ? p.Y + _m.LineHeight : p.Y - Gap - below) + ((second ? away : -away) * _m.LineHeight)), TextAnchor.Middle);
                        var lines = text.Select((t, n) => new EdgeLabel(LabelRole.Binding, t, position with { Y = position.Y + (n * _m.LineHeight) }, anchor, false, false)).ToList();
                        yield return (lines, Around(lines.Select(labels.Bounds)), (i * 4) + k + (second ? 0.5 : 0) + (room ? 0 : 10) + (away * FurtherAway));
                    }
                }
            }
        }
    }

    private static Rect Around(IEnumerable<Rect> lines) => lines.Aggregate((a, b) =>
    {
        var (x, y) = (Math.Min(a.X, b.X), Math.Min(a.Y, b.Y));
        return new Rect(x, y, Math.Max(a.X + a.Width, b.X + b.Width) - x, Math.Max(a.Y + a.Height, b.Y + b.Height) - y);
    });

    private static Rect Between(Point a, Point b) =>
        new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    private static bool Overlap(Rect a, Rect b) =>
        a.X <= b.X + b.Width && b.X <= a.X + a.Width && a.Y <= b.Y + b.Height && b.Y <= a.Y + a.Height;
}
