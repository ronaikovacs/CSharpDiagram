namespace Csd.Core.Contracts;

/// <summary>Parameters of <c>diagram/render</c> (diagram-contract 6.2).</summary>
/// <param name="Uri">The document's URI.</param>
/// <param name="DocumentVersion">The document version the text belongs to.</param>
/// <param name="Text">The full document text.</param>
/// <param name="Metrics">Text metrics from the canvas.</param>
public sealed record RenderParams(string Uri, int DocumentVersion, string Text, TextMetrics Metrics);
