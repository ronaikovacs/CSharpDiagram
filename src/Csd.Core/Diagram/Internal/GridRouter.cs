using Csd.Core.Contracts;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// Orthogonal router from spike T-0003 ("grid A*+"): an orthogonal visibility grid around the inflated boxes and notes
/// (channel middles included) and A* over (node, direction) with cost = length + bend penalty + overlap with earlier edges.
/// Free anchors: all four side middles are start or goal candidates in one search; a second pass spreads free anchors that
/// share a side. <c>From</c> + <c>Draw</c> are expanded first (csd-syntax 4.7) and the search continues from the path's end.
/// </summary>
internal sealed class GridRouter : IEdgeRouter
{
    private const double Margin = 12;
    internal const double NoteMargin = 4;
    private const double BendPenalty = 30;
    private const double HierarchyPenalty = 5 * BendPenalty;
    private const double OverlapPenalty = 1;
    private const double Window = 200;
    private const double Eps = 1e-6;

    public IReadOnlyList<Route> Route(IReadOnlyList<Box> boxes, IReadOnlyList<Rect> obstacles, IReadOnlyList<DerivedEdge> edges)
    {
        var byId = boxes.ToDictionary(b => b.Id, b => b.Bounds, StringComparer.Ordinal);
        var all = boxes.Select(b => new Obstacle(b.Bounds, Inflate(b.Bounds, Margin), true))
            .Concat(obstacles.Select(r => new Obstacle(r, Inflate(r, NoteMargin), false)))
            .ToList();
        var requests = edges.Select(e => Request.Of(e, byId[e.Source], byId[e.Target])).ToList();

        var paths = RouteAll(requests, all);
        var spread = Spread(requests, paths, boxes.Where(b => b.Template is not null).ToDictionary(b => b.Id, b => (b.Template!.Bounds.X - NoteMargin - b.Bounds.X) / b.Bounds.Width, StringComparer.Ordinal));
        if (spread is not null)
        {
            paths = RouteAll(spread, all);
        }

        return [.. requests.Select((r, i) => Result(r, paths[i]))];
    }

    private static List<Path> RouteAll(List<Request> requests, List<Obstacle> obstacles)
    {
        var occupied = new Occupancy();
        var result = new List<Path>();
        foreach (var request in requests)
        {
            // Narrow window first, then the whole diagram, then without margins (gaps under 2 × margin), then a best-effort L.
            var path = RouteOne(request, obstacles, occupied, Window, tight: false)
                ?? RouteOne(request, obstacles, occupied, 0, tight: false)
                ?? RouteOne(request, obstacles, occupied, 0, tight: true)
                ?? Fallback(request, obstacles);
            occupied.Add(path.Points.Skip(path.Routed > 0 ? path.Routed - 1 : 0).ToList());
            result.Add(path);
        }

        return result;
    }

