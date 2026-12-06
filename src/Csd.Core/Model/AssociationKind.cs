namespace Csd.Core.Model;

/// <summary>The kind of a member edge set by <c>Association</c>, <c>Aggregation</c> or <c>Composition</c> (csd-syntax 4.3).</summary>
public enum AssociationKind
{
    /// <summary>Plain association.</summary>
    Association,

    /// <summary>Aggregation (hollow diamond).</summary>
    Aggregation,

    /// <summary>Composition (filled diamond).</summary>
    Composition,
}
