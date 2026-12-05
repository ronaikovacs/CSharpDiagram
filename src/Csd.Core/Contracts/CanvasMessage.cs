using System.Text.Json.Serialization;

namespace Csd.Core.Contracts;

/// <summary>A message from the canvas to the host, sent with <c>postMessage</c> (diagram-contract 7.2).</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ReadyMessage), "ready")]
[JsonDerivedType(typeof(MetricsChangedMessage), "metricsChanged")]
[JsonDerivedType(typeof(EditMessage), "edit")]
[JsonDerivedType(typeof(OpenAsCodeMessage), "openAsCode")]
[JsonDerivedType(typeof(ExportMessage), "export")]
public abstract record CanvasMessage;

/// <summary>The canvas is loaded; the host replies with <c>model</c>.</summary>
/// <param name="Metrics">Text metrics measured with the real font.</param>
public sealed record ReadyMessage(TextMetrics Metrics) : CanvasMessage;

/// <summary>Font or zoom-independent metrics changed, e.g. through settings.</summary>
/// <param name="Metrics">The new text metrics.</param>
public sealed record MetricsChangedMessage(TextMetrics Metrics) : CanvasMessage;

/// <summary>Apply a canvas edit (diagram-contract 2.3).</summary>
/// <param name="DocumentVersion">The document version the canvas showed when the gesture ended.</param>
/// <param name="Edit">The edit.</param>
public sealed record EditMessage(int DocumentVersion, CanvasEdit Edit) : CanvasMessage;

/// <summary>Reopen the document in the text editor, optionally at a range (e.g. "Go to Code" on a member).</summary>
/// <param name="Range">Where to place the cursor.</param>
public sealed record OpenAsCodeMessage(Range? Range = null) : CanvasMessage;

/// <summary>Export; the host asks for a file name and calls <c>diagram/export</c>.</summary>
/// <param name="Format">The export format.</param>
public sealed record ExportMessage(ExportFormat Format) : CanvasMessage;
