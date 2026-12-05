namespace T0003;

/// <summary>
/// Orthogonal visibility grid + A* over (node, direction) with a bend penalty.
/// Grid lines: inflated box edges, start/goal coordinates, and the middle of every gap between them (channels).
/// Missing anchors: all four side midpoints are start/goal candidates in the same A* run (multi-source, multi-target).
/// </summary>
public sealed class AStarRouter(double margin = 12, double bendPenalty = 30, bool sharedGrid = false, bool preferHierarchySides = false, bool spreadAnchors = false, double window = 0, string name = "astar") : IEdgeRouter
{
    public string Name => name;
    public int NodesLastRun { get; private set; }
    bool windowFailed;
    double[] _dist = []; int[] _prev = [], _startOf = [], _gen = []; int _generation;

    public Dictionary<string, List<P>> Route(Diagram d)
    {
        var result = RouteAll(d);
        if (!spreadAnchors) return result;
        // Pass 2: edges that meet the same side of a box with a free (router-chosen) anchor are spread along that side,
        // ordered by where their other end is; hierarchy edges into a base type keep sharing the middle (tree style).
        var fixedEdges = new List<EdgeSpec>();
        var ends = new List<(EdgeSpec E, bool IsTo, string Box, Side Side, double Other)>();
        foreach (var e in d.Edges)
        {
            var pts = result[e.Id];
            if (e.From is null) ends.Add((e, false, e.Source, SideAt(d[e.Source], pts[0]), Along(SideAt(d[e.Source], pts[0]), pts[1])));
            if (e.To is null && !(Hier(e) && preferHierarchySides)) ends.Add((e, true, e.Target, SideAt(d[e.Target], pts[^1]), Along(SideAt(d[e.Target], pts[^1]), pts[^2])));
        }
        var anchors = new Dictionary<(string, bool), Anchor>();
        foreach (var grp in ends.GroupBy(x => (x.Box, x.Side)).Where(g => g.Count() > 1))
        {
            var list = grp.OrderBy(x => x.Other).ThenBy(x => x.E.Id, StringComparer.Ordinal).ToList();
            for (var k = 0; k < list.Count; k++) anchors[(list[k].E.Id, list[k].IsTo)] = new Anchor(grp.Key.Side, Math.Round((k + 1.0) / (list.Count + 1), 3));
        }
        if (anchors.Count == 0) return result;
        var d2 = d with
        {
            Edges = d.Edges.Select(e => e with
            {
                From = anchors.TryGetValue((e.Id, false), out var f) ? f : e.From,
                To = anchors.TryGetValue((e.Id, true), out var t) ? t : e.To,
            }).ToList(),
        };
        return RouteAll(d2);
    }

    static bool Hier(EdgeSpec e) => e.Kind is EdgeKind.Generalization or EdgeKind.Realization;

    static Side SideAt(Box b, P p) =>
        Math.Abs(p.Y - b.Y) < 1e-6 ? Side.Top : Math.Abs(p.Y - b.Bottom) < 1e-6 ? Side.Bottom : Math.Abs(p.X - b.X) < 1e-6 ? Side.Left : Side.Right;

    static double Along(Side s, P next) => s is Side.Top or Side.Bottom ? next.X : next.Y;

    Dictionary<string, List<P>> RouteAll(Diagram d)
    {
        var result = new Dictionary<string, List<P>>();
        Grid? shared = null;
        if (sharedGrid)
        {
            var terms = d.Edges.SelectMany(e => Terminals(d, e).Starts.Select(s => s.Stub).Concat(Terminals(d, e).Goals.Select(g => g.T.Stub))).ToList();
            shared = new Grid(d.Boxes.Select(b => b.Inflate(margin)).ToList(), terms);
        }
        foreach (var e in d.Edges) result[e.Id] = RouteEdge(d, e, shared);
        return result;
    }

    record struct Terminal(P Stub, Dir Dir, List<P> Prefix, double Penalty);   // start: leave Stub in Dir; goal: arrive at Stub moving in Dir

