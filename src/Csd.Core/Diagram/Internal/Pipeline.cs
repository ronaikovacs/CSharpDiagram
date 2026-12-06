using Csd.Core.Contracts;
using Csd.Core.Model;
using Diagnostic = Csd.Core.Contracts.Diagnostic;

namespace Csd.Core.Diagram.Internal;

/// <summary>Runs the steps of the 04 contract in order and collects their diagnostics.</summary>
internal sealed class Pipeline(CsdModel model, TextMetrics metrics, CancellationToken cancellationToken)
{
    private readonly List<Diagnostic> _diagnostics = [];

    public DiagramResult Run()
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = metrics;
        var visibility = new VisibilityResolver(model, _diagnostics);

        var diagram = new DiagramModel(
            new Rect(0, 0, 0, 0),
            [],
            [],
            [],
            visibility.HiddenElements(),
            model.File.Title,
            model.File.Canvas);
        return new DiagramResult(diagram, _diagnostics, []);
    }
}
