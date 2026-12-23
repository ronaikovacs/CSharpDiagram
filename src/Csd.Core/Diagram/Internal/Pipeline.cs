using Csd.Core.Contracts;
using Csd.Core.Model;
using Diagnostic = Csd.Core.Contracts.Diagnostic;

namespace Csd.Core.Diagram.Internal;

/// <summary>Runs the steps of the 04 contract in order and collects their diagnostics.</summary>
internal sealed class Pipeline(CsdModel model, TextMetrics metrics, CancellationToken cancellationToken)
{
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
        var placed = Layout.Place(boxes, notePlacer.Relative(), notePlacer.Free());
        var obstacles = notePlacer.Relative().SelectMany(kv => kv.Value.Select(r => Offset(r, placed.First(b => b.Id == kv.Key).Bounds))).Concat(notePlacer.Free()).Concat(placed.Select(b => b.Template?.Bounds).OfType<Rect>()).ToList();
        var routes = Router.Route(placed, obstacles, edges);
        cancellationToken.ThrowIfCancellationRequested();

        var labelPlacer = new LabelPlacer(measurer);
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