    (List<Terminal> Starts, List<(Terminal T, P Anchor, double Penalty)> Goals) Terminals(Diagram d, EdgeSpec e)
    {
        var src = d[e.Source];
        var tgt = d[e.Target];
        var hier = preferHierarchySides && Hier(e);
        var starts = new List<Terminal>();
        if (e.From is { } f && e.Draw is { Length: > 0 } path)
        {
            var pre = Geo.ExpandDraw(src, f, path, out var last);
            starts.Add(new(pre[^1], last, pre.Take(pre.Count - 1).ToList(), 0));
        }
        else
        {
            foreach (var a in e.From is { } f2 ? [f2] : AllSides())
            {
                var p = src.Anchor(a.Side, a.Position);
                var pen = hier && e.From is null && a.Side != Side.Top ? 5 * bendPenalty : 0;
                starts.Add(new(p + Geo.Vec(Geo.Out(a.Side)) * margin, Geo.Out(a.Side), [p], pen));
            }
        }
        var goals = new List<(Terminal T, P Anchor, double Penalty)>();
        foreach (var a in e.To is { } t ? [t] : AllSides())
        {
            var p = tgt.Anchor(a.Side, a.Position);
            var pen = hier && e.To is null && a.Side != Side.Bottom ? 5 * bendPenalty : 0;
            goals.Add((new(p + Geo.Vec(Geo.Out(a.Side)) * margin, Geo.Opposite(Geo.Out(a.Side)), [], 0), p, pen));
        }
        return (starts, goals);
    }

    /// <summary>The visibility grid: built once per render (shared) or per edge.</summary>
    sealed class Grid
    {
        public readonly double[] Xs, Ys;
        public readonly int W, H;
        public readonly bool[] CanRight, CanDown;
        readonly Dictionary<double, int> _xi, _yi;

        public Grid(List<Box> obstacles, IEnumerable<P> terminals)
        {
            var tl = terminals.ToList();
            Xs = Coords(obstacles.SelectMany(o => new[] { o.X, o.Right }).Concat(tl.Select(p => p.X)));
            Ys = Coords(obstacles.SelectMany(o => new[] { o.Y, o.Bottom }).Concat(tl.Select(p => p.Y)));
            (W, H) = (Xs.Length, Ys.Length);
            _xi = Xs.Select((v, i) => (v, i)).ToDictionary(t => t.v, t => t.i);
            _yi = Ys.Select((v, i) => (v, i)).ToDictionary(t => t.v, t => t.i);
            CanRight = new bool[W * H];
            CanDown = new bool[W * H];
            // Row sweep: for each row, mark the x-intervals blocked by obstacles whose interior contains the row; same for columns.
            for (var j = 0; j < H; j++)
            {
                var blocked = new bool[W];          // node i strictly inside an obstacle
                var segBlocked = new bool[W];       // segment i..i+1 inside an obstacle
                foreach (var o in obstacles)
                {
                    if (!(Ys[j] > o.Y + 1e-6 && Ys[j] < o.Bottom - 1e-6)) continue;
                    var a = Lower(Xs, o.X); var b = Lower(Xs, o.Right);
                    for (var i = a; i < b; i++) segBlocked[i] = true;
                    for (var i = a + 1; i < b; i++) blocked[i] = true;
                }
                for (var i = 0; i + 1 < W; i++) CanRight[j * W + i] = !segBlocked[i] && !blocked[i] && !blocked[i + 1];
            }
            for (var i = 0; i < W; i++)
            {
                var blocked = new bool[H];
                var segBlocked = new bool[H];
                foreach (var o in obstacles)
                {
                    if (!(Xs[i] > o.X + 1e-6 && Xs[i] < o.Right - 1e-6)) continue;
                    var a = Lower(Ys, o.Y); var b = Lower(Ys, o.Bottom);
                    for (var j = a; j < b; j++) segBlocked[j] = true;
                    for (var j = a + 1; j < b; j++) blocked[j] = true;
                }
                for (var j = 0; j + 1 < H; j++) CanDown[j * W + i] = !segBlocked[j] && !blocked[j] && !blocked[j + 1];
            }
        }

