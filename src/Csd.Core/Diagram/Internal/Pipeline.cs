using Csd.Core.Contracts;
using Csd.Core.Model;
using Diagnostic = Csd.Core.Contracts.Diagnostic;

namespace Csd.Core.Diagram.Internal;

/// <summary>Runs the steps of the 04 contract in order and collects their diagnostics.</summary>
internal sealed class Pipeline(CsdModel model, TextMetrics metrics, CancellationToken cancellationToken)
{
    /// <summary>How often boxes may grow for their qualifiers. Each box settles after one time; others can follow it.</summary>
    private const int MaxGrowth = 10;

    private readonly List<Diagnostic> _diagnostics = [];

    private static IAutoLayout Layout { get; } = new GridLayout();

    private static IEdgeRouter Router { get; } = new GridRouter();

    public DiagramResult Run()
    {
        cancellationToken.ThrowIfCancellationRequested();
        var visibility = new VisibilityResolver(model, _diagnostics);
        var resolver = new TypeResolver(model);
        var deriver = new EdgeDeriver(model, resolver, visibility, _diagnostics);
        var edges = deriver.Derive();
        cancellationToken.ThrowIfCancellationRequested();

        var nestedWithEdge = edges.Where(e => e.Kind == EdgeKind.Nesting).Select(e => e.Target).ToHashSet(StringComparer.Ordinal);
        var measurer = new TextMeasurer(metrics);
        var boxBuilder = new BoxBuilder(model, visibility, deriver, nestedWithEdge, measurer);
        var boxes = model.Types.Where(t => !visibility.IsHidden(t)).Select(boxBuilder.Build).ToList();
        var notePlacer = new NotePlacer(model, visibility, measurer);
        var labelPlacer = new LabelPlacer(measurer);
        edges = [.. edges.Select(e => e.Qualifiers.Count == 0 ? e : e with { QualifierSize = labelPlacer.QualifierSize(e.QualifierLines) })];

        var settled = new HashSet<string>(StringComparer.Ordinal);
        var (placed, routes) = Arrange(boxes, notePlacer, edges);
        for (var i = 0; i < MaxGrowth && Grow(boxes, placed, edges, routes, boxBuilder, settled); i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            edges = [.. edges.Zip(routes, (e, r) => e with
            {
                KeepFrom = settled.Contains(e.Source) ? r.From.Side : e.KeepFrom,
                KeepTo = settled.Contains(e.Target) ? r.To.Side : e.KeepTo,
            })];
            (placed, routes) = Arrange(boxes, notePlacer, edges);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var members = model.Types.SelectMany(t => t.Members.Select(m => (Member: m, Owner: t))).GroupBy(p => p.Member.Id, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var templates = placed.Where(b => b.Template is not null).ToDictionary(b => b.Id, b => b.Template!.Bounds, StringComparer.Ordinal);
        var contractEdges = edges.Select((e, i) => ToEdge(e, routes[i], labelPlacer, templates, e.Member is not null && members.TryGetValue(e.Member, out var m) ? m : default)).ToList();
        var roleNames = contractEdges
            .Where(e => e.Member is not null && e.Labels.Any(l => l.Role == LabelRole.RoleName))
            .ToDictionary(e => e.Member!, e => labelPlacer.Bounds(e.Labels.First(l => l.Role == LabelRole.RoleName)), StringComparer.Ordinal);
        var notes = notePlacer.Place(placed, roleNames);

        contractEdges = new BindingPlacer(measurer, labelPlacer).Place(contractEdges, [.. edges.Select(e => e.Binding)], placed, notes);

        var diagram = new DiagramModel(
            Extent(placed, contractEdges, notes, labelPlacer),
            placed,
            contractEdges,
            notes,
            visibility.HiddenElements(),
            AuthoringState.Settings(model),
            model.File.Title,
            model.File.Canvas,
            AuthoringState.TypeNames(model));
        var ordered = _diagnostics.OrderBy(d => d.Range.Start.Line).ThenBy(d => d.Range.Start.Character).ToList();
        return new DiagramResult(diagram, ordered, [.. edges.Select(e => e.Origin)]);
    }

    private static (IReadOnlyList<Box> Placed, IReadOnlyList<Route> Routes) Arrange(List<Box> boxes, NotePlacer notePlacer, IReadOnlyList<DerivedEdge> edges)
    {
        var placed = Layout.Place(boxes, notePlacer.Relative(), notePlacer.Free());
        var obstacles = notePlacer.Relative().SelectMany(kv => kv.Value.Select(r => Offset(r, placed.First(b => b.Id == kv.Key).Bounds))).Concat(notePlacer.Free()).Concat(placed.Select(b => b.Template?.Bounds).OfType<Rect>()).ToList();
        return (placed, Router.Route(placed, obstacles, edges));
    }

    /// <summary>
    /// Makes boxes longer or wider whose qualifier boxes do not fit beside each other on a side (csd-syntax 5.1, T-0168), also
    /// beyond a written <c>Size</c>. The diagram is arranged again after it; the lines at such a box then keep their sides.
    /// </summary>
    /// <returns>True if a box changed or was added to <paramref name="settled"/>, the boxes whose lines keep their sides.</returns>
    private static bool Grow(List<Box> boxes, IReadOnlyList<Box> placed, IReadOnlyList<DerivedEdge> edges, IReadOnlyList<Route> routes, BoxBuilder builder, HashSet<string> settled)
    {
        var bounds = placed.ToDictionary(b => b.Id, b => b.Bounds, StringComparer.Ordinal);
        var ends = edges.Zip(routes).SelectMany(p =>
        {
            var (edge, route) = p;
            var self = edge.Source == edge.Target;
            var tree = edge.IsTree(bounds[edge.Source], bounds[edge.Target]);
            return new[]
            {
                (Box: edge.Source, route.From.Side, At: route.From.Position, End: new SideEnd(edge.QualifierExtent(route.From.Side), edge.From is not null || (self && edge.QualifierSize is null) ? route.From.Position : null)),
                (Box: edge.Target, route.To.Side, At: route.To.Position, End: new SideEnd(0, edge.To is not null || self || tree ? route.To.Position : null)),
            };
        }).GroupBy(e => (e.Box, e.Side)).Where(g => g.Any(e => e.End.Extent > 0)).ToList();

        var changed = false;
        foreach (var side in ends)
        {
            var i = boxes.FindIndex(b => b.Id == side.Key.Box);
            var box = boxes[i];
            var across = side.Key.Side is Side.Top or Side.Bottom;
            var length = across ? box.Bounds.Width : box.Bounds.Height;
            var list = side.Select(e => e.End).ToList();
            double Usable(double l) =>
                side.Key.Side == Side.Top && box.Template is not null ? Math.Min(l, builder.Resize(box, l, box.Bounds.Height).Template!.Bounds.X - GridRouter.NoteMargin - box.Bounds.X) : l;
            if (SideFit.IsClear(list, [.. side.Select(e => e.At)], length, Usable(length)))
            {
                continue;
            }

            var needed = SideFit.Needed(list, length, Usable);
            changed |= needed > length || !settled.Contains(box.Id);
            settled.Add(box.Id);
            if (needed > length)
            {
                boxes[i] = across ? builder.Resize(box, needed, box.Bounds.Height) : builder.Resize(box, box.Bounds.Width, needed);
            }
        }

        return changed;
    }

    private static Edge ToEdge(DerivedEdge edge, Route route, LabelPlacer labels, Dictionary<string, Rect> templates, (MemberDecl Member, TypeDecl Owner) owned)
    {
        var member = owned.Member;
        var (placed, qualifier) = labels.Place(edge, route.Points, route.From.Side, route.To.Side, templates.GetValueOrDefault(edge.Source), templates.GetValueOrDefault(edge.Target));
        return new Edge(
            edge.Id,
            edge.Kind,
            edge.Source,
            edge.Target,
            route.Points,
            route.Routed,
            route.From,
            route.To,
            placed,
            edge.Member,
            edge.Draw?.Path,
            qualifier,
            member is null ? null : AuthoringState.ToAccess(member.Visibility),
            member is null || edge.Kind is not (EdgeKind.Association or EdgeKind.Aggregation or EdgeKind.Composition) ? null : true,
            member is null ? null : AuthoringState.Spec(member, owned.Owner));
    }

    private static Rect Offset(Rect r, Rect box) => r with { X = box.X + r.X, Y = box.Y + r.Y };

    /// <summary>The extent of everything drawn (diagram-contract 4); empty diagrams give an empty rectangle at the origin.</summary>
    private static Rect Extent(IReadOnlyList<Box> boxes, List<Edge> edges, List<Note> notes, LabelPlacer labels)
    {
        var rects = boxes.Select(b => b.Bounds)
            .Concat(boxes.Select(b => b.Template?.Bounds).OfType<Rect>())
            .Concat(notes.Select(n => n.Bounds))
            .Concat(edges.SelectMany(e => e.Points.Select(p => new Rect(p.X, p.Y, 0, 0))))
            .Concat(edges.SelectMany(e => e.Labels.Select(labels.Bounds)))
            .Concat(edges.Where(e => e.Qualifier is not null).Select(e => e.Qualifier!.Bounds))
            .ToList();
        if (rects.Count == 0)
        {
            return new Rect(0, 0, 0, 0);
        }

        var (x0, y0) = (rects.Min(r => r.X), rects.Min(r => r.Y));
        var (x1, y1) = (rects.Max(r => r.X + r.Width), rects.Max(r => r.Y + r.Height));
        return new Rect(x0, y0, x1 - x0, y1 - y0);
    }
}
