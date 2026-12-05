using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Routing;
using Microsoft.Msagl.Routing.Rectilinear;
using MPoint = Microsoft.Msagl.Core.Geometry.Point;

namespace T0003;

/// <summary>MSAGL RectilinearEdgeRouter (MIT). Y is flipped (MSAGL is y-up).</summary>
public sealed class MsaglRouter(double padding = 12) : IEdgeRouter
{
    public string Name => "msagl";

    static MPoint M(P p) => new(p.X, -p.Y);
    static P Q(MPoint p) => new(p.X, -p.Y);

    public Dictionary<string, List<P>> Route(Diagram d)
    {
        var shapes = d.Boxes.ToDictionary(b => b.Id, b => new Shape(CurveFactory.CreateRectangle(b.W, b.H, M(b.Center))) { UserData = b.Id });
        var router = new RectilinearEdgeRouter(shapes.Values, padding, cornerFitRadius: 0, useSparseVisibilityGraph: false);
        var geoms = new Dictionary<string, (EdgeGeometry G, List<P> Prefix)>();
        foreach (var e in d.Edges)
        {
            var (src, tgt) = (d[e.Source], d[e.Target]);
            var prefix = new List<P>();
            Port sp;
            if (e.From is { } f && e.Draw is { Length: > 0 } path)
            {
                prefix = Geo.ExpandDraw(src, f, path, out _);
                // A free point (not on an obstacle) as source port: the end of the Draw path.
                sp = new FloatingPort(null, M(prefix[^1]));
                prefix.RemoveAt(prefix.Count - 1);
            }
            else if (e.From is { } f2) sp = new FloatingPort(shapes[e.Source].BoundaryCurve, M(src.Anchor(f2.Side, f2.Position)));
            else sp = new RelativeFloatingPort(() => shapes[e.Source].BoundaryCurve, () => M(src.Center));
            Port tp = e.To is { } t
                ? new FloatingPort(shapes[e.Target].BoundaryCurve, M(tgt.Anchor(t.Side, t.Position)))
                : new RelativeFloatingPort(() => shapes[e.Target].BoundaryCurve, () => M(tgt.Center));
            if (sp is not FloatingPort { Curve: null }) shapes[e.Source].Ports.Insert(sp);
            shapes[e.Target].Ports.Insert(tp);
            var g = new EdgeGeometry { SourcePort = sp, TargetPort = tp };
            router.AddEdgeGeometryToRoute(g);
            geoms[e.Id] = (g, prefix);
        }
        router.Run();
        return geoms.ToDictionary(kv => kv.Key, kv =>
        {
            var pts = new List<P>(kv.Value.Prefix);
            pts.AddRange(Points(kv.Value.G.Curve));
            return Geo.Simplify(pts);
        });
    }

    static IEnumerable<P> Points(ICurve? c)
    {
        switch (c)
        {
            case null: yield break;
            case Curve cv:
                yield return Q(cv.Start);
                foreach (var s in cv.Segments) yield return Q(s.End);
                break;
            case Polyline pl:
                foreach (var p in pl) yield return Q(p);
                break;
            default:
                yield return Q(c.Start); yield return Q(c.End);
                break;
        }
    }
}
