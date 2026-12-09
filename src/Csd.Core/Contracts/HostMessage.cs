using System.Text.Json.Serialization;

namespace Csd.Core.Contracts;

/// <summary>A message from the host to the canvas, sent with <c>postMessage</c> (diagram-contract 7.1).</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ModelMessage), "model")]
[JsonDerivedType(typeof(EditRejectedMessage), "editRejected")]
[JsonDerivedType(typeof(SelectMessage), "select")]
[JsonDerivedType(typeof(ThemeMessage), "theme")]
[JsonDerivedType(typeof(RenamedMessage), "renamed")]
public abstract record HostMessage;

/// <summary>A new render result. Without <c>model</c>, the canvas keeps the last model, greyed out, and shows the errors.</summary>
/// <param name="DocumentVersion">The document version that was rendered.</param>
/// <param name="Diagnostics">Problems in the text.</param>
/// <param name="Model">The diagram, if the text could be read.</param>
public sealed record ModelMessage(int DocumentVersion, IReadOnlyList<Diagnostic> Diagnostics, DiagramModel? Model = null) : HostMessage;

/// <summary>The last edit was not applied; the canvas drops its provisional state.</summary>
/// <param name="Reason">Why the edit was rejected.</param>
/// <param name="Message">Details for the user.</param>
public sealed record EditRejectedMessage(RejectReason Reason, string? Message = null) : HostMessage;

/// <summary>Select elements, e.g. after "Reveal in Diagram" from the code view.</summary>
/// <param name="Ids">Box, edge, member or note ids.</param>
public sealed record SelectMessage(IReadOnlyList<string> Ids) : HostMessage;

/// <summary>The editor theme changed. The contract carries no colours: the canvas styles itself with the host's theme.</summary>
/// <param name="Kind">The kind of theme.</param>
public sealed record ThemeMessage(ThemeKind Kind) : HostMessage;

/// <summary>Ids changed by the last edit (diagram-contract 7.1, D-110); the canvas replaces them in its selection.</summary>
/// <param name="Ids">Old and new ids.</param>
public sealed record RenamedMessage(IReadOnlyList<RenamedId> Ids) : HostMessage;