    /// <summary>
    /// Free ends meeting the same side of a box are spread along it at (k + 1) / (n + 1), ordered by where the route
    /// continues; tree-style hierarchy ends keep sharing the middle. On a side with qualifier boxes they keep clear of these and
    /// of the written ends (T-0168). Null when nothing changes.
    /// </summary>
    /// <param name="requests">The edges.</param>
    /// <param name="paths">Their first routes.</param>
    /// <param name="freeTop">For boxes with a template box: how far their top side is free of it (0 to 1).</param>
    private static List<Request>? Spread(List<Request> requests, List<Path> paths, Dictionary<string, double> freeTop)
    {
        var ends = new List<(int Edge, bool IsTo, string Box, Side Side, double Along, SideEnd End)>();
        for (var i = 0; i < requests.Count; i++)
        {
            var (r, pts) = (requests[i], paths[i].Points);
            if (pts.Count > 1)
            {
                var side = SideAt(r.Source, pts[0]);
                ends.Add((i, false, r.Edge.Source, side, Along(side, pts.Count > 2 ? pts[2] : pts[^1]), new SideEnd(r.Edge.QualifierExtent(side), r.FromPlaced ? r.From?.At : null)));
            }

            if (pts.Count > 1)
            {
                var side = SideAt(r.Target, pts[^1]);
                ends.Add((i, true, r.Edge.Target, side, Along(side, pts.Count > 2 ? pts[^3] : pts[0]), new SideEnd(0, r.To?.At ?? (r.Tree ? 0.5 : null))));
            }
        }

        var anchors = new Dictionary<(int, bool), End?>();
        var alone = new Dictionary<(int, bool), End?>();
        var qualified = requests.Where(r => r.Edge.QualifierSize is not null).Select(r => r.Edge.Source).ToHashSet(StringComparer.Ordinal);
        foreach (var group in ends.GroupBy(e => (e.Box, e.Side)))
        {
            var all = group.OrderBy(e => e.Along).ThenBy(e => requests[e.Edge].Edge.Id, StringComparer.Ordinal).ToList();
            var list = all.Where(e => e.End.At is null).ToList();
            if (all.Count == 1 && list.Count == 1 && qualified.Contains(group.Key.Box))
            {
                // Alone on its side: it stays there, or the next routing could put it onto a qualifier box on another side.
                alone[(list[0].Edge, list[0].IsTo)] = new End(group.Key.Side, 0.5);
            }

            if (list.Count == 0 || all.Count == 1)
            {
                continue;
            }

            var length = group.Key.Side == Side.Top ? Math.Min(1, freeTop.GetValueOrDefault(group.Key.Box, 1)) : 1;
            if (all.Any(e => e.End.Extent > 0))
            {
                var box = list[0].IsTo ? requests[list[0].Edge].Target : requests[list[0].Edge].Source;
                var side = group.Key.Side is Side.Top or Side.Bottom ? box.Width : box.Height;
                if (SideFit.Arrange([.. all.Select(e => e.End)], side, side * length) is { } places)
                {
                    for (var k = 0; k < all.Count; k++)
                    {
                        if (all[k].End.At is null)
                        {
                            anchors[(all[k].Edge, all[k].IsTo)] = new End(group.Key.Side, Math.Round(places[k] / side, 3));
                        }
                    }

                    continue;
                }
            }

            for (var k = 0; list.Count > 1 && k < list.Count; k++)
            {
                anchors[(list[k].Edge, list[k].IsTo)] = new End(group.Key.Side, Math.Round((k + 1.0) / (list.Count + 1) * length, 3));
            }
        }

        foreach (var (end, at) in anchors.Count == 0 ? [] : alone)
        {
            anchors[end] = at;
        }

        return anchors.Count == 0
            ? null
            : [.. requests.Select((r, i) => r with
            {
                From = anchors.GetValueOrDefault((i, false), r.From),
                To = anchors.GetValueOrDefault((i, true), r.To),
            })];
    }

    private static Route Result(Request original, Path path)
    {
        var pts = path.Points;
        var from = original.From is { } f && original.FromPlaced
            ? new Anchor(f.Side, f.At, original.FromFixed)
            : Free(original.Source, pts[0]);
        var to = original.To is { } t
            ? new Anchor(t.Side, t.At, original.ToFixed)
            : Free(original.Target, pts[^1]);
        return new Route(pts, path.Routed, from, to);

        static Anchor Free(Rect box, Point p)
        {
            var side = SideAt(box, p);
            var at = side is Side.Top or Side.Bottom ? (p.X - box.X) / box.Width : (p.Y - box.Y) / box.Height;
            return new Anchor(side, Math.Round(Math.Clamp(at, 0, 1), 3), false);
        }
    }

    // --- One edge ----------------------------------------------------------------------------

    private static Path? RouteOne(Request r, List<Obstacle> all, Occupancy occupied, double window, bool tight)
    {
        var (starts, goals) = Terminals(r, all);
        if (r.Draw is not null && Straight(starts[0], goals, all, r.Target, r.To is not null) is { } straight)
        {
            return straight;
        }

        var stubs = starts.Select(s => s.Stub).Concat(goals.Select(g => g.Stub)).ToList();

        // A box holding a stub (a Draw that ends inside it) is not an obstacle for this edge; a margin holding one shrinks.
        var obstacles = all
            .Where(o => !stubs.Any(p => Inside(o.Raw, p)))
            .Select(o => tight || stubs.Any(p => Inside(o.Inflated, p)) ? o.Raw : o.Inflated)
            .ToList();
        var terminals = new List<Point>(stubs);
        Rect? limit = null;
        if (window > 0)
        {
            // Obstacles are clipped to the window and overhang its frame, so the frame is only usable where it is free.
            var frame = new Rect(stubs.Min(p => p.X) - window, stubs.Min(p => p.Y) - window, 0, 0);
            frame = frame with { Width = stubs.Max(p => p.X) + window - frame.X, Height = stubs.Max(p => p.Y) + window - frame.Y };
            var clip = Inflate(frame, 1);
            obstacles = [.. obstacles.Select(o => Intersection(o, clip)).OfType<Rect>()];
            terminals.Add(new Point(frame.X, frame.Y));
            terminals.Add(new Point(frame.X + frame.Width, frame.Y + frame.Height));
            limit = frame;
        }

        var grid = new Grid(obstacles, terminals, limit);
        var found = new Search(grid, occupied).Run(starts, goals);
        if (found is null)
        {
            return null;
        }

        var (nodes, start, goal) = found.Value;
        return Assemble(starts[start], goals[goal], nodes, r.Draw is null ? 0 : starts[start].Prefix.Count);
    }

