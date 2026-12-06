using Csd.Core.Contracts;
using Csd.Core.Model;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// Notes (csd-syntax 4.1, 4.2 <c>Note</c>; diagram-contract 3.2, 4.3): file notes at their absolute position, type and member
/// notes relative to the type's box, sized from their text, with a dashed connector to the owner (D-33).
/// </summary>
internal sealed class NotePlacer
{
    private readonly List<Pending> _attached = [];
    private readonly List<Pending> _free = [];
    private readonly TextMetrics _m;
    private readonly TextMeasurer _measurer;

    public NotePlacer(CsdModel model, VisibilityResolver visibility, TextMeasurer measurer)
    {
        _measurer = measurer;
        _m = measurer.Metrics;
        foreach (var type in model.Types.Where(t => !visibility.IsHidden(t)))
        {
            Collect(_attached, type.Id, type.Id, null, type.Attributes);
            foreach (var member in type.Members.Where(m => !visibility.IsHidden(m)))
            {
                Collect(_attached, member.Id, type.Id, member.Id, member.Attributes);
            }
        }

        Collect(_free, "file", null, null, model.File.Attributes);
    }

    /// <summary>Per box id, its notes' bounds relative to the box (for the layout).</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<Rect>> Relative() =>
        _attached.GroupBy(p => p.BoxId!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Rect>)[.. g.Select(p => p.Bounds)], StringComparer.Ordinal);

    /// <summary>Free notes' bounds (absolute).</summary>
    public IReadOnlyList<Rect> Free() => [.. _free.Select(p => p.Bounds)];

    /// <summary>All notes: attached ones in type order, then file notes.</summary>
    /// <param name="boxes">The placed boxes.</param>
    /// <param name="roleNames">Per member drawn as an edge, the rectangle of its role name: its notes connect there (4.2 <c>Note</c>).</param>
    public List<Note> Place(IReadOnlyList<Box> boxes, IReadOnlyDictionary<string, Rect> roleNames)
    {
        var byId = boxes.ToDictionary(b => b.Id, StringComparer.Ordinal);
        var result = new List<Note>();
        foreach (var p in _attached)
        {
            var box = byId[p.BoxId!];
            var bounds = p.Bounds with { X = box.Bounds.X + p.Bounds.X, Y = box.Bounds.Y + p.Bounds.Y };
            var connector = p.MemberId is { } member && roleNames.TryGetValue(member, out var role)
                ? Connector(role, null, bounds)
                : Connector(box.Bounds, p.MemberId is null ? null : box.Compartments.SelectMany(c => c.Lines).FirstOrDefault(l => l.Id == p.MemberId), bounds);
            result.Add(new Note(p.Id, p.Text, bounds, p.Owner, connector));
        }

        result.AddRange(_free.Select(p => new Note(p.Id, p.Text, p.Bounds, "file")));
        return result;
    }

    private void Collect(List<Pending> into, string owner, string? boxId, string? memberId, IReadOnlyList<A> attributes)
    {
        var index = 0;
        foreach (var note in attributes.OfType<A.Note>())
        {
            var lines = note.Text.Split('\n').Length;
            var bounds = new Rect(note.X, note.Y, _measurer.Width(note.Text) + (2 * _m.Padding), (lines * _m.LineHeight) + _m.Padding);
            into.Add(new Pending($"note:{owner}#{index++}", note.Text, owner, boxId, memberId, bounds));
        }
    }

    /// <summary>
    /// A straight dashed line from the owner's border to the note's border: horizontal or vertical through the middle of the
    /// shared range when the two overlap on one axis, otherwise between the nearest points. A listed member is reached
    /// at its line when the note is beside the box and the line lies inside it (a <c>Size</c> may cut lines off). Null when the note overlaps the box.
    /// </summary>
    private List<Point>? Connector(Rect b, MemberLine? line, Rect note)
    {
        if (Intersects(b, note))
        {
            return null;
        }

        var beside = note.X >= b.X + b.Width || note.X + note.Width <= b.X;
        var lineY = line is null ? double.NaN : b.Y + line.Baseline - (_m.LineHeight / 2);
        if (beside && lineY > b.Y && lineY < b.Y + b.Height)
        {
            var y = lineY;
            var leftOfBox = note.X + note.Width <= b.X;
            var start = new Point(leftOfBox ? b.X : b.X + b.Width, y);
            var end = new Point(leftOfBox ? note.X + note.Width : note.X, Math.Clamp(y, note.Y, note.Y + note.Height));
            return [start, end];
        }

        var x0 = Math.Max(b.X, note.X);
        var x1 = Math.Min(b.X + b.Width, note.X + note.Width);
        if (x0 < x1)
        {
            var x = (x0 + x1) / 2;
            return note.Y >= b.Y + b.Height
                ? [new Point(x, b.Y + b.Height), new Point(x, note.Y)]
                : [new Point(x, b.Y), new Point(x, note.Y + note.Height)];
        }

        var y0 = Math.Max(b.Y, note.Y);
        var y1 = Math.Min(b.Y + b.Height, note.Y + note.Height);
        if (y0 < y1)
        {
            var y = (y0 + y1) / 2;
            return note.X >= b.X + b.Width
                ? [new Point(b.X + b.Width, y), new Point(note.X, y)]
                : [new Point(b.X, y), new Point(note.X + note.Width, y)];
        }

        return [Nearest(b, note), Nearest(note, b)];
    }

    /// <summary>The corner of <paramref name="from"/> closest to <paramref name="to"/> (they overlap on neither axis).</summary>
    private static Point Nearest(Rect from, Rect to) => new(
        to.X >= from.X + from.Width ? from.X + from.Width : from.X,
        to.Y >= from.Y + from.Height ? from.Y + from.Height : from.Y);

    private static bool Intersects(Rect a, Rect b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    private sealed record Pending(string Id, string Text, string Owner, string? BoxId, string? MemberId, Rect Bounds);
}
