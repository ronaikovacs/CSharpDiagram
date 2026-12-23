using System.Text.Json.Serialization;

namespace Csd.Core.Contracts;

/// <summary>
/// What the user did on the canvas, in diagram terms; the engine decides which attributes to write (diagram-contract 5).
/// All coordinates are absolute diagram units; the engine rounds them to whole units (diagram-contract 5.1).
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(MoveBoxEdit), "moveBox")]
[JsonDerivedType(typeof(ResizeBoxEdit), "resizeBox")]
[JsonDerivedType(typeof(ResetSizeEdit), "resetSize")]
[JsonDerivedType(typeof(SetCollapsedEdit), "setCollapsed")]
[JsonDerivedType(typeof(SetColorEdit), "setColor")]
[JsonDerivedType(typeof(RerouteEdgeEdit), "rerouteEdge")]
[JsonDerivedType(typeof(ResetRouteEdit), "resetRoute")]
[JsonDerivedType(typeof(SetAnchorEdit), "setAnchor")]
[JsonDerivedType(typeof(ResetAnchorEdit), "resetAnchor")]
[JsonDerivedType(typeof(MoveLabelEdit), "moveLabel")]
[JsonDerivedType(typeof(SetEdgeKindEdit), "setEdgeKind")]
[JsonDerivedType(typeof(AddNoteEdit), "addNote")]
[JsonDerivedType(typeof(MoveNoteEdit), "moveNote")]
[JsonDerivedType(typeof(SetNoteTextEdit), "setNoteText")]
[JsonDerivedType(typeof(DeleteNoteEdit), "deleteNote")]
[JsonDerivedType(typeof(HideEdit), "hide")]
[JsonDerivedType(typeof(ShowEdit), "show")]
[JsonDerivedType(typeof(SetTitleEdit), "setTitle")]
[JsonDerivedType(typeof(SetMemberStyleEdit), "setMemberStyle")]
[JsonDerivedType(typeof(SetTemplateBoxesEdit), "setTemplateBoxes")]
[JsonDerivedType(typeof(SetDependenciesEdit), "setDependencies")]
[JsonDerivedType(typeof(SetScopeEdit), "setScope")]
[JsonDerivedType(typeof(RenameMemberEdit), "renameMember")]
[JsonDerivedType(typeof(SetMultiplicityEdit), "setMultiplicity")]
[JsonDerivedType(typeof(SetQualifierEdit), "setQualifier")]
[JsonDerivedType(typeof(SetAccessEdit), "setAccess")]
[JsonDerivedType(typeof(SetTypeKindEdit), "setTypeKind")]
[JsonDerivedType(typeof(AddMemberEdit), "addMember")]
[JsonDerivedType(typeof(EditMemberEdit), "editMember")]
[JsonDerivedType(typeof(DeleteMemberEdit), "deleteMember")]
[JsonDerivedType(typeof(AddBaseTypeEdit), "addBaseType")]
[JsonDerivedType(typeof(AddTypeEdit), "addType")]
[JsonDerivedType(typeof(DeleteTypeEdit), "deleteType")]
[JsonDerivedType(typeof(RemoveBaseTypeEdit), "removeBaseType")]
[JsonDerivedType(typeof(RenameTypeEdit), "renameType")]
[JsonDerivedType(typeof(SetTypeParametersEdit), "setTypeParameters")]
[JsonDerivedType(typeof(ArrangeEdit), "arrange")]
[JsonDerivedType(typeof(BatchEdit), "batch")]
public abstract record CanvasEdit;

/// <summary>Move a box; writes <c>Position</c>.</summary>
/// <param name="Box">Type id of the box.</param>
/// <param name="X">New left edge.</param>
/// <param name="Y">New top edge.</param>
public sealed record MoveBoxEdit(string Box, double X, double Y) : CanvasEdit;

/// <summary>Resize a box; writes <c>Size</c>.</summary>
/// <param name="Box">Type id of the box.</param>
/// <param name="Width">New width.</param>
/// <param name="Height">New height.</param>
public sealed record ResizeBoxEdit(string Box, double Width, double Height) : CanvasEdit;

/// <summary>Return a box to its automatic size; removes <c>Size</c>.</summary>
/// <param name="Box">Type id of the box.</param>
public sealed record ResetSizeEdit(string Box) : CanvasEdit;

/// <summary>Collapse or expand a box; adds or removes <c>Collapsed</c>.</summary>
/// <param name="Box">Type id of the box.</param>
/// <param name="Collapsed">True to show only the header.</param>
public sealed record SetCollapsedEdit(string Box, bool Collapsed) : CanvasEdit;

/// <summary>Set or remove a box's fill colour; writes <c>Color</c>.</summary>
/// <param name="Box">Type id of the box.</param>
/// <param name="Color">CSS colour; absent removes <c>Color</c>.</param>
public sealed record SetColorEdit(string Box, string? Color = null) : CanvasEdit;