    /// <summary>
    /// A <c>Draw</c> path that already ends in front of a goal anchor and in line with it (within one unit, or anywhere on a
    /// fixed side when nearer than the stub, T-0066) goes straight in when nothing is in the way. Nearer than the stub, routing
    /// to the stub would turn back and form a hook; farther, a rounded anchor position would leave a tiny jog (T-0059). A tip
    /// just inside the box is cut back to the side (T-0065). The end keeps the path's line.
    /// </summary>
    private static Path? Straight(Terminal start, List<Terminal> goals, List<Obstacle> all, Rect target, bool fixedEnd)
    {
        var tip = start.Stub;
        foreach (var goal in goals.OrderBy(g => g.Penalty))
        {
            var a = goal.Anchor;
            var (along, across) = Opposite(goal.Dir) switch
            {
                Dir.Up => (a.Y - tip.Y, tip.X - a.X),
                Dir.Down => (tip.Y - a.Y, tip.X - a.X),
                Dir.Left => (a.X - tip.X, tip.Y - a.Y),
                _ => (tip.X - a.X, tip.Y - a.Y),
            };
            // A tip that ran through the side into the box (a rounded Draw, T-0065) is cut back to the side.
            var overshoot = along < -Eps && start.Dir == goal.Dir && Inside(target, tip)
                && Length(start.Prefix[^2], tip) > -along + Eps;
            // Nearer than the stub to a fixed end, the path keeps its line wherever it meets the side (T-0066), as a moved
            // box leaves it off the anchor; otherwise only within one unit, so a free end still finds its best side.
            if ((along < -Eps && !overshoot) || (Math.Abs(across) > 1 && (along >= Margin - Eps || !fixedEnd || start.Dir != goal.Dir)) || start.Dir == Opposite(goal.Dir))
            {
                continue;
            }

            // The end stays on the side; a tip already on the border ends there.
            var end = goal.Dir is Dir.Up or Dir.Down ? a with { X = tip.X } : a with { Y = tip.Y };
            var onSide = goal.Dir is Dir.Up or Dir.Down
                ? end.X >= target.X - Eps && end.X <= target.X + target.Width + Eps
                : end.Y >= target.Y - Eps && end.Y <= target.Y + target.Height + Eps;
            if (!onSide)
            {
                continue;
            }

            if (overshoot)
            {
                return new Path([.. start.Prefix.SkipLast(1), end], start.Prefix.Count);
            }

            if (along < Eps)
            {
                return new Path([.. start.Prefix], start.Prefix.Count);
            }

            if (along < Margin - Eps || !all.Any(o => HitsInterior(o.Raw, tip, end)))
            {
                return new Path([.. start.Prefix, end], start.Prefix.Count);
            }
        }

        return null;
    }

    /// <summary>No route exists (boxes overlap or enclose an end): the L-shape through the fewest boxes, then the shortest.</summary>
    private static Path Fallback(Request r, List<Obstacle> all)
    {
        var (starts, goals) = Terminals(r, all);
        var boxes = all.Where(o => o.IsBox).Select(o => o.Raw).ToList();
        var routed = r.Draw is null ? 0 : starts[0].Prefix.Count;
        return starts
            .SelectMany(s => goals.SelectMany(g => new[] { new Point(s.Stub.X, g.Stub.Y), new Point(g.Stub.X, s.Stub.Y) }
                .Select(corner => Assemble(s, g, [s.Stub, corner, g.Stub], routed))))
            .Select((path, order) => (path, order, Crossings: Crossings(path, boxes), Length: PathLength(path.Points)))
            .OrderBy(c => c.Crossings).ThenBy(c => c.Length).ThenBy(c => c.order)
            .First().path;

        static int Crossings(Path path, List<Rect> boxes)
        {
            var pts = path.Points.Skip(Math.Max(0, path.Routed - 1)).ToList();
            return boxes.Count(b => pts.Zip(pts.Skip(1)).Any(seg => HitsInterior(b, seg.First, seg.Second)));
        }
    }