        /// <summary>Index of the first coordinate ≥ v.</summary>
        static int Lower(double[] a, double v) { var i = Array.BinarySearch(a, Snap(v)); return i >= 0 ? i : ~i; }

        public int Find(P p) => _yi[Snap(p.Y)] * W + _xi[Snap(p.X)];
    }

    public List<P> RouteEdge(Diagram d, EdgeSpec e) => RouteEdge(d, e, null);

    List<P> RouteEdge(Diagram d, EdgeSpec e, Grid? shared)
    {
        var (starts, goals) = Terminals(d, e);
        var grid = shared;
        if (grid is null || starts.Any(s => d.Boxes.Any(b => b.Inflate(margin).StrictlyContains(s.Stub))))
        {
            var obstacles = d.Boxes.Select(b => b.Inflate(margin))
                .Where(o => !starts.Any(s => o.StrictlyContains(s.Stub)) && !goals.Any(g => o.StrictlyContains(g.T.Stub)))
                .ToList();
            var terms = starts.Select(s => s.Stub).Concat(goals.Select(g => g.T.Stub)).ToList();
            if (window > 0 && !windowFailed)
            {
                // Only obstacles near the bounding box of the edge's ends; the window border becomes a grid line to go around on.
                var (x0, x1) = (terms.Min(p => p.X) - window, terms.Max(p => p.X) + window);
                var (y0, y1) = (terms.Min(p => p.Y) - window, terms.Max(p => p.Y) + window);
                obstacles = obstacles.Where(o => o.Right > x0 && o.X < x1 && o.Bottom > y0 && o.Y < y1).ToList();
                var bx0 = Math.Min(x0, obstacles.Select(o => o.X).DefaultIfEmpty(x0).Min()) - margin;
                var bx1 = Math.Max(x1, obstacles.Select(o => o.Right).DefaultIfEmpty(x1).Max()) + margin;
                var by0 = Math.Min(y0, obstacles.Select(o => o.Y).DefaultIfEmpty(y0).Min()) - margin;
                var by1 = Math.Max(y1, obstacles.Select(o => o.Bottom).DefaultIfEmpty(y1).Max()) + margin;
                terms.Add(new P(bx0, by0)); terms.Add(new P(bx1, by1));
            }
            grid = new Grid(obstacles, terms);
        }
        var (xs, ys, W, H) = (grid.Xs, grid.Ys, grid.W, grid.H);
        NodesLastRun = W * H;
        int Idx(int i, int j) => j * W + i;
        var canRight = grid.CanRight;
        var canDown = grid.CanDown;
        int Find(P p) => grid.Find(p);
        var goalAt = new Dictionary<int, List<int>>();
        for (var g = 0; g < goals.Count; g++)
        {
            var n = Find(goals[g].T.Stub);
            if (!goalAt.TryGetValue(n, out var l)) goalAt[n] = l = [];
            l.Add(g);
        }

        var gxs = goals.Select(g => g.T.Stub.X).ToArray();
        var gys = goals.Select(g => g.T.Stub.Y).ToArray();
        double Hx(int n)
        {
            var (x, y) = (xs[n % W], ys[n / W]);
            var h = double.PositiveInfinity;
            for (var k = 0; k < gxs.Length; k++) h = Math.Min(h, Math.Abs(gxs[k] - x) + Math.Abs(gys[k] - y));
            return h;
        }

        // Search arrays are reused between edges; a generation stamp marks the entries valid for this search.
        if (_dist.Length < W * H * 4) { _dist = new double[W * H * 4]; _prev = new int[W * H * 4]; _startOf = new int[W * H * 4]; _gen = new int[W * H * 4]; }
        var (dist0, prev0, startOf, gen) = (_dist, _prev, _startOf, _gen);
        var g0 = ++_generation;
        double Dist(int st) => gen[st] == g0 ? dist0[st] : double.PositiveInfinity;
        void Set(int st, double v, int p) { gen[st] = g0; dist0[st] = v; prev0[st] = p; }
        var pq = new PriorityQueue<int, (double, long)>();
        long seq = 0;
        for (var s = 0; s < starts.Count; s++)
        {
            var st = Find(starts[s].Stub) * 4 + (int)starts[s].Dir;
            if (starts[s].Penalty >= Dist(st)) continue;
            Set(st, starts[s].Penalty, -1); startOf[st] = s;
            pq.Enqueue(st, (starts[s].Penalty + Hx(st / 4), seq++));
        }

        double best = double.PositiveInfinity; int bestState = -1, bestGoal = -1;
        while (pq.TryDequeue(out var state, out var pri))
        {
            if (pri.Item1 >= best) break;
            var n = state / 4; var dir = (Dir)(state % 4);
            var c = Dist(state);
            if (pri.Item1 > c + Hx(state / 4) + 1e-9) continue;   // stale queue entry
            if (goalAt.TryGetValue(n, out var gl))
                foreach (var g in gl)
                {
                    var need = goals[g].T.Dir;
                    if (dir == Geo.Opposite(need)) continue;
                    var total = c + (dir == need ? 0 : bendPenalty) + goals[g].Penalty;
                    if (total < best) { best = total; bestState = state; bestGoal = g; }
                }
            var (i, j) = (n % W, n / W);
            foreach (var nd in new[] { Dir.Up, Dir.Right, Dir.Down, Dir.Left })
            {
                if (nd == Geo.Opposite(dir)) continue;
                int m; double len;
                switch (nd)
                {
                    case Dir.Right when i + 1 < W && canRight[n]: m = Idx(i + 1, j); len = xs[i + 1] - xs[i]; break;
                    case Dir.Left when i > 0 && canRight[Idx(i - 1, j)]: m = Idx(i - 1, j); len = xs[i] - xs[i - 1]; break;
                    case Dir.Down when j + 1 < H && canDown[n]: m = Idx(i, j + 1); len = ys[j + 1] - ys[j]; break;
                    case Dir.Up when j > 0 && canDown[Idx(i, j - 1)]: m = Idx(i, j - 1); len = ys[j] - ys[j - 1]; break;
                    default: continue;
                }
                var ns = m * 4 + (int)nd;
                var nc = c + len + (nd == dir ? 0 : bendPenalty);
                if (nc < Dist(ns) - 1e-9)
                {
                    Set(ns, nc, state); startOf[ns] = startOf[state];
                    pq.Enqueue(ns, (nc + Hx(m), seq++));
                }
            }
        }

        if (bestState < 0 && window > 0 && !windowFailed && shared is null)
        {
            windowFailed = true;
            try { return RouteEdge(d, e, null); } finally { windowFailed = false; }
        }
        if (bestState < 0) return Fallback(starts[0], goals[0]);   // no path (e.g. boxes overlap): straight-ish line
        var rev = new List<P>();
        for (var s = bestState; s >= 0; s = prev0[s]) rev.Add(new P(xs[s / 4 % W], ys[s / 4 / W]));
        rev.Reverse();
        var start = starts[startOf[bestState]];
        var pts = new List<P>(start.Prefix);
        pts.AddRange(rev);
        pts.Add(goals[bestGoal].Anchor);
        return Geo.Simplify(pts);
    }

    static List<P> Fallback(Terminal s, (Terminal T, P Anchor, double Penalty) g) =>
        Geo.Simplify([.. s.Prefix, s.Stub, new P(s.Stub.X, g.T.Stub.Y), g.T.Stub, g.Anchor]);

    static IEnumerable<Anchor> AllSides() => [new(Side.Top), new(Side.Right), new(Side.Bottom), new(Side.Left)];

    static double Snap(double v) => Math.Round(v, 3);

    static double[] Coords(IEnumerable<double> raw)
    {
        var s = raw.Select(Snap).Distinct().OrderBy(v => v).ToList();
        var withMid = new List<double>(s);
        for (var k = 0; k + 1 < s.Count; k++) withMid.Add(Snap((s[k] + s[k + 1]) / 2));
        return withMid.Distinct().OrderBy(v => v).ToArray();
    }
}
