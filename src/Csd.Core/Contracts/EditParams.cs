namespace Csd.Core.Contracts;

/// <summary>Parameters of <c>diagram/edit</c> (diagram-contract 6.2).</summary>
/// <param name="Uri">The document's URI.</param>
/// <param name="DocumentVersion">The document version the text belongs to.</param>
/// <param name="Text">The full document text.</param>
/// <param name="Metrics">Text metrics from the canvas.</param>
/// <param name="Edit">The canvas edit to apply.</param>
/// <param name="Settings">App settings that affect the written text.</param>
public sealed record EditParams(string Uri, int DocumentVersion, string Text, TextMetrics Metrics, CanvasEdit Edit, EditSettings Settings);