    /// <summary>The written prefix stays as it is; the automatic part is simplified to its corners.</summary>
    private static Path Assemble(Terminal start, Terminal goal, List<Point> nodes, int routed)
    {
        var auto = Simplify([.. nodes, goal.Anchor]);
        if (routed > 0)
        {
            return new Path([.. start.Prefix, .. auto.Skip(1)], routed);
        }

        return new Path(Simplify([.. start.Prefix, .. auto]), 0);
    }

    /// <summary>Start and goal candidates; free candidates whose stub lies inside a box are dropped while others remain.</summary>
    private static (List<Terminal> Starts, List<Terminal> Goals) Terminals(Request r, List<Obstacle> all)
    {
        var (starts, goals) = Terminals(r);
        bool Clear(Terminal t) => !all.Any(o => o.IsBox && Inside(o.Raw, t.Stub));
        if (r.From is null && starts.Any(Clear))
        {
            starts = [.. starts.Where(Clear)];
        }

        if (r.To is null && goals.Any(Clear))
        {
            goals = [.. goals.Where(Clear)];
        }

        return (starts, goals);
    }

    private static (List<Terminal> Starts, List<Terminal> Goals) Terminals(Request r)
    {
        var starts = new List<Terminal>();
        if (r.Draw is { } draw && r.From is { } from)
        {
            var prefix = ExpandDraw(r.Source, from, draw, out var last);
            starts.Add(new Terminal(prefix[^1], last, prefix, prefix[^1], 0));
        }
        else
        {
            foreach (var end in r.From is { } f ? [f] : r.Edge.KeepFrom is { } side ? [new End(side, 0.5)] : AllSides)
            {
                var p = AnchorPoint(r.Source, end);
                var penalty = r.Tree && end.Side != Side.Top ? HierarchyPenalty : 0;
                starts.Add(new Terminal(Move(p, Out(end.Side), Margin), Out(end.Side), [p], p, penalty));
            }
        }

        var goals = new List<Terminal>();
        foreach (var end in r.To is { } t ? [t] : r.Edge.KeepTo is { } side ? [new End(side, 0.5)] : AllSides)
        {
            var p = AnchorPoint(r.Target, end);
            var penalty = r.Tree && end.Side != Side.Bottom ? HierarchyPenalty : 0;
            goals.Add(new Terminal(Move(p, Out(end.Side), Margin), Opposite(Out(end.Side)), [], p, penalty));
        }

        return (starts, goals);
    }

    // --- Search ------------------------------------------------------------------------------

    /// <summary>A* over (grid node, direction); U-turns are not allowed, arriving against the needed direction counts as a bend.</summary>
    private sealed class Search(Grid grid, Occupancy occupied)
    {
        private readonly double[] _dist = Filled(grid.Width * grid.Height * 4, double.PositiveInfinity);
        private readonly int[] _prev = new int[grid.Width * grid.Height * 4];
        private readonly int[] _startOf = new int[grid.Width * grid.Height * 4];

