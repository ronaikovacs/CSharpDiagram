namespace Csd.Core.Contracts;

/// <summary>An id changed by <c>renameMember</c> (diagram-contract 6.2).</summary>
/// <param name="From">The old id.</param>
/// <param name="To">The new id.</param>
public sealed record RenamedId(string From, string To);
