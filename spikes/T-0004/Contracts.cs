using System.Text.Json.Serialization;

namespace Csd.Core.Contracts;

/// <summary>A point in diagram units, origin top-left.</summary>
public sealed record Point(double X, double Y);

public sealed record Rect(double X, double Y, double Width, double Height);

/// <summary>Box side for anchors (csd-syntax 4.6).</summary>
public enum Side { Top, Right, Bottom, Left }

public enum EdgeKind { Generalization, Realization, Association, Aggregation, Composition, Dependency, Nesting }

public enum TypeKind { Class, Interface, Struct, Record, RecordStruct, Enum, Delegate }

public enum EdgeEnd { From, To }

public enum LabelRole { RoleName, Multiplicity, OwnerMultiplicity }

public enum TextAnchor { Start, Middle, End }

public sealed record Anchor(Side Side, double Position, bool Fixed);

public sealed record EdgeLabel(LabelRole Role, string Text, Point Position, TextAnchor Anchor, bool Underline, bool Moved);

public sealed record Qualifier(string Text, Rect Bounds);

/// <summary>An edge between two boxes.</summary>
/// <param name="Source">Box id; the From end.</param>
/// <param name="Route">The Draw(…) path as written, if present; it starts at <c>from</c>.</param>
public sealed record Edge(
    string Id,
    EdgeKind Kind,
    string Source,
    string Target,
    IReadOnlyList<Point> Points,
    int Routed,
    Anchor From,
    Anchor To,
    IReadOnlyList<EdgeLabel> Labels,
    string? Member = null,
    IReadOnlyList<int>? Route = null,
    Qualifier? Qualifier = null);

/// <summary>What the user did on the canvas, in diagram terms.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(MoveBox), "moveBox")]
[JsonDerivedType(typeof(SetColor), "setColor")]
[JsonDerivedType(typeof(RerouteEdge), "rerouteEdge")]
[JsonDerivedType(typeof(SetAnchor), "setAnchor")]
[JsonDerivedType(typeof(Batch), "batch")]
public abstract record CanvasEdit;

public sealed record MoveBox(string Box, double X, double Y) : CanvasEdit;

/// <summary>Sets the fill colour; absent <c>color</c> removes it.</summary>
public sealed record SetColor(string Box, string? Color = null) : CanvasEdit;

public sealed record RerouteEdge(string Edge, IReadOnlyList<Point> Points) : CanvasEdit;

public sealed record SetAnchor(string Edge, EdgeEnd End, Side Side, double Position) : CanvasEdit;

/// <summary>Several edits as one undo step.</summary>
public sealed record Batch(IReadOnlyList<CanvasEdit> Edits) : CanvasEdit;

/// <summary>Host → canvas messages (discriminator <c>type</c>).</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ModelMessage), "model")]
[JsonDerivedType(typeof(SelectMessage), "select")]
public abstract record HostToCanvas;

public sealed record ModelMessage(int DocumentVersion, IReadOnlyList<Edge> Edges) : HostToCanvas;

public sealed record SelectMessage(string Id) : HostToCanvas;
