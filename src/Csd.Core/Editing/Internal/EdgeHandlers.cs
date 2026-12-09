using Csd.Core.Contracts;
using Csd.Core.Diagram;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary>Edge attribute edits (diagram-contract 5.1): anchors, the role name's <c>Label</c>, edge kinds, resetting the route.</summary>
internal static class EdgeHandlers
{
    /// <summary><c>From</c> / <c>To</c>; moving <c>From</c> to another side also removes the edge's <c>Draw</c> (diagram-contract 5.1, D-85).</summary>
    public static string SetAnchor(SetAnchorEdit edit, EditContext c)
    {
        var e = EdgeTarget.Of(c, edit.Edge);
        var (typeArgument, prefix) = e.Form(c.Settings);
        var position = Math.Clamp(edit.Position, 0, 1);
        var arguments = $"{prefix}Side.{edit.Side}{(Math.Abs(position - 0.5) < 1e-9 ? "" : $", {Coordinates.Fraction(position)}")}";
        if (edit.End == AnchorEnd.To)
        {
            return AttributeWriter.Set(c.Text, e.Owner, "To", arguments, e.Is<A.To>, typeArgument);
        }

        // D-85: a Draw path was drawn for the old side; read from another side it would be a different route.
        var text = edit.Side == e.Edge.From.Side ? c.Text : AttributeWriter.RemoveAll(c.Text, e.Owner, e.Is<A.Draw>);
        return AttributeWriter.Set(text, e.Owner, "From", arguments, e.Is<A.From>, typeArgument);
    }

    /// <summary>Removes <c>From</c> or <c>To</c>; a <c>Draw</c> goes with its <c>From</c>, since it needs one (csd-syntax 4.7, D-41).</summary>
    public static string ResetAnchor(ResetAnchorEdit edit, EditContext c)
    {
        var e = EdgeTarget.Of(c, edit.Edge);
        if (edit.End == AnchorEnd.To)
        {
            return AttributeWriter.RemoveAll(c.Text, e.Owner, e.Is<A.To>);
        }

        var text = AttributeWriter.RemoveAll(c.Text, e.Owner, e.Is<A.Draw>);
        return AttributeWriter.RemoveAll(text, e.Owner, e.Is<A.From>);
    }

    public static string ResetRoute(ResetRouteEdit edit, EditContext c)
    {
        var e = EdgeTarget.Of(c, edit.Edge);
        return AttributeWriter.RemoveAll(c.Text, e.Owner, e.Is<A.Draw>);
    }

    /// <summary>Writes the role name's position as an offset from the path's midpoint; format 0.1 also writes its current text (D-108).</summary>
    public static string MoveLabel(MoveLabelEdit edit, EditContext c)
    {
        var e = EdgeTarget.Of(c, edit.Edge);
        var role = e.IsMemberEdge ? e.Edge.Labels.FirstOrDefault(l => l.Role == LabelRole.RoleName) : null;
        if (role is null)
        {
            throw EditFailure.Invalid($"Edge '{edit.Edge}' has no role name to move.");
        }

        var mid = Midpoint(e.Edge.Points);
        var (dx, dy) = (Coordinates.Whole(edit.X - mid.X, c.Settings.Grid), Coordinates.Whole(edit.Y - mid.Y, c.Settings.Grid));
        var offset = $"{Coordinates.Int(dx)}, {Coordinates.Int(dy)}";
        return AttributeWriter.Set(c.Text, e.Owner, "Label", c.Model.File.Format == "0.1" ? $"{AttributeWriter.Literal(role.Text)}, {offset}" : offset, a => a is A.Label);
    }

    /// <summary>
    /// <c>association</c> removes <c>Aggregation</c> / <c>Composition</c> (diagram-contract 5.2); <c>aggregation</c> and
    /// <c>composition</c> rename an existing edge-kind attribute (keeping its multiplicities) or add one; <c>none</c> adds <c>NoEdge</c>.
    /// </summary>
    public static string SetEdgeKind(SetEdgeKindEdit edit, EditContext c)
    {
        if (NoEdgeLine(c, edit.Edge) is { } line)
        {
            // D-90: a member listed because of NoEdge becomes an edge again.
            var owner = new Owner.Member(line.Id[..line.Id.IndexOf("::", StringComparison.Ordinal)], line.Id);
            var text = edit.EdgeKind == MemberEdgeKind.None ? c.Text : AttributeWriter.RemoveAll(c.Text, owner, a => a is A.NoEdge or A.EdgeKind);
            return edit.EdgeKind is MemberEdgeKind.Aggregation or MemberEdgeKind.Composition
                ? AttributeWriter.Add(text, owner, edit.EdgeKind.ToString(), null)
                : text;
        }

        var e = EdgeTarget.Of(c, edit.Edge);
        if (!e.IsMemberEdge)
        {
            throw EditFailure.Invalid($"Edge '{edit.Edge}' is not a member edge.");
        }

        static bool Kind(A a) => a is A.EdgeKind;
        var member = c.Model.FindType(((Owner.Member)e.Owner).TypeId)!.Members.Single(m => m.Id == ((Owner.Member)e.Owner).Id);
        var existing = member.Attributes.LastOrDefault(Kind) as A.EdgeKind;
        switch (edit.EdgeKind)
        {
            case MemberEdgeKind.None:
                // At most one kind attribute per member (csd-syntax 4.3): NoEdge replaces it.
                return AttributeWriter.Add(AttributeWriter.RemoveAll(c.Text, e.Owner, Kind), e.Owner, "NoEdge", null);
            case MemberEdgeKind.Association when existing is { Syntax.ArgumentList.Arguments.Count: > 0 } && c.Model.File.Format == "0.1":
                // Multiplicities stay: Composition("1..*") → Association("1..*") (diagram-contract 5.2).
                return AttributeWriter.Rename(c.Text, e.Owner, Kind, "Association");
            case MemberEdgeKind.Association:
                return AttributeWriter.RemoveAll(c.Text, e.Owner, Kind);
            default:
                var name = edit.EdgeKind.ToString();
                return existing is not null
                    ? AttributeWriter.Rename(AttributeWriter.RemoveAll(c.Text, e.Owner, a => a is A.NoEdge), e.Owner, Kind, name)
                    : AttributeWriter.Add(AttributeWriter.RemoveAll(c.Text, e.Owner, a => a is A.NoEdge), e.Owner, name, null);
        }
    }

    private static MemberLine? NoEdgeLine(EditContext c, string id) =>
        c.Diagram.Model.Boxes.SelectMany(b => b.Compartments).SelectMany(k => k.Lines).FirstOrDefault(l => l.Id == id && l.NoEdge == true);

    private static Point Midpoint(IReadOnlyList<Point> points)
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
}
