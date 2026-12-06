namespace Csd.Core.Editing.Internal;

/// <summary>Where an attribute is written: the file, a type or a member, by id so it survives a fresh parse.</summary>
internal abstract record Owner
{
    public sealed record File : Owner;

    public sealed record Type(string Id) : Owner;

    public sealed record Member(string TypeId, string Id) : Owner;

    public static Owner FileLevel { get; } = new File();
}
