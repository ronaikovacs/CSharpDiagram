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

    /// <summary>The side of <paramref name="box"/> nearest to <paramref name="p"/> and the position along it (0–1).</summary>
    public static (Side Side, double Position) Anchor(Rect box, Point p)
    {
        var distances = new (Side Side, double Distance)[]
        {
            (Side.Top, Math.Abs(p.Y - box.Y)),
            (Side.Bottom, Math.Abs(p.Y - (box.Y + box.Height))),
            (Side.Left, Math.Abs(p.X - box.X)),
            (Side.Right, Math.Abs(p.X - (box.X + box.Width))),
        };
        var side = distances.OrderBy(d => d.Distance).First().Side;
        var position = side is Side.Top or Side.Bottom ? (p.X - box.X) / box.Width : (p.Y - box.Y) / box.Height;
        return (side, Math.Round(Math.Clamp(position, 0, 1), 3));
    }

    /// <summary>The path numbers of <paramref name="points"/> leaving <paramref name="side"/>, in canonical form (without the tail rule).</summary>
    /// <param name="points">The drawn polyline; the first point is the anchor.</param>
    /// <param name="side">The <c>From</c> side.</param>
    /// <param name="settings">Jog threshold, minimum stub and grid.</param>
    public static List<int> Path(IReadOnlyList<Point> points, Side side, EditSettings settings)
    {
        var snapped = Snap(points, settings.Grid);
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

    /// <summary>Whole units; with a grid, every bend after the anchor snaps to grid points.</summary>
    private static List<Point> Snap(IReadOnlyList<Point> points, double? grid)
    {
        var result = new List<Point> { points[0] };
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

        return result;
    }
}
