using Csd.Core.Contracts;
using Csd.Core.Model;
using Diagnostic = Csd.Core.Contracts.Diagnostic;

namespace Csd.Core.Diagram.Internal;

/// <summary>Runs the steps of the 04 contract in order and collects their diagnostics.</summary>
internal sealed class Pipeline(CsdModel model, TextMetrics metrics, CancellationToken cancellationToken)
{
    private readonly List<Diagnostic> _diagnostics = [];

    private static IAutoLayout Layout { get; } = new GridLayout();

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
        cancellationToken.ThrowIfCancellationRequested();

        var diagram = new DiagramModel(
            new Rect(0, 0, 0, 0),
            placed,
            [.. edges.Select(Unrouted)],
            notes,
            visibility.HiddenElements(),
            model.File.Title,
            model.File.Canvas);
        var ordered = _diagnostics.OrderBy(d => d.Range.Start.Line).ThenBy(d => d.Range.Start.Character).ToList();
        return new DiagramResult(diagram, ordered, [.. edges.Select(e => e.Origin)]);
    }

    /// <summary>Until routing exists (T-0023): the edge without geometry.</summary>
    private static Edge Unrouted(DerivedEdge edge) => new(
        edge.Id,
        edge.Kind,
        edge.Source,
        edge.Target,
        [],
        0,
        new Anchor(edge.From?.Side ?? Side.Top, edge.From?.At ?? 0.5, edge.From is not null),
        new Anchor(edge.To?.Side ?? Side.Top, edge.To?.At ?? 0.5, edge.To is not null),
        [],
        edge.Member,
        edge.Draw?.Path);
}
