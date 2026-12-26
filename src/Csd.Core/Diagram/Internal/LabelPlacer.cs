using Csd.Core.Contracts;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// Edge labels (csd-syntax 4.3, 5.1; diagram-contract 4.2): the role name and the multiplicity at the target end, the owner
/// multiplicity at the source end, a moved role name at its <c>Label</c> offset from the path's midpoint, and the qualifier
/// box at the owner's end, with the owner multiplicity beyond it (D-35).
/// </summary>
internal sealed class LabelPlacer(TextMeasurer measurer)
{
    /// <summary>Distance between a label and the line or the box border.</summary>
    private const double Offset = 6;

    /// <summary>Length of the open arrow head at a plain association's target (D-185, as <c>csd-arrow</c> in the canvas and export).</summary>
    private const double ArrowLength = 10;

    private readonly TextMetrics _m = measurer.Metrics;

    /// <param name="edge">The edge.</param>
    /// <param name="points">Its route.</param>
    /// <param name="fromSide">The source box side the route leaves from.</param>
    /// <param name="toSide">The target box side the route ends on.</param>
    /// <param name="fromTemplate">The template box of the source, if it has one.</param>
    /// <param name="toTemplate">The template box of the target, if it has one.</param>
    public (List<EdgeLabel> Labels, Qualifier? Qualifier) Place(DerivedEdge edge, IReadOnlyList<Point> points, Side fromSide, Side toSide, Rect? fromTemplate = null, Rect? toTemplate = null)
    {
        var labels = new List<EdgeLabel>();
        if (points.Count < 2)
        {
            return (labels, null);
        }

        // Labels at the target start past a plain association's arrow head.
        var targetEnd = new EndInfo(points[^1], toSide, edge.Kind == EdgeKind.Association ? ArrowLength : 0);
        if (edge.Label is { } moved)
        {
            var mid = Midpoint(points);
            labels.Add(new EdgeLabel(LabelRole.RoleName, moved.Text ?? edge.RoleName ?? "", new Point(mid.X + moved.X, mid.Y + moved.Y), TextAnchor.Start, edge.RoleUnderline, true));
        }
        else if (edge.RoleName is { } role)
        {
            labels.Add(Slot(LabelRole.RoleName, role, targetEnd, first: true, edge.RoleUnderline));
        }

        if (edge.Multiplicity is { } multiplicity)
        {
            labels.Add(Slot(LabelRole.Multiplicity, multiplicity, targetEnd, first: false, false));
        }

        var sourceEnd = new EndInfo(points[0], fromSide);
        var qualifier = edge.Qualifiers.Count > 0 ? new Qualifier(edge.QualifierLines, QualifierBounds(edge.QualifierLines, sourceEnd, fromTemplate), edge.Qualifiers) : null;
        if (edge.OwnerMultiplicity is { } owner)
        {
            // With a qualifier box, the owner multiplicity goes beyond the box's far edge.
            labels.Add(Slot(LabelRole.OwnerMultiplicity, owner, qualifier is null ? sourceEnd : Beyond(sourceEnd, qualifier.Bounds), first: false, false));
        }

        labels = [.. labels.Select(l => l.Moved ? l : l.Role == LabelRole.OwnerMultiplicity ? ClearOfTemplate(l, fromTemplate, sourceEnd, stacked: false) : ClearOfTemplate(l, toTemplate, targetEnd, stacked: edge.RoleName is not null && edge.Label is null))];
        return (qualifier is null ? labels : [.. labels.Select(l => l.Moved || l.Role == LabelRole.OwnerMultiplicity ? l : ClearOf(l, qualifier.Bounds, toSide))], qualifier);
    }

