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
        var notes = notePlacer.Place(placed);
        var routes = Router.Route(placed, [.. notes.Select(n => n.Bounds)], edges);
        cancellationToken.ThrowIfCancellationRequested();

        var diagram = new DiagramModel(
            new Rect(0, 0, 0, 0),
            placed,
            [.. edges.Select((e, i) => ToEdge(e, routes[i]))],
            notes,
            visibility.HiddenElements(),
            model.File.Title,
            model.File.Canvas);
        var ordered = _diagnostics.OrderBy(d => d.Range.Start.Line).ThenBy(d => d.Range.Start.Character).ToList();
        return new DiagramResult(diagram, ordered, [.. edges.Select(e => e.Origin)]);
    }

    /// <summary>The contract edge; labels come with T-0024.</summary>
    private static Edge ToEdge(DerivedEdge edge, Route route) => new(
        edge.Id,
        edge.Kind,
        edge.Source,
        edge.Target,
        route.Points,
        route.Routed,
        route.From,
        route.To,
        [],
        edge.Member,
        edge.Draw?.Path);
}
