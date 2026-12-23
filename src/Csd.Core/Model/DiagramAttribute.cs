using Csd.Core.Contracts;
using Range = Csd.Core.Contracts.Range;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Csd.Core.Model;

/// <summary>A diagram attribute (csd-syntax 4.2) with typed arguments. One nested record per attribute.</summary>
/// <param name="Syntax">The attribute in the text, for Editing.</param>
public abstract record DiagramAttribute(AttributeSyntax Syntax)
{
    /// <summary>The attribute's range in the text, for modules that do not use Roslyn (Diagram).</summary>
    public Range Source { get; init; } = new(new Contracts.Position(0, 0), new Contracts.Position(0, 0));

    /// <summary><c>Version(string)</c>: the declared format version.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Value">The version, e.g. <c>0.1</c>.</param>
    public sealed record Version(AttributeSyntax Syntax, string Value) : DiagramAttribute(Syntax);

    /// <summary><c>Title(string)</c>: the diagram title.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Text">The title.</param>
    public sealed record Title(AttributeSyntax Syntax, string Text) : DiagramAttribute(Syntax);

    /// <summary><c>Include(params string[])</c>: types taken from code.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Patterns">The patterns, e.g. <c>Shop.Orders.*</c>.</param>
    public sealed record Include(AttributeSyntax Syntax, IReadOnlyList<string> Patterns) : DiagramAttribute(Syntax);

    /// <summary><c>Exclude(params string[])</c>: types left out.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Patterns">The patterns.</param>
    public sealed record Exclude(AttributeSyntax Syntax, IReadOnlyList<string> Patterns) : DiagramAttribute(Syntax);

    /// <summary><c>Canvas(int, int)</c>: the canvas size.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Width">Width in diagram units.</param>
    /// <param name="Height">Height in diagram units.</param>
    public sealed record Canvas(AttributeSyntax Syntax, int Width, int Height) : DiagramAttribute(Syntax);

    /// <summary><c>MemberStyle(MemberStyleKind)</c>: how members are written.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Style">The style.</param>
    public sealed record MemberStyle(AttributeSyntax Syntax, MemberStyleKind Style) : DiagramAttribute(Syntax);

    /// <summary><c>ShowTypeVisibility</c>: visibility symbols in box headers.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    public sealed record ShowTypeVisibility(AttributeSyntax Syntax) : DiagramAttribute(Syntax);

    /// <summary><c>ShowTemplateBoxes</c>: type parameters in a dashed box.</summary>
    /// <param name="Syntax">The attribute as written.</param>
    public sealed record ShowTemplateBoxes(AttributeSyntax Syntax) : DiagramAttribute(Syntax);

    /// <summary><c>Position(int, int)</c>: top-left corner of a type's box.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="X">X in diagram units.</param>
    /// <param name="Y">Y in diagram units.</param>
    public sealed record Position(AttributeSyntax Syntax, int X, int Y) : DiagramAttribute(Syntax);

    /// <summary><c>Size(int, int)</c>: box size.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Width">Width in diagram units.</param>
    /// <param name="Height">Height in diagram units.</param>
    public sealed record Size(AttributeSyntax Syntax, int Width, int Height) : DiagramAttribute(Syntax);

    /// <summary><c>Collapsed</c>: only the box header is shown.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    public sealed record Collapsed(AttributeSyntax Syntax) : DiagramAttribute(Syntax);

    /// <summary><c>Color(string)</c>: box fill colour, as written.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Value">The colour, e.g. <c>#ffeecc</c> or <c>moccasin</c>.</param>
    public sealed record Color(AttributeSyntax Syntax, string Value) : DiagramAttribute(Syntax);

    /// <summary><c>Note(string, int, int)</c>: a note (free at file level, attached otherwise).</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Text">The note text.</param>
    /// <param name="X">X (absolute at file level, relative to the type's box otherwise).</param>
    /// <param name="Y">Y (absolute at file level, relative to the type's box otherwise).</param>
    public sealed record Note(AttributeSyntax Syntax, string Text, int X, int Y) : DiagramAttribute(Syntax);

