using Csd.Core.Contracts;

namespace Csd.Core.Editing.Internal;

/// <summary>
/// A drawn orthogonal polyline → <c>From</c> side and position + a <c>Draw</c> path in canonical form (csd-syntax 4.7):
/// tiny jogs count as zero, zero segments are merged away, the first segment is at least the minimum stub, and bends snap
/// to the grid. The tail rule needs the router and is applied by the <c>rerouteEdge</c> handler.
/// </summary>
internal static class RouteCanonicalizer
{
    private const double Eps = 1e-6;

    /// <summary>
    /// The side the route leaves <paramref name="box"/> from and the position along it (0–1). Of the sides the point lies on
    /// (within one unit), the one whose outward direction matches the first segment wins, so a corner start picks the side
    /// the line actually leaves; a point on no side takes the nearest side.
    /// </summary>
    public static (Side Side, double Position) Anchor(Rect box, Point p, (double X, double Y)? direction = null)
    {
        var distances = new (Side Side, double Distance)[]
        {
            (Side.Top, Math.Abs(p.Y - box.Y)),
            (Side.Bottom, Math.Abs(p.Y - (box.Y + box.Height))),
            (Side.Left, Math.Abs(p.X - box.X)),
            (Side.Right, Math.Abs(p.X - (box.X + box.Width))),
        };
        var onSides = distances.Where(d => d.Distance <= 1).Select(d => d.Side).ToList();
        var leaving = direction is { } dir ? onSides.Where(s => Outward(s) == (Math.Sign(dir.X), Math.Sign(dir.Y))).ToList() : [];
        var side = leaving.Count > 0 ? leaving[0] : distances.OrderBy(d => d.Distance).First().Side;
        var position = side is Side.Top or Side.Bottom ? (p.X - box.X) / box.Width : (p.Y - box.Y) / box.Height;
        return (side, Math.Round(Math.Clamp(position, 0, 1), 3));
    }

    /// <summary>
    /// D-92: a drawn polyline that runs back through its <paramref name="source"/> box starts where it last leaves it; one
    /// that enters its <paramref name="target"/> box before its end ends where it first enters it. A path counts as passing
    /// through a box only when it goes more than one unit inside (as <see cref="Anchor"/> allows one unit). Returns the points
    /// unchanged when clipping would leave no route (for example when the boxes overlap).
    /// </summary>
    public static IReadOnlyList<Point> ClipToBoxes(IReadOnlyList<Point> points, Rect source, Rect? target)
    {
        // Only a path that goes more than one unit into a box counts; one along its border does not.
        static Rect Inner(Rect r) => new(r.X + 1 + Eps, r.Y + 1 + Eps, Math.Max(0, r.Width - 2 - (2 * Eps)), Math.Max(0, r.Height - 2 - (2 * Eps)));
        var clipped = points.ToList();
        var last = Enumerable.Range(0, clipped.Count - 1).LastOrDefault(i => Clip(clipped[i], clipped[i + 1], Inner(source)) is not null, -1);
        if (last >= 0 && Clip(clipped[last], clipped[last + 1], source) is { } exit && !(last == clipped.Count - 2 && exit.T1 >= 1 - Eps))
        {
            clipped = [Lerp(clipped[last], clipped[last + 1], exit.T1), .. clipped.Skip(last + 1)];
        }

        if (target is { } t)
        {
            var first = Enumerable.Range(0, clipped.Count - 1).FirstOrDefault(i => Clip(clipped[i], clipped[i + 1], Inner(t)) is not null, -1);
            if (first >= 0 && Clip(clipped[first], clipped[first + 1], t) is { } entry && !(first == 0 && entry.T0 <= Eps))
            {
                clipped = [.. clipped.Take(first + 1), Lerp(clipped[first], clipped[first + 1], entry.T0)];
            }
        }

        clipped = clipped.Where((p, i) => i == 0 || Math.Abs(p.X - clipped[i - 1].X) > Eps || Math.Abs(p.Y - clipped[i - 1].Y) > Eps).ToList();
        return clipped.Count >= 2 ? clipped : points;
    }

    /// <summary>The part of segment a → b inside the closed <paramref name="box"/>, as parameters 0–1 (Liang–Barsky), or null.</summary>
    private static (double T0, double T1)? Clip(Point a, Point b, Rect box)
    {
        var (t0, t1) = (0.0, 1.0);
        var (dx, dy) = (b.X - a.X, b.Y - a.Y);
        foreach (var (p, q) in new[] { (-dx, a.X - box.X), (dx, box.X + box.Width - a.X), (-dy, a.Y - box.Y), (dy, box.Y + box.Height - a.Y) })
        {
            if (Math.Abs(p) < Eps)
            {
                if (q < -Eps)
                {
                    return null;
                }

                continue;
            }

            var r = q / p;
            if (p < 0)
            {
                t0 = Math.Max(t0, r);
            }
            else
            {
                t1 = Math.Min(t1, r);
            }
        }

        return t0 <= t1 + Eps ? (t0, t1) : null;
    }

