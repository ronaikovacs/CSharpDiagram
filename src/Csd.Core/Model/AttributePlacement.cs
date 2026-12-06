namespace Csd.Core.Model;

/// <summary>Where a diagram attribute may be written (csd-syntax 4.2 <i>Applies to</i>).</summary>
[Flags]
public enum AttributePlacement
{
    /// <summary>Nowhere.</summary>
    None = 0,

    /// <summary>Inside a file-level <c>[diagram: …]</c> list.</summary>
    File = 1,

    /// <summary>On a top-level type.</summary>
    Type = 2,

    /// <summary>On a nested type.</summary>
    NestedType = 4,

    /// <summary>On a field or property (the members that create association edges).</summary>
    Member = 8,

    /// <summary>On a method, constructor, indexer or operator.</summary>
    Method = 16,

    /// <summary>On an event or enum literal.</summary>
    OtherMember = 32,

    /// <summary>On a parameter.</summary>
    Parameter = 64,

    /// <summary>On a type at any depth.</summary>
    AnyType = Type | NestedType,

    /// <summary>On any member.</summary>
    AnyMember = Member | Method | OtherMember,
}
