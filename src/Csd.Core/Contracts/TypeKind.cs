namespace Csd.Core.Contracts;

/// <summary>The kind of type a box shows (diagram-contract 4.1).</summary>
public enum TypeKind
{
    /// <summary>A class.</summary>
    Class,

    /// <summary>An interface.</summary>
    Interface,

    /// <summary>A struct.</summary>
    Struct,

    /// <summary>A record class.</summary>
    Record,

    /// <summary>A record struct.</summary>
    RecordStruct,

    /// <summary>An enum.</summary>
    Enum,

    /// <summary>A delegate.</summary>
    Delegate,
}
