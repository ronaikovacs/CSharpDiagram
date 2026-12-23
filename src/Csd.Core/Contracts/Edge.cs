namespace Csd.Core.Contracts;

/// <summary>A relationship drawn as an orthogonal polyline (diagram-contract 4.2).</summary>
/// <param name="Id">Edge id (diagram-contract 3.2).</param>
/// <param name="Kind">The kind of relationship.</param>
/// <param name="Source">Box id of the From end.</param>
/// <param name="Target">Box id of the To end.</param>
/// <param name="Points">Absolute polyline; first point on the source box, last on the target box.</param>
/// <param name="Routed">How many leading points come from From + Draw(…): the anchor plus one per Draw number; 0 = fully automatic.</param>
/// <param name="From">The anchor at the source box.</param>
/// <param name="To">The anchor at the target box.</param>
/// <param name="Labels">Role names and multiplicities.</param>
/// <param name="Member">Member id, for member edges.</param>
/// <param name="Route">The Draw(…) path as written, if present; it starts at <c>from</c>.</param>
/// <param name="Qualifier">The qualifier box of a qualified association.</param>
/// <param name="Access">Member edges: the member's access.</param>
/// <param name="CanSetMultiplicity">Member edges: true if <c>setMultiplicity</c> applies; with a qualifier only to 0..1 and *.</param>
/// <param name="Spec">Member edges: the member as the member form shows it.</param>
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
    Qualifier? Qualifier = null,
    Access? Access = null,
    bool? CanSetMultiplicity = null,
    MemberSpec? Spec = null);
