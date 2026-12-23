using Csd.Core.Contracts;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Layout.Layered;
using Microsoft.Msagl.Miscellaneous;
using MEdge = Microsoft.Msagl.Core.Layout.Edge;
using MNode = Microsoft.Msagl.Core.Layout.Node;
using MPoint = Microsoft.Msagl.Core.Geometry.Point;

namespace Csd.Core.Diagram.Internal;

/// <summary>
/// MSAGL's Sugiyama layout, used for box positions only (ADR 0010); the router draws the lines afterwards. MSAGL's y axis
/// points up and it puts edge sources above targets, so y is flipped and hierarchy edges point from the base type.
/// </summary>
internal static class LayeredLayout
{
    private const double LayerGap = 60;
    private const double NodeGap = 40;

    public static IReadOnlyDictionary<string, Point> Arrange(IReadOnlyList<Box> boxes, IReadOnlyList<Contracts.Edge> edges, IReadOnlyList<Note> notes, double grid)
    {
        var result = new Dictionary<string, Point>(StringComparer.Ordinal);
        if (boxes.Count == 0)
        {
            return result;
        }

        // A box, its template box and its notes move together, so the node is their union (the box's offset in it is kept).
        var owners = boxes.SelectMany(b => b.Compartments.SelectMany(c => c.Lines).Select(l => (l.Id, Box: b.Id)).Append((b.Id, Box: b.Id)))
            .ToDictionary(p => p.Id, p => p.Box, StringComparer.Ordinal);
        var extents = boxes.ToDictionary(b => b.Id, b => notes.Where(n => owners.GetValueOrDefault(n.Owner) == b.Id).Aggregate(b.Template is { } t ? Union(b.Bounds, t.Bounds) : b.Bounds, (r, n) => Union(r, n.Bounds)), StringComparer.Ordinal);

        var graph = new GeometryGraph();
        var nodes = new Dictionary<string, MNode>(StringComparer.Ordinal);
        foreach (var box in boxes)
        {
            var extent = extents[box.Id];
            var node = new MNode(CurveFactory.CreateRectangle(extent.Width, extent.Height, new MPoint(0, 0)), box.Id);
            nodes[box.Id] = node;
            graph.Nodes.Add(node);
        }

        foreach (var edge in edges.Where(e => e.Source != e.Target && nodes.ContainsKey(e.Source) && nodes.ContainsKey(e.Target)))
        {
            var hierarchy = edge.Kind is EdgeKind.Generalization or EdgeKind.Realization;
            graph.Edges.Add(hierarchy ? new MEdge(nodes[edge.Target], nodes[edge.Source]) : new MEdge(nodes[edge.Source], nodes[edge.Target]));
        }

        LayoutHelpers.CalculateLayout(graph, new SugiyamaLayoutSettings { LayerSeparation = LayerGap + grid, NodeSeparation = NodeGap + grid }, null);

        // Top-left of each extent in screen coordinates, then shifted so the arranged set keeps its old top-left corner.
        var corners = boxes.ToDictionary(b => b.Id, b =>
        {
            var (center, extent) = (nodes[b.Id].Center, extents[b.Id]);
            return (X: center.X - (extent.Width / 2), Y: -center.Y - (extent.Height / 2));
        }, StringComparer.Ordinal);
        var (oldX, oldY) = (extents.Values.Min(r => r.X), extents.Values.Min(r => r.Y));
        var (newX, newY) = (corners.Values.Min(c => c.X), corners.Values.Min(c => c.Y));
        foreach (var box in boxes)
        {
            var (corner, extent) = (corners[box.Id], extents[box.Id]);
            var x = corner.X - newX + oldX + (box.Bounds.X - extent.X);
            var y = corner.Y - newY + oldY + (box.Bounds.Y - extent.Y);
            result[box.Id] = new Point(Math.Round(x), Math.Round(y));
        }

        return result;
    }

    private static Rect Union(Rect a, Rect b)
    {
        var (left, top) = (Math.Min(a.X, b.X), Math.Min(a.Y, b.Y));
        return new Rect(left, top, Math.Max(a.X + a.Width, b.X + b.Width) - left, Math.Max(a.Y + a.Height, b.Y + b.Height) - top);
    }
}
