namespace Csd.Core.Contracts;

/// <summary>Result of <c>diagram/edit</c> (diagram-contract 6.2).</summary>
/// <param name="DocumentVersion">Echoed; the edits apply to this version's text.</param>
/// <param name="Edits">Non-overlapping text edits, sorted by position.</param>
/// <param name="Renamed">Ids changed by <c>renameMember</c> / <c>editMember</c>: the member, its edge, its notes.</param>
/// <param name="Added">Ids of new elements (<c>addMember</c>: the member and its edge).</param>
public sealed record EditResult(int DocumentVersion, IReadOnlyList<TextEdit> Edits, IReadOnlyList<RenamedId>? Renamed = null, IReadOnlyList<string>? Added = null);
