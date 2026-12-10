using Csd.Core.Contracts;

namespace Csd.Core.Editing;

/// <summary>The result of <see cref="EditApplier.Apply"/>.</summary>
/// <param name="Edits">Non-overlapping text edits against the original text, sorted by position; empty when <paramref name="Error"/> is set.</param>
/// <param name="Error">Why the edit could not be applied, or null.</param>
/// <param name="Renamed">Ids changed by <c>renameMember</c> (D-110), or null.</param>
/// <param name="Added">Ids of new members and their edges (<c>addMember</c>, D-153), or null.</param>
public sealed record EditOutcome(IReadOnlyList<TextEdit> Edits, EditError? Error = null, IReadOnlyList<RenamedId>? Renamed = null, IReadOnlyList<string>? Added = null);
