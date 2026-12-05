using System.Diagnostics;
using T0003;

Directory.CreateDirectory("out");
var root = args.Length > 0 ? args[0] : "../..";
AStarRouter Plus() => new(preferHierarchySides: true, spreadAnchors: true, window: 200, name: "astar+");
var routers = new IEdgeRouter[] { new HeuristicRouter(), new AStarRouter(), new AStarRouter(sharedGrid: true, name: "astar-sg"), new AStarRouter(window: 200, name: "astar-win"), Plus(), new MsaglRouter() };

RouteMetrics Run(IEdgeRouter r, Diagram d, out Dictionary<string, List<P>> routes, int reps = 3)
{
    routes = r.Route(d);   // warm-up
    var sw = Stopwatch.StartNew();
    for (var i = 0; i < reps; i++) routes = r.Route(d);
    return Metrics.Measure(d, routes, sw.Elapsed.TotalMilliseconds / reps);
}

void Section(Diagram d, bool hand = false)
{
    Console.WriteLine($"\n=== Routing: {d.Name} ({d.Boxes.Count} boxes, {d.Edges.Count} edges) ===");
    if (hand)
    {
        var h = Samples.HandDrawn(Path.Combine(root, "examples/AbstractFactory/AbstractFactory.svg"));
        Console.WriteLine($"{"hand-drawn",-10} {Metrics.Measure(d, h, 0)}  ({h.Count} edges)");
    }
    foreach (var r in routers)
    {
        try
        {
            var m = Run(r, d, out var routes);
            Console.WriteLine($"{r.Name,-10} {m}");
            Svg.Write($"out/{d.Name}.{r.Name}.svg", d, routes, $"{d.Name} · {r.Name} · {m}");
        }
        catch (Exception ex) { Console.WriteLine($"{r.Name,-10} FAILED: {ex.GetType().Name}: {ex.Message.Split('\n')[0]}"); }
    }
}

Section(Samples.AbstractFactory(), hand: true);
Section(Samples.Synthetic(36));

Console.WriteLine("\n=== Auto-layout (36 boxes, positions discarded), then routed with astar+ ===");
var synth = Samples.Synthetic(36);
foreach (var layout in new IAutoLayout[] { new GridPlacement(), new OwnLayered(), new MsaglLayered() })
{
    var sw = Stopwatch.StartNew();
    var arranged = layout.Arrange(synth);
    var ms = sw.Elapsed.TotalMilliseconds;
    var m = Run(Plus(), arranged, out var routes, 1);
    var area = (arranged.Boxes.Max(b => b.Right) - arranged.Boxes.Min(b => b.X)) * (arranged.Boxes.Max(b => b.Bottom) - arranged.Boxes.Min(b => b.Y));
    var up = arranged.Edges.Count(e => e.Kind is EdgeKind.Generalization or EdgeKind.Realization && arranged[e.Target].Bottom <= arranged[e.Source].Y);
    var hier = arranged.Edges.Count(e => e.Kind is EdgeKind.Generalization or EdgeKind.Realization);
    Console.WriteLine($"{layout.Name,-14} layout {ms,7:0.0} ms  area {area / 1e6,5:0.00} Mpx²  base above derived {up}/{hier}  | {m}");
    Svg.Write($"out/layout.{layout.Name}.svg", arranged, routes, $"{layout.Name} · layout {ms:0} ms · {m}");
}

Console.WriteLine("\n=== Scaling of the A* router (time per full render) ===");
foreach (var n in new[] { 12, 36, 64, 100, 150 })
{
    var d = Samples.Synthetic(n);
    var a = new AStarRouter();
    var m = n <= 64 ? Run(a, d, out _, 1) : null;
    var sg = Run(new AStarRouter(window: 200), d, out _, 1);
    var p = Plus();
    var pm = Run(p, d, out _, 1);
    var mm = Run(new MsaglRouter(), d, out _, 1);
    Console.WriteLine($"n={n,3} edges={d.Edges.Count,3}  last grid nodes {p.NodesLastRun,6}  astar {m?.Ms ?? double.NaN,8:0.0} ms  astar-win {sg.Ms,7:0.0} ms  astar+ {pm.Ms,7:0.0} ms  msagl {mm.Ms,7:0.0} ms");
}