        public (List<Point> Nodes, int Start, int Goal)? Run(List<Terminal> starts, List<Terminal> goals)
        {
            // Hot path (T-0104): the occupied line of every grid row and column is looked up once, goal nodes are flagged.
            var rows = new Occupancy.Line?[grid.Height];
            for (var j = 0; j < grid.Height; j++)
            {
                rows[j] = occupied.LineAt(horizontal: true, grid.Y(j * grid.Width));
            }

            var columns = new Occupancy.Line?[grid.Width];
            for (var i = 0; i < grid.Width; i++)
            {
                columns[i] = occupied.LineAt(horizontal: false, grid.X(i));
            }

            var isGoal = new bool[grid.Width * grid.Height];
            var goalsAt = new Dictionary<int, List<int>>();
            for (var g = 0; g < goals.Count; g++)
            {
                var node = grid.Find(goals[g].Stub);
                isGoal[node] = true;
                if (!goalsAt.TryGetValue(node, out var list))
                {
                    goalsAt[node] = list = [];
                }

                list.Add(g);
            }

            var queue = new PriorityQueue<int, (double, long)>();
            long seq = 0;
            for (var s = 0; s < starts.Count; s++)
            {
                var state = (grid.Find(starts[s].Stub) * 4) + (int)starts[s].Dir;
                if (starts[s].Penalty < _dist[state])
                {
                    (_dist[state], _prev[state], _startOf[state]) = (starts[s].Penalty, -1, s);
                    queue.Enqueue(state, (starts[s].Penalty + Heuristic(state / 4, goals), seq++));
                }
            }

            var (best, bestState, bestGoal) = (double.PositiveInfinity, -1, -1);
            while (queue.TryDequeue(out var state, out var priority))
            {
                if (priority.Item1 >= best)
                {
                    break;
                }

                var (node, dir, cost) = (state / 4, (Dir)(state % 4), _dist[state]);
                if (priority.Item1 > cost + Heuristic(node, goals) + 1e-9)
                {
                    continue;
                }

                if (isGoal[node] && goalsAt.TryGetValue(node, out var here))
                {
                    foreach (var g in here)
                    {
                        var need = goals[g].Dir;
                        if (dir == Opposite(need))
                        {
                            continue;
                        }

                        var total = cost + (dir == need ? 0 : BendPenalty) + goals[g].Penalty;
                        if (total < best)
                        {
                            (best, bestState, bestGoal) = (total, state, g);
                        }
                    }
                }

                foreach (var next in Directions)
                {
                    if (next == Opposite(dir) || grid.Step(node, next) is not { } to)
                    {
                        continue;
                    }

                    var (ax, ay, bx, by) = (grid.X(node), grid.Y(node), grid.X(to), grid.Y(to));
                    var line = next is Dir.Left or Dir.Right ? rows[node / grid.Width] : columns[node % grid.Width];
                    var shared = line is null ? 0 : next is Dir.Left or Dir.Right ? line.Covered(Math.Min(ax, bx), Math.Max(ax, bx)) : line.Covered(Math.Min(ay, by), Math.Max(ay, by));
                    var nextCost = cost + (Math.Abs(ax - bx) + Math.Abs(ay - by)) + shared * OverlapPenalty + (next == dir ? 0 : BendPenalty);
                    var nextState = (to * 4) + (int)next;
                    if (nextCost < _dist[nextState] - 1e-9)
                    {
                        (_dist[nextState], _prev[nextState], _startOf[nextState]) = (nextCost, state, _startOf[state]);
                        queue.Enqueue(nextState, (nextCost + Heuristic(to, goals), seq++));
                    }
                }
            }

            if (bestState < 0)
            {
                return null;
            }

            var nodes = new List<Point>();
            for (var s = bestState; s >= 0; s = _prev[s])
            {
                nodes.Add(grid.At(s / 4));
            }

            nodes.Reverse();
            return (nodes, _startOf[bestState], bestGoal);
        }

        private double Heuristic(int node, List<Terminal> goals)
        {
            // Hot path (T-0104): no allocation per call.
            var (x, y) = (grid.X(node), grid.Y(node));
            var min = double.PositiveInfinity;
            foreach (var g in goals)
            {
                min = Math.Min(min, Math.Abs(g.Stub.X - x) + Math.Abs(g.Stub.Y - y));
            }

            return min;
        }

        private static double[] Filled(int length, double value)
        {
            var array = new double[length];
            Array.Fill(array, value);
            return array;
        }
    }

    /// <summary>
    /// The orthogonal visibility grid: lines through the obstacle edges and the terminals, plus the middle of every gap,
    /// so routes run in the middle of channels. A step is blocked when it runs through an obstacle's interior.
    /// </summary>
    private sealed class Grid
    {
        private readonly double[] _xs;
        private readonly double[] _ys;
        private readonly bool[] _canRight;
        private readonly bool[] _canDown;
        private readonly Dictionary<double, int> _xIndex;
        private readonly Dictionary<double, int> _yIndex;

        /// <param name="obstacles">Rectangles whose interiors block.</param>
        /// <param name="terminals">Points that must be grid nodes.</param>
        /// <param name="limit">If set, no grid line lies outside it.</param>
        public Grid(List<Rect> obstacles, List<Point> terminals, Rect? limit)
        {
            _xs = Coordinates(obstacles.SelectMany(o => new[] { o.X, o.X + o.Width }).Concat(terminals.Select(p => p.X)), limit?.X, limit?.X + limit?.Width);
            _ys = Coordinates(obstacles.SelectMany(o => new[] { o.Y, o.Y + o.Height }).Concat(terminals.Select(p => p.Y)), limit?.Y, limit?.Y + limit?.Height);
            (Width, Height) = (_xs.Length, _ys.Length);
            _xIndex = _xs.Select((v, i) => (v, i)).ToDictionary(t => t.v, t => t.i);
            _yIndex = _ys.Select((v, i) => (v, i)).ToDictionary(t => t.v, t => t.i);
            _canRight = new bool[Width * Height];
            _canDown = new bool[Width * Height];
            for (var j = 0; j < Height; j++)
            {
                var open = Sweep(_xs, obstacles.Where(o => _ys[j] > o.Y + Eps && _ys[j] < o.Y + o.Height - Eps).Select(o => (o.X, o.X + o.Width)));
                for (var i = 0; i + 1 < Width; i++)
                {
                    _canRight[(j * Width) + i] = open[i];
                }
            }

            for (var i = 0; i < Width; i++)
            {
                var open = Sweep(_ys, obstacles.Where(o => _xs[i] > o.X + Eps && _xs[i] < o.X + o.Width - Eps).Select(o => (o.Y, o.Y + o.Height)));
                for (var j = 0; j + 1 < Height; j++)
                {
                    _canDown[(j * Width) + i] = open[j];
                }
            }
        }

