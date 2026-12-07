namespace Csd.Core.Contracts;

/// <summary>Result of <c>csd/addTypes</c> and <c>csd/update</c> (diagram-contract 6.2).</summary>
/// <param name="DocumentVersion">Echoed; the edits apply to this version's text.</param>
/// <param name="Edits">Non-overlapping text edits, sorted by position; empty when nothing changes.</param>
/// <param name="Diagnostics">Problems in the sources (warnings) and notes such as "nothing to add" (information).</param>
public sealed record ConvertResult(int DocumentVersion, IReadOnlyList<TextEdit> Edits, IReadOnlyList<Diagnostic> Diagnostics);
