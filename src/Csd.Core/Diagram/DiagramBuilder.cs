using Csd.Core.Contracts;
using Csd.Core.Diagram.Internal;
using Csd.Core.Model;

namespace Csd.Core.Diagram;

/// <summary>Turns a <see cref="CsdModel"/> into a <see cref="DiagramModel"/> with complete geometry (Facade over the internal pipeline).</summary>
public static class DiagramBuilder
{
    /// <summary>Builds the diagram. Deterministic: the same model and metrics always give the same result.</summary>
    /// <param name="model">The parsed file.</param>
    /// <param name="metrics">Text metrics from the canvas, or <see cref="TextMetrics.Default"/>.</param>
    /// <param name="cancellationToken">Cancels a stale render.</param>
    public static DiagramResult Build(CsdModel model, TextMetrics metrics, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(metrics);
        cancellationToken.ThrowIfCancellationRequested();
        return BuildCache.GetOrBuild(model, metrics, () => new Pipeline(model, metrics, cancellationToken).Run());
    }
}
