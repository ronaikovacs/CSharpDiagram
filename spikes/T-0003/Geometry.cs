namespace T0003;

public enum Side { Top, Right, Bottom, Left }
public enum Dir { Up, Right, Down, Left }
public enum EdgeKind { Generalization, Realization, Association, Aggregation, Composition, Dependency }

public readonly record struct P(double X, double Y)
{
    public static P operator +(P a, P b) => new(a.X + b.X, a.Y + b.Y);
    public static P operator *(P a, double k) => new(a.X * k, a.Y * k);
}

public sealed record Box(string Id, double X, double Y, double W, double H)
{
    public double Right => X + W;
    public double Bottom => Y + H;
    public P Center => new(X + W / 2, Y + H / 2);
    public Box Inflate(double m) => this with { X = X - m, Y = Y - m, W = W + 2 * m, H = H + 2 * m };
    public bool StrictlyContains(P p) => p.X > X + 1e-6 && p.X < Right - 1e-6 && p.Y > Y + 1e-6 && p.Y < Bottom - 1e-6;

    public P Anchor(Side s, double pos) => s switch
    {
        Side.Top => new(X + W * pos, Y),
        Side.Bottom => new(X + W * pos, Bottom),
        Side.Left => new(X, Y + H * pos),
        _ => new(Right, Y + H * pos),
    };

    /// <summary>True if the open segment a-b (axis-parallel) passes through the interior.</summary>
    public bool SegmentHitsInterior(P a, P b)
    {
        const double e = 1e-6;
        if (Math.Abs(a.Y - b.Y) < e)
        {
            var (x1, x2) = (Math.Min(a.X, b.X), Math.Max(a.X, b.X));
            return a.Y > Y + e && a.Y < Bottom - e && x1 < Right - e && x2 > X + e;
        }
        var (y1, y2) = (Math.Min(a.Y, b.Y), Math.Max(a.Y, b.Y));
        return a.X > X + e && a.X < Right - e && y1 < Bottom - e && y2 > Y + e;
    }
}

public sealed record Anchor(Side Side, double Position = 0.5);

public sealed record EdgeSpec(string Id, EdgeKind Kind, string Source, string Target,
    Anchor? From = null, Anchor? To = null, int[]? Draw = null);

public static class Geo
{
    public static Dir Out(Side s) => s switch { Side.Top => Dir.Up, Side.Right => Dir.Right, Side.Bottom => Dir.Down, _ => Dir.Left };
    public static Side SideOf(Dir d) => d switch { Dir.Up => Side.Top, Dir.Right => Side.Right, Dir.Down => Side.Bottom, _ => Side.Left };
    public static P Vec(Dir d) => d switch { Dir.Up => new(0, -1), Dir.Right => new(1, 0), Dir.Down => new(0, 1), _ => new(-1, 0) };
    public static bool Horizontal(Dir d) => d is Dir.Left or Dir.Right;
    public static Dir Opposite(Dir d) => (Dir)(((int)d + 2) % 4);

    /// <summary>Expands From + Draw (csd-syntax 4.7) into absolute points, starting at the anchor.</summary>
    public static List<P> ExpandDraw(Box source, Anchor from, int[] path, out Dir lastDir)
    {
        var p = source.Anchor(from.Side, from.Position);
        var pts = new List<P> { p };
        var d = Out(from.Side);
        p += Vec(d) * path[0];
        pts.Add(p);
        var horizontal = Horizontal(d);
        lastDir = d;
        foreach (var n in path.Skip(1))
        {
            horizontal = !horizontal;
            d = horizontal ? (n >= 0 ? Dir.Right : Dir.Left) : (n >= 0 ? Dir.Down : Dir.Up);
            p += Vec(d) * Math.Abs(n);
            pts.Add(p);
            lastDir = d;
        }
        return pts;
    }

    public static List<P> Simplify(List<P> pts)
    {
        var r = new List<P>();
        foreach (var p in pts)
        {
            if (r.Count > 0 && Near(r[^1], p)) continue;
            if (r.Count >= 2 && Collinear(r[^2], r[^1], p)) r[^1] = p; else r.Add(p);
        }
        return r;
    }

    static bool Near(P a, P b) => Math.Abs(a.X - b.X) < 1e-6 && Math.Abs(a.Y - b.Y) < 1e-6;
    static bool Collinear(P a, P b, P c) =>
        (Math.Abs(a.X - b.X) < 1e-6 && Math.Abs(b.X - c.X) < 1e-6) || (Math.Abs(a.Y - b.Y) < 1e-6 && Math.Abs(b.Y - c.Y) < 1e-6);
}

public sealed record Diagram(string Name, List<Box> Boxes, List<EdgeSpec> Edges)
{
    public Box this[string id] => Boxes.First(b => b.Id == id);
}

public interface IEdgeRouter
{
    string Name { get; }
    /// <summary>Routes all edges; returns the absolute polyline per edge id.</summary>
    Dictionary<string, List<P>> Route(Diagram d);
}
