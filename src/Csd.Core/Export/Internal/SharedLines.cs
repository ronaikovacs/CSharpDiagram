using Csd.Core.Contracts;

namespace Csd.Core.Export.Internal;

/// <summary>
/// T-0105: lines that run along the same path draw the shared part once, so overlapping dashed lines stay clearly dashed.
/// The canvas does the same (<c>packages/canvas/src/sharedLines.ts</c>); keep both in step.
/// </summary>
internal static class SharedLines
{
    private const double Eps = 1e-6;

    /// <summary>Leftover pieces shorter than this are not drawn.</summary>
    private const double MinPiece = 1e-3;

    /// <summary>For each line, in order, the parts of its route no earlier line of the same style covers, as polylines.</summary>
    public static List<List<Point>>[] VisibleParts(IReadOnlyList<(IReadOnlyList<Point> Points, bool Dashed)> lines)
    {
        var taken = new Dictionary<(bool Dashed, bool Horizontal, double At), List<(double Lo, double Hi)>>();
        var result = new List<List<Point>>[lines.Count];
        for (var l = 0; l < lines.Count; l++)
        {
            var (points, dashed) = lines[l];
            var pieces = new List<List<Point>>();
            List<Point>? current = null;
            var own = new List<((bool, bool, double) Key, double Lo, double Hi)>();
            for (var i = 0; i + 1 < points.Count; i++)
            {
                var (a, b) = (points[i], points[i + 1]);
                bool horizontal;
                if (Math.Abs(a.Y - b.Y) < Eps)
                {
                    horizontal = true;
                }
                else if (Math.Abs(a.X - b.X) < Eps)
                {
                    horizontal = false;
                }
                else
                {
                    current = Extend(current, a, b, pieces);
                    continue;
                }

                var (from, to) = horizontal ? (a.X, b.X) : (a.Y, b.Y);
                if (Math.Abs(to - from) < Eps)
                {
                    continue;
                }

                // Exact coordinates: the engine writes whole diagram units, so lines on one path have equal coordinates.
                var key = (dashed, horizontal, horizontal ? a.Y : a.X);
                var (lo, hi) = (Math.Min(from, to), Math.Max(from, to));
                own.Add((key, lo, hi));
                var free = Subtract(lo, hi, taken.GetValueOrDefault(key) ?? []);
                if (from > to)
                {
                    free = [.. free.Select(f => (f.Hi, f.Lo)).Reverse()];
                }

                if (free.Count == 0)
                {
                    Close(ref current, pieces);
                    continue;
                }

                foreach (var (s, e) in free)
                {
                    var ps = s == from ? a : horizontal ? new Point(s, a.Y) : new Point(a.X, s);
                    var pe = e == to ? b : horizontal ? new Point(e, a.Y) : new Point(a.X, e);
                    current = Extend(current, ps, pe, pieces);
                }
            }

            Close(ref current, pieces);
            foreach (var (key, lo, hi) in own)
            {
                if (!taken.TryGetValue(key, out var list))
                {
                    taken[key] = list = [];
                }

                list.Add((lo, hi));
            }

            result[l] = pieces;
        }

        return result;
    }

    /// <summary>True if <paramref name="parts"/> is exactly the line's own route (nothing was shared).</summary>
    public static bool IsWhole(IReadOnlyList<Point> points, List<List<Point>> parts)
    {
        if (parts.Count != 1)
        {
            return false;
        }

        // Same tolerance as VisibleParts, which skips segments shorter than Eps.
        var route = new List<Point>();
        foreach (var p in points)
        {
            if (route.Count == 0 || Math.Abs(p.X - route[^1].X) >= Eps || Math.Abs(p.Y - route[^1].Y) >= Eps)
            {
                route.Add(p);
            }
        }

        var part = parts[0];
        return part.Count == route.Count && part.Zip(route).All(z => Math.Abs(z.First.X - z.Second.X) < Eps && Math.Abs(z.First.Y - z.Second.Y) < Eps);
    }

    /// <summary>The first segment of the route with a length (the last one when <paramref name="atEnd"/>), so an end marker keeps its direction.</summary>
    public static Point[]? EndSegment(IReadOnlyList<Point> points, bool atEnd)
    {
        var ordered = atEnd ? points.Reverse().ToList() : points.ToList();
        if (ordered.Count == 0)
        {
            return null;
        }

        var first = ordered[0];
        var next = ordered.FirstOrDefault(p => Math.Abs(p.X - first.X) >= Eps || Math.Abs(p.Y - first.Y) >= Eps);
        return next is null ? null : atEnd ? [next, first] : [first, next];
    }

    private static List<Point> Extend(List<Point>? current, Point a, Point b, List<List<Point>> pieces)
    {
        if (current is { Count: > 0 } && Math.Abs(current[^1].X - a.X) < Eps && Math.Abs(current[^1].Y - a.Y) < Eps)
        {
            current.Add(b);
            return current;
        }

        Close(ref current, pieces);
        return [a, b];
    }

    private static void Close(ref List<Point>? current, List<List<Point>> pieces)
    {
        if (current is not null)
        {
            pieces.Add(current);
            current = null;
        }
    }

    private static List<(double Lo, double Hi)> Subtract(double lo, double hi, List<(double Lo, double Hi)> taken)
    {
        var free = new List<(double Lo, double Hi)>();
        var at = lo;
        foreach (var (s, e) in taken.Where(t => t.Hi > lo + Eps && t.Lo < hi - Eps).OrderBy(t => t.Lo))
        {
            if (s > at + MinPiece)
            {
                free.Add((at, s));
            }

            at = Math.Max(at, e);
        }

        if (hi > at + MinPiece)
        {
            free.Add((at, hi));
        }

        return free;
    }
}