        public int Width { get; }

        public int Height { get; }

        public Point At(int node) => new(_xs[node % Width], _ys[node / Width]);

        public double X(int node) => _xs[node % Width];

        public double Y(int node) => _ys[node / Width];

        public int Find(Point p) => (_yIndex[Snap(p.Y)] * Width) + _xIndex[Snap(p.X)];

        public int? Step(int node, Dir dir)
        {
            var (i, j) = (node % Width, node / Width);
            return dir switch
            {
                Dir.Right when i + 1 < Width && _canRight[node] => node + 1,
                Dir.Left when i > 0 && _canRight[node - 1] => node - 1,
                Dir.Down when j + 1 < Height && _canDown[node] => node + Width,
                Dir.Up when j > 0 && _canDown[node - Width] => node - Width,
                _ => null,
            };
        }

        /// <summary>For each step k → k + 1 along one line: true if no blocking interval covers it.</summary>
        private static bool[] Sweep(double[] coords, IEnumerable<(double From, double To)> blocking)
        {
            var open = Enumerable.Repeat(true, coords.Length).ToArray();
            foreach (var (from, to) in blocking)
            {
                for (var k = Lower(coords, from); k < Lower(coords, to); k++)
                {
                    open[k] = false;
                }
            }

            return open;
        }

        private static int Lower(double[] coords, double v)
        {
            var i = Array.BinarySearch(coords, Snap(v));
            return i >= 0 ? i : ~i;
        }

        private static double[] Coordinates(IEnumerable<double> raw, double? min, double? max)
        {
            var sorted = raw.Where(v => v >= (min ?? double.MinValue) - Eps && v <= (max ?? double.MaxValue) + Eps).Select(Snap).Distinct().Order().ToList();
            var middles = sorted.Zip(sorted.Skip(1), (a, b) => Snap((a + b) / 2));
            return [.. sorted.Concat(middles).Distinct().Order()];
        }
    }

    /// <summary>
    /// Segments of earlier edges, per horizontal or vertical line; new segments pay for the length they share. Each line keeps
    /// the integral of its coverage count, so a query is two binary searches instead of a pass over every segment (T-0104).
    /// </summary>
    private sealed class Occupancy
    {
        private readonly Dictionary<(bool Horizontal, double At), Line> _lines = [];

        public void Add(List<Point> points)
        {
            foreach (var (a, b) in points.Zip(points.Skip(1)))
            {
                var key = Key(a, b);
                if (!_lines.TryGetValue(key, out var line))
                {
                    _lines[key] = line = new Line();
                }

                line.Add(Interval(a, b));
            }
        }

        /// <summary>The segments on the horizontal line at y = <paramref name="at"/> (or the vertical one at x), if any.</summary>
        public Line? LineAt(bool horizontal, double at) => _lines.GetValueOrDefault((horizontal, Snap(at)));

        private static (bool, double) Key(Point a, Point b) => Math.Abs(a.Y - b.Y) < Eps ? (true, Snap(a.Y)) : (false, Snap(a.X));

        private static (double, double) Interval(Point a, Point b) =>
            Math.Abs(a.Y - b.Y) < Eps ? (Math.Min(a.X, b.X), Math.Max(a.X, b.X)) : (Math.Min(a.Y, b.Y), Math.Max(a.Y, b.Y));

        /// <summary>The segments on one line, as a step function: how many segments cover each stretch between breakpoints.</summary>
        public sealed class Line
        {
            private readonly List<(double From, double To)> _segments = [];
            private double[] _at = [];
            private double[] _integral = [];
            private int[] _count = [];
            private bool _dirty;

            public void Add((double From, double To) segment)
            {
                _segments.Add(segment);
                _dirty = true;
            }

            /// <summary>The summed length of [from, to] shared with each segment: the integral of the coverage count.</summary>
            public double Covered(double from, double to)
            {
                if (_dirty)
                {
                    Rebuild();
                }

                return Math.Max(0, Integral(to) - Integral(from));
            }

