using Csd.Core.Contracts;
using Csd.Core.Diagram;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary><c>arrange</c> (T-0110): positions from the layered layout, routes and anchors of touching lines reset (D-193).</summary>
internal static class ArrangeHandler
{
    public static string Apply(ArrangeEdit edit, EditContext c)
    {
        var drawn = c.Diagram.Model;
        if (edit.Boxes?.FirstOrDefault(id => drawn.Boxes.All(b => b.Id != id)) is { } unknown)
        {
            throw EditFailure.Invalid($"Unknown box '{unknown}'.");
        }

        var positions = Arrangement.Layered(drawn, edit.Boxes, c.Settings.Grid);
        var text = c.Text;
        foreach (var (id, corner) in positions.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            var (x, y) = (Coordinates.Whole(corner.X, c.Settings.Grid), Coordinates.Whole(corner.Y, c.Settings.Grid));
            text = AttributeWriter.Set(text, new Owner.Type(c.Box(id).Type.Id), "Position", $"{Coordinates.Int(x)}, {Coordinates.Int(y)}", a => a is A.Position);
        }

        // Only lines that have something to reset: each write parses the text again.
        foreach (var edge in drawn.Edges.Where(e => (positions.ContainsKey(e.Source) || positions.ContainsKey(e.Target)) && (e.Route is not null || e.From.Fixed || e.To.Fixed)))
        {
            var target = EdgeTarget.Of(c, edge.Id);
            text = AttributeWriter.RemoveAll(text, target.Owner, a => target.Is<A.Draw>(a) || target.Is<A.From>(a) || target.Is<A.To>(a));
        }

        return text;
    }
}
