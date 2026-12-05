namespace T0003;

public sealed record RouteMetrics(double Length, int Bends, int EdgesThroughBoxes, int Crossings, double OverlapLength, double Ms)
{
    public override string ToString() =>
        $"length {Length,7:0}  bends {Bends,3}  edges through boxes {EdgesThroughBoxes,2}  crossings {Crossings,3}  overlap {OverlapLength,5:0}  time {Ms,8:0.0} ms";
}

public static class Metrics
{
    public static RouteMetrics Measure(Diagram d, Dictionary<string, List<P>> routes, double ms)
    {
        double length = 0; int bends = 0, through = 0, crossings = 0; double overlap = 0;
        var segs = new List<(string Edge, P A, P B)>();
        foreach (var (id, pts) in routes)
        {
            for (var i = 0; i + 1 < pts.Count; i++)
            {
                length += Math.Abs(pts[i + 1].X - pts[i].X) + Math.Abs(pts[i + 1].Y - pts[i].Y);
                segs.Add((id, pts[i], pts[i + 1]));
            }
            bends += Math.Max(0, pts.Count - 2);
            var inner = d.Boxes.Select(b => b.Inflate(-1));
            if (Enumerable.Range(0, pts.Count - 1).Any(i => inner.Any(b => b.SegmentHitsInterior(pts[i], pts[i + 1])))) through++;
        }
        for (var i = 0; i < segs.Count; i++)
        for (var j = i + 1; j < segs.Count; j++)
        {
            if (segs[i].Edge == segs[j].Edge) continue;
            var (a, b, c, e) = (segs[i].A, segs[i].B, segs[j].A, segs[j].B);
            var hi = Math.Abs(a.Y - b.Y) < 1e-6; var hj = Math.Abs(c.Y - e.Y) < 1e-6;
            if (hi != hj)
            {
                var (h1, h2, v1, v2) = hi ? (a, b, c, e) : (c, e, a, b);
                var x = v1.X; var y = h1.Y;
                if (x > Math.Min(h1.X, h2.X) + 1e-6 && x < Math.Max(h1.X, h2.X) - 1e-6 && y > Math.Min(v1.Y, v2.Y) + 1e-6 && y < Math.Max(v1.Y, v2.Y) - 1e-6) crossings++;
            }
            else if (hi && Math.Abs(a.Y - c.Y) < 1e-6) overlap += Math.Max(0, Math.Min(Math.Max(a.X, b.X), Math.Max(c.X, e.X)) - Math.Max(Math.Min(a.X, b.X), Math.Min(c.X, e.X)));
            else if (!hi && Math.Abs(a.X - c.X) < 1e-6) overlap += Math.Max(0, Math.Min(Math.Max(a.Y, b.Y), Math.Max(c.Y, e.Y)) - Math.Max(Math.Min(a.Y, b.Y), Math.Min(c.Y, e.Y)));
        }
        return new(length, bends, through, crossings, overlap, ms);
    }
}