            private double Integral(double x)
            {
                var i = Array.BinarySearch(_at, x);
                if (i >= 0)
                {
                    return _integral[i];
                }

                i = ~i - 1;
                return i < 0 ? 0 : _integral[i] + (_count[i] * (x - _at[i]));
            }

            private void Rebuild()
            {
                var at = _segments.SelectMany(s => new[] { s.From, s.To }).Distinct().Order().ToArray();
                var delta = new int[at.Length];
                foreach (var (from, to) in _segments)
                {
                    delta[Array.BinarySearch(at, from)]++;
                    delta[Array.BinarySearch(at, to)]--;
                }

                (_at, _integral, _count) = (at, new double[at.Length], new int[at.Length]);
                var count = 0;
                for (var i = 0; i < at.Length; i++)
                {
                    _integral[i] = i == 0 ? 0 : _integral[i - 1] + (_count[i - 1] * (at[i] - at[i - 1]));
                    count += delta[i];
                    _count[i] = count;
                }

                _dirty = false;
            }
        }
    }

    // --- Requests and geometry ---------------------------------------------------------------

    /// <summary>An edge to route; <see cref="From"/> and <see cref="To"/> are null where the router chooses.</summary>
    private sealed record Request(DerivedEdge Edge, Rect Source, Rect Target, End? From, End? To, IReadOnlyList<int>? Draw, bool Tree)
    {
        /// <summary>True if <c>From</c> was written (not a default chosen here).</summary>
        public bool FromFixed => Edge.From is not null;

        /// <summary>False if the start may be moved along its side: a free one, and the default start of a qualified self edge, as several would share it.</summary>
        public bool FromPlaced => FromFixed || (From is not null && Edge.QualifierSize is null);

        /// <summary>True if <c>To</c> was written.</summary>
        public bool ToFixed => Edge.To is not null;

        public static Request Of(DerivedEdge e, Rect source, Rect target)
        {
            var from = e.From is { } f ? new End(f.Side, Math.Clamp(f.At, 0, 1)) : null;
            var to = e.To is { } t ? new End(t.Side, Math.Clamp(t.At, 0, 1)) : null;
            if (e.Source == e.Target)
            {
                // A self edge needs two different sides (D-34).
                from ??= new End(to?.Side == Side.Right ? Side.Bottom : Side.Right, 0.5);
                to ??= new End(from.Side == Side.Top ? Side.Right : Side.Top, 0.75);
            }

            var tree = e.IsTree(source, target);
            var draw = e.Draw is { Path.Count: > 0 } d && d.Path[0] > 0 && from is not null ? d.Path : null;
            return new Request(e, source, target, from, to, draw, tree);
        }
    }

    private sealed record End(Side Side, double At);

    /// <summary>A box or note, as it is and with its clearance.</summary>
    private sealed record Obstacle(Rect Raw, Rect Inflated, bool IsBox);

    /// <summary>Start: leave <see cref="Stub"/> moving in <see cref="Dir"/>; goal: arrive at it moving in <see cref="Dir"/>.</summary>
    private sealed record Terminal(Point Stub, Dir Dir, List<Point> Prefix, Point Anchor, double Penalty);

    private sealed record Path(IReadOnlyList<Point> Points, int Routed);

    private enum Dir { Up, Right, Down, Left }

    private static readonly Dir[] Directions = [Dir.Up, Dir.Right, Dir.Down, Dir.Left];

    private static readonly End[] AllSides = [new(Side.Top, 0.5), new(Side.Right, 0.5), new(Side.Bottom, 0.5), new(Side.Left, 0.5)];

    /// <summary>Expands <c>From</c> + <c>Draw</c> (csd-syntax 4.7) to absolute points, starting at the anchor.</summary>
    internal static List<Point> ExpandDraw(Rect source, Side side, double at, IReadOnlyList<int> path) =>
        ExpandDraw(source, new End(side, at), path, out _);

    private static List<Point> ExpandDraw(Rect source, End from, IReadOnlyList<int> path, out Dir last)
    {
        var p = AnchorPoint(source, from);
        var points = new List<Point> { p };
        last = Out(from.Side);
        p = Move(p, last, path[0]);
        points.Add(p);
        var horizontal = last is Dir.Left or Dir.Right;
        foreach (var n in path.Skip(1))
        {
            horizontal = !horizontal;
            last = horizontal ? (n >= 0 ? Dir.Right : Dir.Left) : (n >= 0 ? Dir.Down : Dir.Up);
            p = Move(p, last, Math.Abs(n));
            points.Add(p);
        }

        return points;
    }

