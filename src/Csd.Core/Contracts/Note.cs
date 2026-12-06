namespace Csd.Core.Contracts;

/// <summary>A note (diagram-contract 4.3).</summary>
/// <param name="Id">Note id (diagram-contract 3.2).</param>
/// <param name="Text">The note text; may contain line breaks.</param>
/// <param name="Bounds">Absolute bounds.</param>
/// <param name="Owner">"file", a box id or a member id.</param>
/// <param name="Connector">Dashed line from the owner's border (first point) to the note's border (last point); absent for file notes.</param>
public sealed record Note(string Id, string Text, Rect Bounds, string Owner, IReadOnlyList<Point>? Connector = null);
