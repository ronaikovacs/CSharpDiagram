using Csd.Core.Contracts;

namespace Csd.Core.Diagram;

/// <summary>The result of <see cref="DiagramBuilder.Build"/>.</summary>
/// <param name="Model">The diagram (diagram-contract 4).</param>
/// <param name="Diagnostics">Diagram's own diagnostics (CSD0100–0199); Service merges them with the model's.</param>
/// <param name="Origins">One entry per edge of <paramref name="Model"/>, in the same order: where the edge's attributes live in the text.</param>
public sealed record DiagramResult(DiagramModel Model, IReadOnlyList<Diagnostic> Diagnostics, IReadOnlyList<EdgeOrigin> Origins);