    /// <summary>
    /// The point on the side at the anchor position, in whole units (csd-syntax 4.6, B-0001): Draw lengths are whole, so
    /// routes from different boxes that run along one line get exactly equal coordinates. Keep in step with
    /// <c>RouteCanonicalizer.Point</c>.
    /// </summary>
    private static Point AnchorPoint(Rect r, End end) => end.Side switch
    {
        Side.Top => new(OnSide(r.X, r.Width, end.At), Snap(r.Y)),
        Side.Bottom => new(OnSide(r.X, r.Width, end.At), Snap(r.Y + r.Height)),
        Side.Left => new(Snap(r.X), OnSide(r.Y, r.Height, end.At)),
        _ => new(Snap(r.X + r.Width), OnSide(r.Y, r.Height, end.At)),
    };

    /// <summary>start + length × at, rounded to whole units and kept on the side.</summary>
    private static double OnSide(double start, double length, double at) =>
        Math.Clamp(Math.Round(start + (length * at), MidpointRounding.AwayFromZero), start, start + length);

    private static Side SideAt(Rect r, Point p) =>
        Math.Abs(p.Y - r.Y) < Eps ? Side.Top
        : Math.Abs(p.Y - (r.Y + r.Height)) < Eps ? Side.Bottom
        : Math.Abs(p.X - r.X) < Eps ? Side.Left
        : Side.Right;

    private static double Along(Side side, Point next) => side is Side.Top or Side.Bottom ? next.X : next.Y;

    private static Dir Out(Side side) => side switch { Side.Top => Dir.Up, Side.Right => Dir.Right, Side.Bottom => Dir.Down, _ => Dir.Left };

    private static Dir Opposite(Dir d) => (Dir)(((int)d + 2) % 4);

    private static Point Move(Point p, Dir d, double length) => d switch
    {
        Dir.Up => p with { Y = Snap(p.Y - length) },
        Dir.Down => p with { Y = Snap(p.Y + length) },
        Dir.Left => p with { X = Snap(p.X - length) },
        _ => p with { X = Snap(p.X + length) },
    };

    private static Rect Inflate(Rect r, double m) => new(r.X - m, r.Y - m, r.Width + (2 * m), r.Height + (2 * m));

    private static bool Inside(Rect r, Point p) => p.X > r.X + Eps && p.X < r.X + r.Width - Eps && p.Y > r.Y + Eps && p.Y < r.Y + r.Height - Eps;

    private static double Length(Point a, Point b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    private static double PathLength(IReadOnlyList<Point> points) => points.Zip(points.Skip(1)).Sum(s => Length(s.First, s.Second));

    private static Rect? Intersection(Rect a, Rect b)
    {
        var (x0, y0) = (Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
        var (x1, y1) = (Math.Min(a.X + a.Width, b.X + b.Width), Math.Min(a.Y + a.Height, b.Y + b.Height));
        return x1 > x0 && y1 > y0 ? new Rect(x0, y0, x1 - x0, y1 - y0) : null;
    }

    /// <summary>True if the axis-parallel segment a–b runs through the interior of <paramref name="r"/>.</summary>
    private static bool HitsInterior(Rect r, Point a, Point b) =>
        Math.Abs(a.Y - b.Y) < Eps
            ? a.Y > r.Y + Eps && a.Y < r.Y + r.Height - Eps && Math.Min(a.X, b.X) < r.X + r.Width - Eps && Math.Max(a.X, b.X) > r.X + Eps
            : a.X > r.X + Eps && a.X < r.X + r.Width - Eps && Math.Min(a.Y, b.Y) < r.Y + r.Height - Eps && Math.Max(a.Y, b.Y) > r.Y + Eps;

    private static double Snap(double v) => Math.Round(v, 3);

    /// <summary>Drops repeated points and merges straight runs into one segment.</summary>
    private static List<Point> Simplify(List<Point> points)
    {
        var result = new List<Point>();
        foreach (var p in points)
        {
            if (result.Count > 0 && Length(result[^1], p) < Eps)
            {
                continue;
            }

            if (result.Count >= 2 && Collinear(result[^2], result[^1], p))
            {
                result[^1] = p;
            }
            else
            {
                result.Add(p);
            }
        }

        return result;
    }

    private static bool Collinear(Point a, Point b, Point c) =>
        (Math.Abs(a.X - b.X) < Eps && Math.Abs(b.X - c.X) < Eps) || (Math.Abs(a.Y - b.Y) < Eps && Math.Abs(b.Y - c.Y) < Eps);
}
