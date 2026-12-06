using Csd.Core.Contracts;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// Edge labels (csd-syntax 4.3, 5.1; diagram-contract 4.2): the role name and the multiplicity at the target end, the owner
/// multiplicity at the source end, a moved role name at its <c>Label</c> offset from the path's midpoint, and the qualifier
/// box at the owner's end (D-35).
/// </summary>
internal sealed class LabelPlacer(TextMeasurer measurer)
{
    /// <summary>Distance between a label and the line or the box border.</summary>
    private const double Offset = 6;

    private readonly TextMetrics _m = measurer.Metrics;

    public (List<EdgeLabel> Labels, Qualifier? Qualifier) Place(DerivedEdge edge, IReadOnlyList<Point> points)
    {
        var labels = new List<EdgeLabel>();
        if (points.Count < 2)
        {
            return (labels, null);
        }

        var targetEnd = End(points[^1], points[^2]);
        if (edge.Label is { } moved)
        {
            var mid = Midpoint(points);
            labels.Add(new EdgeLabel(LabelRole.RoleName, moved.Text, new Point(mid.X + moved.X, mid.Y + moved.Y), TextAnchor.Start, edge.RoleUnderline, true));
        }
        else if (edge.RoleName is { } role)
        {
            labels.Add(Slot(LabelRole.RoleName, role, targetEnd, first: true, edge.RoleUnderline));
        }

        if (edge.Multiplicity is { } multiplicity)
        {
            labels.Add(Slot(LabelRole.Multiplicity, multiplicity, targetEnd, first: false, false));
        }

        var sourceEnd = End(points[0], points[1]);
        if (edge.OwnerMultiplicity is { } owner)
        {
            labels.Add(Slot(LabelRole.OwnerMultiplicity, owner, sourceEnd, first: false, false));
        }

        var qualifier = edge.Qualifier is { } text ? new Qualifier(text, QualifierBounds(text, sourceEnd)) : null;
        return (labels, qualifier);
    }

    /// <summary>An approximate rectangle around a label (for <c>bounds</c> and note connectors).</summary>
    public Rect Bounds(EdgeLabel label)
    {
        var width = measurer.Width(label.Text);
        var x = label.Anchor switch
        {
            TextAnchor.End => label.Position.X - width,
            TextAnchor.Middle => label.Position.X - (width / 2),
            _ => label.Position.X,
        };
        return new Rect(x, label.Position.Y - _m.FontSize, width, _m.FontSize + (_m.LineHeight - _m.FontSize) / 2);
    }

    /// <summary>
    /// One of two slots at an end. Along a horizontal end: the first slot (role name) below the line, the second
    /// (multiplicity) above, both on the outside of the box. Along a vertical end: the first left of the line, the second
    /// right, both outside the box.
    /// </summary>
    private EdgeLabel Slot(LabelRole role, string text, EndInfo end, bool first, bool underline)
    {
        var p = end.Point;
        Point position;
        TextAnchor anchor;
        if (end.Side is Side.Left or Side.Right)
        {
            var outside = end.Side == Side.Left ? -Offset : Offset;
            anchor = end.Side == Side.Left ? TextAnchor.End : TextAnchor.Start;
            position = new Point(p.X + outside, first ? p.Y + _m.LineHeight : p.Y - Offset);
        }
        else
        {
            anchor = first ? TextAnchor.End : TextAnchor.Start;
            var y = end.Side == Side.Top ? p.Y - Offset : p.Y + _m.LineHeight;
            position = new Point(first ? p.X - Offset : p.X + Offset, y);
        }

        return new EdgeLabel(role, text, position, anchor, underline, false);
    }

    /// <summary>The qualifier box sits against the owner's border, centred on the edge's start.</summary>
    private Rect QualifierBounds(string text, EndInfo end)
    {
        var (w, h) = (measurer.Width(text) + (2 * _m.Padding), _m.LineHeight + (_m.Padding / 2));
        var p = end.Point;
        return end.Side switch
        {
            Side.Left => new Rect(p.X - w, p.Y - (h / 2), w, h),
            Side.Right => new Rect(p.X, p.Y - (h / 2), w, h),
            Side.Top => new Rect(p.X - (w / 2), p.Y - h, w, h),
            _ => new Rect(p.X - (w / 2), p.Y, w, h),
        };
    }

    /// <summary>The side of the box an end point lies on, from the direction of the segment that leaves it.</summary>
    private static EndInfo End(Point end, Point next)
    {
        var side = Math.Abs(end.Y - next.Y) < 1e-6
            ? (next.X < end.X ? Side.Left : Side.Right)
            : (next.Y < end.Y ? Side.Top : Side.Bottom);
        return new EndInfo(end, side);
    }

    /// <summary>The point halfway along the polyline (csd-syntax 4.1).</summary>
    internal static Point Midpoint(IReadOnlyList<Point> points)
    {
        var lengths = points.Zip(points.Skip(1), (a, b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y)).ToList();
        var half = lengths.Sum() / 2;
        for (var i = 0; i < lengths.Count; i++)
        {
            if (half <= lengths[i] && lengths[i] > 0)
            {
                var t = half / lengths[i];
                return new Point(points[i].X + ((points[i + 1].X - points[i].X) * t), points[i].Y + ((points[i + 1].Y - points[i].Y) * t));
            }

            half -= lengths[i];
        }

        return points[^1];
    }

    private sealed record EndInfo(Point Point, Side Side);
}
