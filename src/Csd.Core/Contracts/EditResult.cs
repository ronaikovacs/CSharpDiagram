namespace Csd.Core.Contracts;

/// <summary>Result of <c>diagram/edit</c> (diagram-contract 6.2).</summary>
/// <param name="DocumentVersion">Echoed; the edits apply to this version's text.</param>
/// <param name="Edits">Non-overlapping text edits, sorted by position.</param>
public sealed record EditResult(int DocumentVersion, IReadOnlyList<TextEdit> Edits);