/// <summary>Reroute an edge; writes <c>Draw</c> and <c>From</c>, and <c>To</c> when needed (diagram-contract 5.1).</summary>
/// <param name="Edge">Edge id.</param>
/// <param name="Points">The user's orthogonal polyline from the source anchor to the target anchor, as last drawn.</param>
public sealed record RerouteEdgeEdit(string Edge, IReadOnlyList<Point> Points) : CanvasEdit;

/// <summary>Return an edge to automatic routing; removes <c>Draw</c>.</summary>
/// <param name="Edge">Edge id.</param>
public sealed record ResetRouteEdit(string Edge) : CanvasEdit;

/// <summary>Fix an edge end on a side of its box; writes <c>From</c> or <c>To</c>.</summary>
/// <param name="Edge">Edge id.</param>
/// <param name="End">Which end.</param>
/// <param name="Side">The side of the box.</param>
/// <param name="Position">0..1 along the side.</param>
public sealed record SetAnchorEdit(string Edge, AnchorEnd End, Side Side, double Position) : CanvasEdit;

/// <summary>Return an edge end to its automatic anchor; removes <c>From</c> or <c>To</c>.</summary>
/// <param name="Edge">Edge id.</param>
/// <param name="End">Which end.</param>
public sealed record ResetAnchorEdit(string Edge, AnchorEnd End) : CanvasEdit;

/// <summary>Move an edge's role name; writes <c>Label</c>.</summary>
/// <param name="Edge">Edge id.</param>
/// <param name="X">New x of the role name's text baseline start (as <see cref="EdgeLabel.Position"/>).</param>
/// <param name="Y">New y of the role name's text baseline start.</param>
public sealed record MoveLabelEdit(string Edge, double X, double Y) : CanvasEdit;

/// <summary>Change the kind of a member edge (diagram-contract 5.2).</summary>
/// <param name="Edge">Edge id.</param>
/// <param name="EdgeKind">The new kind; <c>none</c> shows the member in its compartment instead.</param>
public sealed record SetEdgeKindEdit(string Edge, MemberEdgeKind EdgeKind) : CanvasEdit;

/// <summary>Add a note; writes <c>Note</c>.</summary>
/// <param name="Owner">"file", a type id or a member id.</param>
/// <param name="Text">The note text.</param>
/// <param name="X">Left edge of the note.</param>
/// <param name="Y">Top edge of the note.</param>
public sealed record AddNoteEdit(string Owner, string Text, double X, double Y) : CanvasEdit;

/// <summary>Move a note; rewrites its <c>Note</c>.</summary>
/// <param name="Note">Note id.</param>
/// <param name="X">New left edge.</param>
/// <param name="Y">New top edge.</param>
public sealed record MoveNoteEdit(string Note, double X, double Y) : CanvasEdit;

/// <summary>Change a note's text; rewrites its <c>Note</c>.</summary>
/// <param name="Note">Note id.</param>
/// <param name="Text">The new text.</param>
public sealed record SetNoteTextEdit(string Note, string Text) : CanvasEdit;

/// <summary>Delete a note; removes its <c>Note</c>.</summary>
/// <param name="Note">Note id.</param>
public sealed record DeleteNoteEdit(string Note) : CanvasEdit;

/// <summary>Hide a type or member; writes <c>Hide</c>.</summary>
/// <param name="Element">Type or member id.</param>
public sealed record HideEdit(string Element) : CanvasEdit;

/// <summary>Show a hidden type or member; removes <c>Hide</c> or adds <c>Show</c>.</summary>
/// <param name="Element">Type or member id.</param>
public sealed record ShowEdit(string Element) : CanvasEdit;

/// <summary>Several edits as one undo step, applied in order against the original text (diagram-contract 5.2).</summary>
/// <param name="Edits">The edits.</param>
public sealed record BatchEdit(IReadOnlyList<CanvasEdit> Edits) : CanvasEdit;

/// <summary>Set or remove the diagram title; writes <c>Title</c> (diagram-contract 5.2).</summary>
/// <param name="Title">The title; absent or empty removes <c>Title</c>.</param>
public sealed record SetTitleEdit(string? Title = null) : CanvasEdit;

/// <summary>Set how members are written; writes <c>MemberStyle</c>, <c>uml</c> removes it.</summary>
/// <param name="Style">The member style.</param>
public sealed record SetMemberStyleEdit(MemberStyle Style) : CanvasEdit;

/// <summary>Draws generic types with a dashed template box or not (<c>ShowTemplateBoxes</c>).</summary>
/// <param name="Shown">False removes the setting.</param>
public sealed record SetTemplateBoxesEdit(bool Shown) : CanvasEdit;

/// <summary>Set the dependency sources shown at file level; writes <c>ShowDependencies</c> (D-104).</summary>
/// <param name="Sources">The sources; empty removes the file-level dependency attributes.</param>
public sealed record SetDependenciesEdit(IReadOnlyList<DependencySourceKind> Sources) : CanvasEdit;

