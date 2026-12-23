using System.Collections.Frozen;

namespace Csd.Core.Model;

/// <summary>The diagram attributes of csd-syntax 4.2: where each applies and whether it repeats. Editing uses it to recognise diagram attributes in text.</summary>
public static class DiagramAttributeCatalog
{
    /// <summary>The namespace of the diagram attributes (csd-syntax 4.1).</summary>
    public const string Namespace = "Csd";

    private const AttributePlacement File = AttributePlacement.File;
    private const AttributePlacement AnyType = AttributePlacement.AnyType;
    private const AttributePlacement AnyMember = AttributePlacement.AnyMember;
    private const AttributePlacement EdgeMember = AttributePlacement.Member;
    private const AttributePlacement Routed = AttributePlacement.Member | AttributePlacement.NestedType;
    private const AttributePlacement Dependencies = File | AnyType | AttributePlacement.Method | AttributePlacement.Parameter;

    /// <summary>All diagram attributes in the order of csd-syntax 4.2.</summary>
    public static IReadOnlyList<DiagramAttributeInfo> All { get; } =
    [
        new("Version", File, AttributePlacement.None, false),
        new("Title", File, AttributePlacement.None, false),
        new("Include", File, AttributePlacement.None, true),
        new("Exclude", File, AttributePlacement.None, true),
        new("Canvas", File, AttributePlacement.None, false),
        new("MemberStyle", File, AttributePlacement.None, false),
        new("ShowTypeVisibility", File, AttributePlacement.None, false),
        new("ShowTemplateBoxes", File, AttributePlacement.None, false),
        new("Position", AnyType, AttributePlacement.None, false),
        new("Size", AnyType, AttributePlacement.None, false),
        new("Collapsed", AnyType, AttributePlacement.None, false),
        new("Color", AnyType, AttributePlacement.None, false),
        new("Note", File | AnyType | AnyMember, AttributePlacement.None, true),
        new("Hide", AnyType | AnyMember, AttributePlacement.None, false),
        new("Show", AnyType | AnyMember, AttributePlacement.None, false),
        new("ShowDependencies", Dependencies, AttributePlacement.None, true),
        new("HideDependencies", Dependencies, AttributePlacement.None, true),
        new("Association", EdgeMember, AttributePlacement.None, false),
        new("Aggregation", EdgeMember, AttributePlacement.None, false),
        new("Composition", EdgeMember, AttributePlacement.None, false),
        new("NoEdge", Routed, AttributePlacement.None, false),
        new("Qualifier", EdgeMember, AttributePlacement.None, false),
        new("Label", EdgeMember, AttributePlacement.None, false),
        new("Draw", Routed, AnyType, true),
        new("From", Routed, AnyType, true),
        new("To", Routed, AnyType, true),
    ];

    private static readonly FrozenDictionary<string, DiagramAttributeInfo> ByName =
        All.ToFrozenDictionary(a => a.Name, StringComparer.Ordinal);

    /// <summary>Finds an attribute by name; the <c>Attribute</c> suffix is optional (<c>PositionAttribute</c> = <c>Position</c>).</summary>
    public static DiagramAttributeInfo? Find(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (ByName.TryGetValue(name, out var info))
        {
            return info;
        }

        const string Suffix = "Attribute";
        return name.EndsWith(Suffix, StringComparison.Ordinal) && ByName.TryGetValue(name[..^Suffix.Length], out info) ? info : null;
    }
}
