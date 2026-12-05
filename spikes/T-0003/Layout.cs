using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Layout.Layered;
using Microsoft.Msagl.Miscellaneous;
using MPoint = Microsoft.Msagl.Core.Geometry.Point;
using MEdge = Microsoft.Msagl.Core.Layout.Edge;
using MNode = Microsoft.Msagl.Core.Layout.Node;

namespace T0003;

public interface IAutoLayout
{
    string Name { get; }
    /// <summary>Returns the diagram with new positions for all boxes (sizes unchanged).</summary>
    Diagram Arrange(Diagram d);
}

/// <summary>v1 "place unpositioned boxes": a simple grid in the free area below everything already placed.</summary>
public sealed class GridPlacement(double gap = 40, double maxRowWidth = 1200) : IAutoLayout
{
    public string Name => "grid";
    public Diagram Arrange(Diagram d) => Place(d, d.Boxes.Select(b => b.Id).ToHashSet());

    public Diagram Place(Diagram d, HashSet<string> unpositioned)
    {
        var fixedBoxes = d.Boxes.Where(b => !unpositioned.Contains(b.Id)).ToList();
        double x0 = fixedBoxes.Count > 0 ? fixedBoxes.Min(b => b.X) : 40;
        double y = fixedBoxes.Count > 0 ? fixedBoxes.Max(b => b.Bottom) + gap : 40;
        double x = x0, rowH = 0;
        var placed = new List<Box>();
        foreach (var b in d.Boxes)
        {
            if (!unpositioned.Contains(b.Id)) { placed.Add(b); continue; }
            if (x > x0 && x + b.W > x0 + maxRowWidth) { x = x0; y += rowH + gap; rowH = 0; }
            placed.Add(b with { X = x, Y = y });
            x += b.W + gap; rowH = Math.Max(rowH, b.H);
        }
        return d with { Boxes = placed };
    }
}

/// <summary>
/// Own layered layout (Sugiyama-lite): base types above derived types (generalization/realization reversed),
/// other edges top-down; cycles broken by DFS; longest-path layering; barycenter ordering with dummy nodes
/// for long edges; layers packed left to right and centred.
/// </summary>
public sealed class OwnLayered(double layerGap = 60, double nodeGap = 40, int sweeps = 8) : IAutoLayout
{
    public string Name => "own-layered";

