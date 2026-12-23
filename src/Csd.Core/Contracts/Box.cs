namespace Csd.Core.Contracts;

/// <summary>A type drawn as a box (diagram-contract 4.1).</summary>
/// <param name="Id">Type id (diagram-contract 3.2).</param>
/// <param name="Kind">The kind of type.</param>
/// <param name="Header">The header text and style.</param>
/// <param name="Bounds">Position and size; always set, also for auto-placed boxes.</param>
/// <param name="Positioned">True if the file has <c>Position(…)</c> for this type.</param>
/// <param name="Sized">True if the file has <c>Size(…)</c>.</param>
/// <param name="Collapsed">True if the box shows only its header.</param>
/// <param name="Compartments">In drawing order; empty compartments are omitted.</param>
/// <param name="Source">The declaration, for "Go to Code".</param>
/// <param name="Access">As written, or the C# default.</param>
/// <param name="Fill">Normalized CSS colour from <c>Color(…)</c>.</param>
/// <param name="Doc">Doc comment summary as plain text, for tooltips.</param>
/// <param name="Shape">The kind as offered by the Kind menu; absent for enums and delegates.</param>
/// <param name="MemberKinds">The member kinds <c>addMember</c> accepts for this type; absent: none.</param>
/// <param name="References">Simple names of the types this type names (base list, member and parameter types) that the file does not declare; absent: none (T-0112).</param>
/// <param name="TypeParameters">The type parameters in order; absent for a type that is not generic.</param>
/// <param name="Template">With <c>ShowTemplateBoxes</c>: the dashed box of a generic type; its name in the header is then without the type parameters.</param>
public sealed record Box(
    string Id,
    TypeKind Kind,
    BoxHeader Header,
    Rect Bounds,
    bool Positioned,
    bool Sized,
    bool Collapsed,
    IReadOnlyList<Compartment> Compartments,
    Range Source,
    Access Access,
    string? Fill = null,
    string? Doc = null,
    TypeShape? Shape = null,
    IReadOnlyList<MemberSpecKind>? MemberKinds = null,
    IReadOnlyList<string>? References = null,
    IReadOnlyList<TypeParameter>? TypeParameters = null,
    TemplateBox? Template = null);
