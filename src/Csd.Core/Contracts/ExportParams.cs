namespace Csd.Core.Contracts;

/// <summary>Parameters of <c>diagram/export</c> (diagram-contract 6.2; the method is added in phase 10).</summary>
/// <param name="Uri">The document's URI.</param>
/// <param name="Text">The full document text.</param>
/// <param name="Metrics">Text metrics for sizing boxes.</param>
/// <param name="Format">The export format.</param>
public sealed record ExportParams(string Uri, string Text, TextMetrics Metrics, ExportFormat Format);
