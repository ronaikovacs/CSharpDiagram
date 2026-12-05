namespace T0003;

/// <summary>L/Z shapes between anchors; anchors from the dominant axis between box centres. Ignores obstacles.</summary>
public sealed class HeuristicRouter(double margin = 12) : IEdgeRouter
{
    public string Name => "heuristic";

    public Dictionary<string, List<P>> Route(Diagram d) => d.Edges.ToDictionary(e => e.Id, e => RouteEdge(d, e));

    List<P> RouteEdge(Diagram d, EdgeSpec e)
    {
        var (src, tgt) = (d[e.Source], d[e.Target]);
        var (fromSide, toSide) = DefaultSides(src, tgt);
        var pts = new List<P>();
        P s; Dir sd;
        if (e.From is { } f && e.Draw is { Length: > 0 } path)
        {
            pts.AddRange(Geo.ExpandDraw(src, f, path, out sd));
            s = pts[^1];
        }
        else
        {
            var a = e.From ?? new Anchor(fromSide);
            var p = src.Anchor(a.Side, a.Position);
            sd = Geo.Out(a.Side);
            s = p + Geo.Vec(sd) * margin;
            pts.AddRange([p, s]);
        }
        var to = e.To ?? new Anchor(toSide);
        var tp = tgt.Anchor(to.Side, to.Position);
        var td = Geo.Out(to.Side);
        var t = tp + Geo.Vec(td) * margin;
        if (Geo.Horizontal(sd) == Geo.Horizontal(td))
        {
            if (Geo.Horizontal(sd)) { var mx = (s.X + t.X) / 2; pts.AddRange([new(mx, s.Y), new(mx, t.Y)]); }
            else { var my = (s.Y + t.Y) / 2; pts.AddRange([new(s.X, my), new(t.X, my)]); }
        }
        else pts.Add(Geo.Horizontal(sd) ? new P(t.X, s.Y) : new P(s.X, t.Y));
        pts.AddRange([t, tp]);
        return Geo.Simplify(pts);
    }

    static (Side, Side) DefaultSides(Box a, Box b)
    {
        var (dx, dy) = (b.Center.X - a.Center.X, b.Center.Y - a.Center.Y);
        return Math.Abs(dy) >= Math.Abs(dx)
            ? (dy < 0 ? (Side.Top, Side.Bottom) : (Side.Bottom, Side.Top))
            : (dx < 0 ? (Side.Left, Side.Right) : (Side.Right, Side.Left));
    }
}