    private static Point Lerp(Point a, Point b, double t) => new(a.X + ((b.X - a.X) * t), a.Y + ((b.Y - a.Y) * t));

    /// <summary>The direction of the first segment with a length, or null.</summary>
    public static (double X, double Y)? FirstDirection(IReadOnlyList<Point> points)
    {
        for (var i = 0; i + 1 < points.Count; i++)
        {
            var (dx, dy) = (points[i + 1].X - points[i].X, points[i + 1].Y - points[i].Y);
            if (Math.Abs(dx) > Eps || Math.Abs(dy) > Eps)
            {
                return (dx, dy);
            }
        }

        return null;
    }

    /// <summary>
    /// The point on <paramref name="side"/> of <paramref name="box"/> at <paramref name="position"/>, in whole units like the
    /// router's anchors (csd-syntax 4.6, B-0001).
    /// </summary>
    public static Point Point(Rect box, Side side, double position) => side switch
    {
        Side.Top => new Point(Along(box.X, box.Width, position), box.Y),
        Side.Bottom => new Point(Along(box.X, box.Width, position), box.Y + box.Height),
        Side.Left => new Point(box.X, Along(box.Y, box.Height, position)),
        _ => new Point(box.X + box.Width, Along(box.Y, box.Height, position)),
    };

    private static double Along(double start, double length, double at) =>
        Math.Clamp(Math.Round(start + (length * at), MidpointRounding.AwayFromZero), start, start + length);

    /// <summary>
    /// The line a path describes from <paramref name="start"/>, then on to <paramref name="end"/>: straight when it is in
    /// line with the last segment, otherwise with one corner that keeps the turns alternating. An end closer to the path's
    /// tip than <paramref name="jogThreshold"/> on both axes is a tiny jog and is left out.
    /// </summary>
    public static List<Point> Polyline(Point start, Side side, IReadOnlyList<int> path, Point end, double jogThreshold)
    {
        var points = new List<Point> { start };
        var horizontal = side is Side.Left or Side.Right;
        var outward = side is Side.Right or Side.Bottom ? 1 : -1;
        for (var i = 0; i < path.Count; i++)
        {
            var length = i == 0 ? path[i] * outward : path[i];
            var last = points[^1];
            points.Add(horizontal ? new Point(last.X + length, last.Y) : new Point(last.X, last.Y + length));
            horizontal = !horizontal;
        }

        var tip = points[^1];
        if (Math.Abs(tip.X - end.X) < jogThreshold && Math.Abs(tip.Y - end.Y) < jogThreshold)
        {
            return points;
        }

        if (Math.Abs(tip.X - end.X) > Eps && Math.Abs(tip.Y - end.Y) > Eps)
        {
            // horizontal now names the axis of the next (automatic) segment.
            points.Add(horizontal ? new Point(end.X, tip.Y) : new Point(tip.X, end.Y));
        }

        points.Add(end);
        return points;
    }

    private static (int X, int Y) Outward(Side side) => side switch
    {
        Side.Top => (0, -1),
        Side.Bottom => (0, 1),
        Side.Left => (-1, 0),
        _ => (1, 0),
    };

    /// <summary>The path numbers of <paramref name="points"/> leaving <paramref name="side"/>, in canonical form (without the tail rule).</summary>
    /// <param name="points">The drawn polyline; the first point is the anchor.</param>
    /// <param name="side">The <c>From</c> side.</param>
    /// <param name="settings">Jog threshold, minimum stub and grid.</param>
    /// <param name="anchor">The anchor point the path is read from (B-0001: the whole-unit point of <c>From</c>); by default the first point.</param>
    public static List<int> Path(IReadOnlyList<Point> points, Side side, EditSettings settings, Point? anchor = null)
    {
        var snapped = Snap(points, settings.Grid, anchor ?? points[0]);
        var numbers = Raw(snapped, side);
        return Canonical(numbers, settings);
    }