    public Diagram Arrange(Diagram d)
    {
        var ids = d.Boxes.Select(b => b.Id).ToList();
        var index = ids.Select((id, i) => (id, i)).ToDictionary(t => t.id, t => t.i);
        var n = ids.Count;
        // Directed edges "upper → lower".
        var raw = d.Edges.Where(e => e.Source != e.Target).Select(e =>
            e.Kind is EdgeKind.Generalization or EdgeKind.Realization ? (U: index[e.Target], L: index[e.Source], W: 4) : (U: index[e.Source], L: index[e.Target], W: 1))
            .Distinct().ToList();
        // Break cycles: DFS, drop back edges (hierarchy edges first so they win).
        var adj = Enumerable.Range(0, n).Select(_ => new List<(int, int)>()).ToArray();
        foreach (var (u, l, w) in raw.OrderByDescending(r => r.W)) adj[u].Add((l, w));
        var state = new int[n]; var dag = new List<(int U, int L)>();
        void Dfs(int v) { state[v] = 1; foreach (var (t, _) in adj[v]) { if (state[t] == 1) continue; dag.Add((v, t)); if (state[t] == 0) Dfs(t); } state[v] = 2; }
        for (var v = 0; v < n; v++) if (state[v] == 0) Dfs(v);
        dag = dag.Distinct().ToList();
        // Longest path layering from the top.
        var layer = new int[n];
        bool changed = true;
        while (changed) { changed = false; foreach (var (u, l) in dag) if (layer[l] < layer[u] + 1) { layer[l] = layer[u] + 1; changed = true; } }
        // Dummy nodes for edges spanning several layers.
        var layerOf = new List<int>(layer);
        var links = new List<(int A, int B)>();
        foreach (var (u, l) in dag)
        {
            var prevNode = u;
            for (var k = layer[u] + 1; k < layer[l]; k++) { layerOf.Add(k); links.Add((prevNode, layerOf.Count - 1)); prevNode = layerOf.Count - 1; }
            links.Add((prevNode, l));
        }
        var total = layerOf.Count;
        var layers = Enumerable.Range(0, layerOf.Max() + 1).Select(k => Enumerable.Range(0, total).Where(v => layerOf[v] == k).ToList()).ToList();
        var up = Enumerable.Range(0, total).Select(_ => new List<int>()).ToArray();
        var down = Enumerable.Range(0, total).Select(_ => new List<int>()).ToArray();
        foreach (var (a, b) in links) { down[a].Add(b); up[b].Add(a); }
        var pos = new double[total];
        void Renumber(List<int> l) { for (var i = 0; i < l.Count; i++) pos[l[i]] = i; }
        layers.ForEach(Renumber);
        for (var s = 0; s < sweeps; s++)
        {
            var downward = s % 2 == 0;
            var order = downward ? Enumerable.Range(1, layers.Count - 1) : Enumerable.Range(0, layers.Count - 1).Reverse();
            foreach (var k in order)
            {
                var l = layers[k];
                var bary = l.ToDictionary(v => v, v => { var nb = downward ? up[v] : down[v]; return nb.Count == 0 ? pos[v] : nb.Average(x => pos[x]); });
                layers[k] = l.OrderBy(v => bary[v]).ThenBy(v => pos[v]).ToList();
                Renumber(layers[k]);
            }
        }
        // Coordinates: pack each layer, centre on x = 0, then shift everything to start at 40.
        var boxes = d.Boxes.ToArray();
        double W(int v) => v < n ? boxes[v].W : 10;
        double y = 40; var placed = new Box[n];
        foreach (var l in layers)
        {
            var width = l.Sum(W) + nodeGap * (l.Count - 1);
            var x = -width / 2;
            var h = l.Where(v => v < n).Select(v => boxes[v].H).DefaultIfEmpty(0).Max();
            foreach (var v in l) { if (v < n) placed[v] = boxes[v] with { X = x, Y = y }; x += W(v) + nodeGap; }
            y += h + layerGap;
        }
        var minX = placed.Min(b => b.X);
        return d with { Boxes = placed.Select(b => b with { X = Math.Round(b.X - minX + 40) }).ToList() };
    }
}

/// <summary>MSAGL Sugiyama layout (positions only; edges are routed by the router under test).</summary>
public sealed class MsaglLayered : IAutoLayout
{
    public string Name => "msagl-layered";

    public Diagram Arrange(Diagram d)
    {
        var g = new GeometryGraph();
        var nodes = d.Boxes.ToDictionary(b => b.Id, b => new MNode(CurveFactory.CreateRectangle(b.W, b.H, new MPoint(0, 0)), b.Id));
        foreach (var nd in nodes.Values) g.Nodes.Add(nd);
        foreach (var e in d.Edges.Where(e => e.Source != e.Target))
        {
            var hier = e.Kind is EdgeKind.Generalization or EdgeKind.Realization;
            // MSAGL puts sources above targets; base types go on top.
            g.Edges.Add(hier ? new MEdge(nodes[e.Target], nodes[e.Source]) : new MEdge(nodes[e.Source], nodes[e.Target]));
        }
        var settings = new SugiyamaLayoutSettings { LayerSeparation = 60, NodeSeparation = 40 };
        LayoutHelpers.CalculateLayout(g, settings, null);
        var placed = d.Boxes.Select(b => { var c = nodes[b.Id].Center; return b with { X = c.X - b.W / 2, Y = -c.Y - b.H / 2 }; }).ToList();
        var (minX, minY) = (placed.Min(b => b.X), placed.Min(b => b.Y));
        return d with { Boxes = placed.Select(b => b with { X = Math.Round(b.X - minX + 40), Y = Math.Round(b.Y - minY + 40) }).ToList() };
    }
}
