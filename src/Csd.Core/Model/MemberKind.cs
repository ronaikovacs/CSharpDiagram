namespace Csd.Core.Model;

/// <summary>The kind of a member (csd-syntax 3.2).</summary>
public enum MemberKind
{
    /// <summary>A field.</summary>
    Field,

    /// <summary>A property.</summary>
    Property,

    /// <summary>A method (also a delegate's <c>Invoke</c>).</summary>
    Method,

    /// <summary>A constructor.</summary>
    Constructor,

    /// <summary>An event.</summary>
    Event,

    /// <summary>An indexer.</summary>
    Indexer,

    /// <summary>An operator, e.g. <c>operator +</c>.</summary>
    Operator,

    /// <summary>An implicit or explicit conversion operator.</summary>
    ConversionOperator,

    /// <summary>An enum literal.</summary>
    EnumLiteral,
}
