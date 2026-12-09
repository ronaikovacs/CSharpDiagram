namespace Csd.Core.Contracts;

/// <summary>A member's multiplicity as set from the diagram (diagram-contract 5.2, D-102).</summary>
public enum Multiplicity
{
    /// <summary><c>1</c>: the element type without <c>?</c>.</summary>
    One,

    /// <summary><c>0..1</c>: the element type with <c>?</c>.</summary>
    ZeroOrOne,

    /// <summary><c>*</c>: an array or collection.</summary>
    Many,
}