    /// <summary><c>Hide</c>.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    public sealed record Hide(AttributeSyntax Syntax) : DiagramAttribute(Syntax);

    /// <summary><c>Show</c>.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    public sealed record Show(AttributeSyntax Syntax) : DiagramAttribute(Syntax);

    /// <summary><c>ShowDependencies(DependencySource)</c>.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Sources">The sources (<see cref="DependencySource.All"/> when not given).</param>
    /// <param name="SourcesGiven">True if the sources were written.</param>
    public sealed record ShowDependencies(AttributeSyntax Syntax, DependencySource Sources, bool SourcesGiven) : DiagramAttribute(Syntax);

    /// <summary><c>HideDependencies(DependencySource)</c>.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Sources">The sources (<see cref="DependencySource.All"/> when not given).</param>
    /// <param name="SourcesGiven">True if the sources were written.</param>
    public sealed record HideDependencies(AttributeSyntax Syntax, DependencySource Sources, bool SourcesGiven) : DiagramAttribute(Syntax);

    /// <summary><c>Association</c>, <c>Aggregation</c> or <c>Composition</c>.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Kind">Which of the three.</param>
    /// <param name="Multiplicity">Overrides the derived target multiplicity, or null.</param>
    /// <param name="OwnerMultiplicity">Multiplicity at the owning type's end, or null.</param>
    public sealed record EdgeKind(AttributeSyntax Syntax, AssociationKind Kind, string? Multiplicity, string? OwnerMultiplicity) : DiagramAttribute(Syntax);

    /// <summary><c>NoEdge</c>.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    public sealed record NoEdge(AttributeSyntax Syntax) : DiagramAttribute(Syntax);

    /// <summary><c>Qualifier(params string[])</c>: the names of the qualifiers of a qualified association.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Names">One name per part of the key.</param>
    public sealed record Qualifier(AttributeSyntax Syntax, IReadOnlyList<string> Names) : DiagramAttribute(Syntax);

    /// <summary><c>Label(string, int, int)</c> (format 0.1) or <c>Label(int, int)</c> (0.2): role name offset and, in 0.1, its text.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Text">The role name text (format 0.1); null: the member name.</param>
    /// <param name="X">X offset from the edge's midpoint.</param>
    /// <param name="Y">Y offset from the edge's midpoint.</param>
    public sealed record Label(AttributeSyntax Syntax, string? Text, int X, int Y) : DiagramAttribute(Syntax);

    /// <summary><c>Draw</c>: an edge route as a relative path (csd-syntax 4.7).</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Target">The target type of a type-level edge (generic or string form), or null for a member or nesting edge.</param>
    /// <param name="Path">The segment lengths as written.</param>
    public sealed record Draw(AttributeSyntax Syntax, TypeRef? Target, IReadOnlyList<int> Path) : DiagramAttribute(Syntax);

    /// <summary><c>From</c>: the anchor at the source end (csd-syntax 4.6).</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Target">The target type of a type-level edge, or null.</param>
    /// <param name="Side">The side of the box.</param>
    /// <param name="At">The point along the side, as written (0–1 expected).</param>
    public sealed record From(AttributeSyntax Syntax, TypeRef? Target, Side Side, double At) : DiagramAttribute(Syntax);

    /// <summary><c>To</c>: the anchor at the target end (csd-syntax 4.6).</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Target">The target type of a type-level edge, or null.</param>
    /// <param name="Side">The side of the box.</param>
    /// <param name="At">The point along the side, as written (0–1 expected).</param>
    public sealed record To(AttributeSyntax Syntax, TypeRef? Target, Side Side, double At) : DiagramAttribute(Syntax);

    /// <summary>A recognised diagram attribute with wrong arguments or in a wrong place; Diagram ignores it, Editing can replace it.</summary>
    /// <param name="Syntax">The attribute in the text.</param>
    /// <param name="Name">The attribute name without suffix.</param>
    /// <param name="Reason">Why it is invalid (the diagnostic message).</param>
    public sealed record Invalid(AttributeSyntax Syntax, string Name, string Reason) : DiagramAttribute(Syntax);
}
