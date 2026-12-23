using Csd.Core.Contracts;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Csd.Core.Model;

/// <summary>Values from the file-level <c>[diagram: …]</c> lists (csd-syntax 4.2 <i>File</i>); the last one wins.</summary>
/// <param name="Version">The declared format version, or null.</param>
/// <param name="Title">The diagram title, or null.</param>
/// <param name="Include">Include patterns, from all <c>Include</c> attributes in order.</param>
/// <param name="Exclude">Exclude patterns, from all <c>Exclude</c> attributes in order.</param>
/// <param name="Canvas">The fixed canvas size, or null.</param>
/// <param name="MemberStyle">How members are written in boxes.</param>
/// <param name="ShowTypeVisibility">True if visibility symbols are shown in box headers.</param>
/// <param name="ShowTemplateBoxes">True if type parameters are drawn in a dashed box.</param>
/// <param name="Attributes">All file-level diagram attributes in file order (notes and dependency settings included), for Diagram and Editing.</param>
/// <param name="Lists">The file-level <c>[diagram: …]</c> attribute lists, for Editing.</param>
public sealed record FileSettings(
    string? Version,
    string? Title,
    IReadOnlyList<string> Include,
    IReadOnlyList<string> Exclude,
    CanvasSize? Canvas,
    MemberStyleKind MemberStyle,
    bool ShowTypeVisibility,
    bool ShowTemplateBoxes,
    IReadOnlyList<DiagramAttribute> Attributes,
    IReadOnlyList<AttributeListSyntax> Lists)
{
    /// <summary>The format the file is read as: its supported <c>Version</c>, else the current one (csd-syntax 4.2).</summary>
    public string Format => Version is { } v && FormatVersion.Supported.Contains(v) ? v : FormatVersion.Current;

    /// <summary>Settings of a file without <c>[diagram: …]</c> lists.</summary>
    public static FileSettings Empty { get; } = new(null, null, [], [], null, MemberStyleKind.Uml, false, false, [], []);
}