    /// <summary>The canonical rules on a raw path (csd-syntax 4.7 table, in its order).</summary>
    public static List<int> Canonical(List<int> numbers, EditSettings settings)
    {
        var path = new List<int>(numbers);
        if (path.Count == 0)
        {
            return path;
        }

        // Tiny jogs: further numbers below the threshold count as zero.
        for (var i = 1; i < path.Count; i++)
        {
            if (Math.Abs(path[i]) < settings.JogThreshold)
            {
                path[i] = 0;
            }
        }

        // Zero segments: remove a zero and add its neighbours (same axis); a zero at the end is dropped. Repeat.
        while (true)
        {
            var zero = path.FindIndex(1, n => n == 0);
            if (zero < 0)
            {
                break;
            }

            if (zero == path.Count - 1)
            {
                path.RemoveAt(zero);
                continue;
            }

            path[zero - 1] += path[zero + 1];
            path.RemoveRange(zero, 2);
        }

        // Minimum stub: the first number never runs back into the box.
        path[0] = Math.Max(path[0], (int)Math.Ceiling(settings.MinStub));
        return path;
    }

    /// <summary>
    /// Segment numbers alternating between the axes, starting with the axis out of <paramref name="side"/>; two segments on
    /// the same axis in a row get a zero between them. The first number is signed along the outward direction.
    /// </summary>
    private static List<int> Raw(List<Point> points, Side side)
    {
        var numbers = new List<int>();
        var horizontal = side is Side.Left or Side.Right;
        var outward = side is Side.Right or Side.Bottom ? 1 : -1;
        var expectHorizontal = horizontal;
        for (var i = 0; i + 1 < points.Count; i++)
        {
            var (a, b) = (points[i], points[i + 1]);
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            if (Math.Abs(dx) < Eps && Math.Abs(dy) < Eps)
            {
                continue;
            }

            if (Math.Abs(dx) > Eps && Math.Abs(dy) > Eps)
            {
                throw EditFailure.Invalid("Routes are orthogonal: every segment must be horizontal or vertical.");
            }

            var isHorizontal = Math.Abs(dy) < Eps;
            if (isHorizontal != expectHorizontal)
            {
                numbers.Add(0);
                expectHorizontal = !expectHorizontal;
            }

            var length = (int)Math.Round(isHorizontal ? dx : dy, MidpointRounding.AwayFromZero);
            numbers.Add(numbers.Count == 0 ? length * outward : length);
            expectHorizontal = !expectHorizontal;
        }

        return numbers;
    }

    /// <summary>
    /// Whole units; with a grid, every bend after the anchor snaps to grid points, except a coordinate a bend shares with the
    /// end (the end stays on the target in whole units). The first point is replaced by <paramref name="anchor"/>, so the
    /// numbers are measured from where the route really starts and the bends land exactly.
    /// </summary>
    private static List<Point> Snap(IReadOnlyList<Point> points, double? grid, Point anchor)
    {
        var result = new List<Point> { anchor };
        for (var i = 1; i < points.Count; i++)
        {
            var p = points[i];
            var snapped = grid is > 0
                ? new Point(Math.Round(p.X / grid.Value, MidpointRounding.AwayFromZero) * grid.Value, Math.Round(p.Y / grid.Value, MidpointRounding.AwayFromZero) * grid.Value)
                : new Point(Math.Round(p.X, MidpointRounding.AwayFromZero), Math.Round(p.Y, MidpointRounding.AwayFromZero));

            // Keep segments orthogonal: a coordinate equal to the previous point's before snapping stays equal after.
            var prev = points[i - 1];
            snapped = new Point(Math.Abs(p.X - prev.X) < Eps ? result[^1].X : snapped.X, Math.Abs(p.Y - prev.Y) < Eps ? result[^1].Y : snapped.Y);
            result.Add(snapped);
        }

        // B-0001: the end lies on the target box and stays there in whole units, and the bends in line with it keep its line,
        // so routes into one anchor share their last segment exactly. A coordinate tied to the anchor keeps the anchor's.
        var last = points.Count - 1;
        if (last >= 2)
        {
            var (tiedX, tiedY) = (true, true);
            var fromStartX = new bool[points.Count];
            var fromStartY = new bool[points.Count];
            for (var i = 1; i <= last; i++)
            {
                tiedX = fromStartX[i] = tiedX && Math.Abs(points[i].X - points[i - 1].X) < Eps;
                tiedY = fromStartY[i] = tiedY && Math.Abs(points[i].Y - points[i - 1].Y) < Eps;
            }

            var end = new Point(Math.Round(points[last].X, MidpointRounding.AwayFromZero), Math.Round(points[last].Y, MidpointRounding.AwayFromZero));
            result[last] = new Point(fromStartX[last] ? result[last].X : end.X, fromStartY[last] ? result[last].Y : end.Y);
            for (var i = last - 1; i >= 1; i--)
            {
                var (p, next) = (points[i], points[i + 1]);
                result[i] = new Point(
                    !fromStartX[i] && Math.Abs(p.X - next.X) < Eps ? result[i + 1].X : result[i].X,
                    !fromStartY[i] && Math.Abs(p.Y - next.Y) < Eps ? result[i + 1].Y : result[i].Y);
            }
        }

        return result;
    }
}