    /// <summary>On a short edge the qualifier box reaches the labels at the target end: they move sideways, past the box.</summary>
    private EdgeLabel ClearOf(EdgeLabel label, Rect box, Side side)
    {
        var b = Bounds(label);
        if (!Overlap(b, box))
        {
            return label;
        }

        var first = label.Role == LabelRole.RoleName;
        return label with
        {
            Position = side is Side.Left or Side.Right
                ? label.Position with { Y = first ? box.Y + box.Height + _m.LineHeight : box.Y - Offset }
                : label.Position with { X = first ? box.X - Offset : box.X + box.Width + Offset },
        };
    }

    /// <summary>A label under a template box: beside a line to the right side it moves past the template box, above the top it goes left of the line, over the role name.</summary>
    private EdgeLabel ClearOfTemplate(EdgeLabel label, Rect? template, EndInfo end, bool stacked)
    {
        if (template is null || !Overlap(Bounds(label), template))
        {
            return label;
        }

        return end.Side == Side.Top
            ? label with { Position = new Point(end.Point.X - Offset, label.Position.Y - (stacked ? _m.LineHeight : 0)), Anchor = TextAnchor.End }
            : label with { Position = label.Position with { X = template.X + template.Width + Offset }, Anchor = TextAnchor.Start };
    }

    private static bool Overlap(Rect a, Rect b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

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
        var past = end.Clearance;
        Point position;
        TextAnchor anchor;
        if (end.Side is Side.Left or Side.Right)
        {
            var outside = end.Side == Side.Left ? -Offset : Offset;
            anchor = end.Side == Side.Left ? TextAnchor.End : TextAnchor.Start;
            position = new Point(p.X + outside + (end.Side == Side.Left ? -past : past), first ? p.Y + _m.LineHeight : p.Y - Offset);
        }
        else
        {
            anchor = first ? TextAnchor.End : TextAnchor.Start;
            var y = end.Side == Side.Top ? p.Y - Offset - past : p.Y + _m.LineHeight + past;
            position = new Point(first ? p.X - Offset : p.X + Offset, y);
        }

        return new EdgeLabel(role, text, position, anchor, underline, false);
    }

    /// <summary>The size of the qualifier box with these lines.</summary>
    public (double Width, double Height) QualifierSize(IReadOnlyList<string> lines) =>
        (lines.Max(measurer.Width) + (2 * _m.Padding), (lines.Count * _m.LineHeight) + (_m.Padding / 2));

    /// <summary>
    /// The qualifier box sits against the owner's border, centred on the edge's start; next to a template box it slides along
    /// the border just clear of it, as long as it still holds the edge's start.
    /// </summary>
    private Rect QualifierBounds(IReadOnlyList<string> lines, EndInfo end, Rect? template)
    {
        var (w, h) = QualifierSize(lines);
        var p = end.Point;
        var centred = end.Side switch
        {
            Side.Left => new Rect(p.X - w, p.Y - (h / 2), w, h),
            Side.Right => new Rect(p.X, p.Y - (h / 2), w, h),
            Side.Top => new Rect(p.X - (w / 2), p.Y - h, w, h),
            _ => new Rect(p.X - (w / 2), p.Y, w, h),
        };
        if (template is null || !Overlap(centred, template))
        {
            return centred;
        }

        var moved = end.Side == Side.Top ? centred with { X = template.X - w } : centred with { Y = template.Y + template.Height };
        return p.X >= moved.X && p.X <= moved.X + w && p.Y >= moved.Y && p.Y <= moved.Y + h ? moved : centred;
    }

    private static EndInfo Beyond(EndInfo end, Rect box) => end.Side switch
    {
        Side.Left => end with { Point = end.Point with { X = box.X } },
        Side.Right => end with { Point = end.Point with { X = box.X + box.Width } },
        Side.Top => end with { Point = end.Point with { Y = box.Y } },
        _ => end with { Point = end.Point with { Y = box.Y + box.Height } },
    };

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

    /// <param name="Point">Where the edge meets the box.</param>
    /// <param name="Side">The box side.</param>
    /// <param name="Clearance">How far a marker reaches out from the box along the edge; labels start past it.</param>
    private sealed record EndInfo(Point Point, Side Side, double Clearance = 0);
}
