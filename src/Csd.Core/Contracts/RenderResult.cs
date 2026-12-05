namespace Csd.Core.Contracts;

/// <summary>Result of <c>diagram/render</c> (diagram-contract 6.2).</summary>
/// <param name="DocumentVersion">Echoed from the request.</param>
/// <param name="Diagnostics">Syntax errors, warnings and info messages (diagram-contract 6.3).</param>
/// <param name="Model">The diagram; absent if the text cannot be read at all.</param>
public sealed record RenderResult(int DocumentVersion, IReadOnlyList<Diagnostic> Diagnostics, DiagramModel? Model = null);
