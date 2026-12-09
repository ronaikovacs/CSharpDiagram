namespace Csd.Core.Contracts;

/// <summary>A type's kind as offered by the Kind menu (diagram-contract 4.1, D-103).</summary>
public enum TypeShape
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
}