/// <summary>Set the patterns for Update from Code; writes <c>Include</c> and <c>Exclude</c>.</summary>
/// <param name="Include">Include patterns; empty removes <c>Include</c>.</param>
/// <param name="Exclude">Exclude patterns; empty removes <c>Exclude</c>.</param>
public sealed record SetScopeEdit(IReadOnlyList<string> Include, IReadOnlyList<string> Exclude) : CanvasEdit;

/// <summary>Rename a field, property or event (D-101, D-111).</summary>
/// <param name="Member">Member id.</param>
/// <param name="Name">The new C# identifier.</param>
public sealed record RenameMemberEdit(string Member, string Name) : CanvasEdit;

/// <summary>Change a member's multiplicity by rewriting its C# type (D-102, D-108).</summary>
/// <param name="Member">Member id.</param>
/// <param name="Multiplicity">The new multiplicity.</param>
public sealed record SetMultiplicityEdit(string Member, Multiplicity Multiplicity) : CanvasEdit;

/// <summary>Change, add or remove the qualifiers of a member's association by rewriting its C# type (T-0162).</summary>
/// <param name="Member">Member id.</param>
/// <param name="Qualifiers">The qualifiers in order; empty removes them.</param>
public sealed record SetQualifierEdit(string Member, IReadOnlyList<QualifierPart> Qualifiers) : CanvasEdit;

/// <summary>Change the C# access modifiers of a type or member (D-107).</summary>
/// <param name="Element">Type or member id.</param>
/// <param name="Access"><c>public</c>, <c>private</c>, <c>protected</c> or <c>internal</c>.</param>
public sealed record SetAccessEdit(string Element, Access Access) : CanvasEdit;

/// <summary>Change a type's keyword and <c>abstract</c> / <c>static</c> modifiers (D-103).</summary>
/// <param name="Box">Type id.</param>
/// <param name="Shape">The new kind.</param>
public sealed record SetTypeKindEdit(string Box, TypeShape Shape) : CanvasEdit;

/// <summary>Add a member to a type (D-145–D-148).</summary>
/// <param name="Box">Type id.</param>
/// <param name="Member">The new member.</param>
/// <param name="EdgeKind">Aggregation or composition also writes the kind attribute; association writes none; never <c>none</c>.</param>
public sealed record AddMemberEdit(string Box, MemberSpec Member, MemberEdgeKind? EdgeKind = null) : CanvasEdit;

/// <summary>Rewrite a member's declaration from a spec (D-149).</summary>
/// <param name="Member">Member id.</param>
/// <param name="Spec">The member as it should be.</param>
public sealed record EditMemberEdit(string Member, MemberSpec Spec) : CanvasEdit;

/// <summary>Remove a member's declaration (D-149).</summary>
/// <param name="Member">Member id.</param>
public sealed record DeleteMemberEdit(string Member) : CanvasEdit;

/// <summary>Add a type to another type's base list (D-152).</summary>
/// <param name="Box">Type id of the derived type.</param>
/// <param name="Base">Type id of the base class or interface.</param>
public sealed record AddBaseTypeEdit(string Box, string Base) : CanvasEdit;

/// <summary>Add an empty <c>public</c> type with <c>Position</c> at the given point (D-179, D-180).</summary>
/// <param name="Shape">The kind of the new type.</param>
/// <param name="Name">The type's C# identifier.</param>
/// <param name="X">Left edge of the new box.</param>
/// <param name="Y">Top edge of the new box.</param>
public sealed record AddTypeEdit(NewTypeShape Shape, string Name, double X, double Y) : CanvasEdit;

/// <summary>Remove a type, and remove it from the other types' base lists (D-177, D-178).</summary>
/// <param name="Box">Type id.</param>
public sealed record DeleteTypeEdit(string Box) : CanvasEdit;

/// <summary>Rename a type and every reference to it in the file (D-183).</summary>
/// <param name="Box">Type id.</param>
/// <param name="Name">The new C# identifier.</param>
public sealed record RenameTypeEdit(string Box, string Name) : CanvasEdit;

/// <summary>Adds, renames and removes the type parameters of a type and changes their constraints; references to it follow.</summary>
/// <param name="Box">Type id.</param>
/// <param name="Parameters">All type parameters it has afterwards: the kept ones in their order, then new ones; empty: not generic.</param>
public sealed record SetTypeParametersEdit(string Box, IReadOnlyList<TypeParameterChange> Parameters) : CanvasEdit;

/// <summary>Remove the base-list entry a generalization or realization edge is drawn for (D-177).</summary>
/// <param name="Edge">Id of the generalization or realization edge.</param>
public sealed record RemoveBaseTypeEdit(string Edge) : CanvasEdit;

/// <summary>
/// Lay out boxes in layers, base types above derived types (T-0110, ADR 0010): writes <c>Position</c> for each and resets
/// <c>Draw</c>, <c>From</c> and <c>To</c> of the lines touching them (D-193). The arranged boxes keep the top-left corner of
/// their bounds (D-194).
/// </summary>
/// <param name="Boxes">Type ids of the boxes to arrange; absent: every visible box.</param>
public sealed record ArrangeEdit(IReadOnlyList<string>? Boxes = null) : CanvasEdit;
