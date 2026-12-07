using Csd.Core.Contracts;

namespace Csd.Core.Conversion;

/// <summary>Result of <see cref="CsdUpdater"/>: the text edits for the <c>.csd</c>, or <see cref="Unreadable"/>.</summary>
/// <param name="Edits">Non-overlapping text edits, sorted by position; empty when nothing changes.</param>
/// <param name="Diagnostics">Problems in the sources and notes such as "nothing to add".</param>
/// <param name="Unreadable">The <c>.csd</c> has syntax errors that break the tree; nothing was done.</param>
public sealed record ConversionOutcome(IReadOnlyList<TextEdit> Edits, IReadOnlyList<Diagnostic> Diagnostics, bool Unreadable = false);
