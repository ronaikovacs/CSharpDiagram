using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Editing.Internal;

/// <summary>
/// <c>rerouteEdge</c> (diagram-contract 5.1): a drawn polyline → <c>From</c>, <c>Draw</c> in canonical form (csd-syntax 4.7)
/// and <c>To</c> only when the drawn end differs from the router's (D-40). The tail rule renders candidates: the shortest
/// prefix of the path whose route equals the full path's route is written; an empty prefix removes <c>Draw</c>.
/// </summary>
internal static class RerouteHandler
{
    public static string Reroute(RerouteEdgeEdit edit, EditContext c)
    {
        var e = EdgeTarget.Of(c, edit.Edge);
        var points = edit.Points;
        if (points.Count < 2 || points.Any(p => !double.IsFinite(p.X) || !double.IsFinite(p.Y)))
        {
            throw EditFailure.Invalid("A route needs at least two finite points.");
        }

        var source = c.Box(e.Edge.Source).Box;
        var targetBounds = e.Edge.Target == e.Edge.Source ? null : c.Diagram.Model.Boxes.FirstOrDefault(b => b.Id == e.Edge.Target)?.Bounds;
        points = RouteCanonicalizer.ClipToBoxes(points, source.Bounds, targetBounds);
        var (side, position) = RouteCanonicalizer.Anchor(source.Bounds, points[0], RouteCanonicalizer.FirstDirection(points));
        var start = RouteCanonicalizer.Point(source.Bounds, side, position);
        var path = RouteCanonicalizer.Path(points, side, c.Settings, start);
        var (typeArgument, prefix) = e.Form(c.Settings);
        var tolerance = Math.Max(Math.Max(c.Settings.JogThreshold, (c.Settings.Grid ?? 0) / 2), 1);

        // Candidates are compared with the canonical line (jogs merged, stub and grid applied), ending at the drawn end.
        var end = points[^1];
        var drawn = Simplify(RouteCanonicalizer.Polyline(start, side, path, end, c.Settings.JogThreshold));

        var from = $"{prefix}Side.{side}{(Math.Abs(position - 0.5) < 1e-9 ? "" : $", {Coordinates.Fraction(position)}")}";
        var text = AttributeWriter.Set(c.Text, e.Owner, "From", from, e.Is<A.From>, typeArgument);
        if (Tail(text, e, path, prefix, typeArgument, drawn, tolerance, c) is { } fitting)
        {
            return fitting;
        }

        // D-40: To only when the router would end elsewhere than the drawn end (more than half the jog threshold).
        var full = WithDraw(text, e, path, prefix, typeArgument);
        if (Distance(Render(full, edit.Edge, c)[^1], end) <= c.Settings.JogThreshold / 2 || c.Diagram.Model.Boxes.FirstOrDefault(b => b.Id == e.Edge.Target) is not { } target)
        {
            return full;
        }

        var (toSide, toPosition) = RouteCanonicalizer.Anchor(target.Bounds, end);
        var to = $"{prefix}Side.{toSide}{(Math.Abs(toPosition - 0.5) < 1e-9 ? "" : $", {Coordinates.Fraction(toPosition)}")}";
        text = AttributeWriter.Set(text, e.Owner, "To", to, e.Is<A.To>, typeArgument);
        return Tail(text, e, path, prefix, typeArgument, drawn, tolerance, c) ?? WithDraw(text, e, path, prefix, typeArgument);
    }

    /// <summary>Tail rule: the shortest prefix of <paramref name="path"/> that the router completes to the drawn line, if any.</summary>
    private static string? Tail(string text, EdgeTarget e, List<int> path, string prefix, string? typeArgument, List<Point> drawn, double tolerance, EditContext c)
    {
        for (var k = 0; k <= path.Count; k++)
        {
            var candidate = WithDraw(text, e, path.Take(k).ToList(), prefix, typeArgument);
            if (Same(Render(candidate, e.Edge.Id, c), drawn, tolerance))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary><paramref name="text"/> with this edge's <c>Draw</c> set to <paramref name="path"/>, or removed when it is empty.</summary>
    private static string WithDraw(string text, EdgeTarget e, List<int> path, string prefix, string? typeArgument) => path.Count == 0
        ? AttributeWriter.RemoveAll(text, e.Owner, e.Is<A.Draw>)
        : AttributeWriter.Set(text, e.Owner, "Draw", prefix + string.Join(", ", path.Select(Coordinates.Int)), e.Is<A.Draw>, typeArgument);

    private static List<Point> Render(string text, string edgeId, EditContext c)
    {
        var edge = DiagramBuilder.Build(CsdParser.Parse(text), c.Metrics).Model.Edges.FirstOrDefault(x => x.Id == edgeId)
            ?? throw EditFailure.Invalid($"Edge '{edgeId}' disappeared while rerouting.");
        return Simplify(edge.Points);
    }

    /// <summary>Drops repeated points and points in the middle of a straight run.</summary>
    private static List<Point> Simplify(IReadOnlyList<Point> points)
    {
        var result = new List<Point>();
        foreach (var p in points)
        {
            if (result.Count > 0 && Distance(result[^1], p) < 1e-6)
            {
                continue;
            }

            if (result.Count >= 2 && Collinear(result[^2], result[^1], p))
            {
                result[^1] = p;
                continue;
            }

            result.Add(p);
        }

        return result;
    }

    private static bool Collinear(Point a, Point b, Point p) =>
        (Math.Abs(a.X - b.X) < 1e-6 && Math.Abs(b.X - p.X) < 1e-6) || (Math.Abs(a.Y - b.Y) < 1e-6 && Math.Abs(b.Y - p.Y) < 1e-6);

    private static bool Same(List<Point> a, List<Point> b, double tolerance) =>
        a.Count == b.Count && a.Zip(b).All(pair => Distance(pair.First, pair.Second) <= tolerance);

    private static double Distance(Point a, Point b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

}
