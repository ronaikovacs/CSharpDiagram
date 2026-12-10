namespace Csd.Core.Contracts;

/// <summary>The kind of a type added from the palette (diagram-contract 5.1, D-179, D-181): the Kind menu's kinds plus <c>enum</c>.</summary>
public enum NewTypeShape
{
    /// <summary>A class.</summary>
    Class,

    /// <summary>An <c>abstract class</c>.</summary>
    AbstractClass,

    /// <summary>A <c>static class</c>.</summary>
    StaticClass,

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
}
