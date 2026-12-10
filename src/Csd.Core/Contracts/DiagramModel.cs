namespace Csd.Core.Contracts;

/// <summary>Everything the canvas draws for one document (diagram-contract 4).</summary>
/// <param name="Bounds">Extent of everything drawn.</param>
/// <param name="Boxes">One box per visible type.</param>
/// <param name="Edges">Relationships between boxes.</param>
/// <param name="Notes">Notes from <c>Note(…)</c> attributes.</param>
/// <param name="Hidden">Hidden types and members, for a "show hidden elements" menu.</param>
/// <param name="Settings">File settings, for the Diagram Settings popup.</param>
/// <param name="Title">Diagram title from <c>Title(…)</c>.</param>
/// <param name="Canvas">Fixed canvas size from <c>Canvas(…)</c>; otherwise the canvas grows to fit.</param>
/// <param name="TypeNames">Type names declared or used in the file, sorted, for the member form (D-147).</param>
public sealed record DiagramModel(
    Rect Bounds,
    IReadOnlyList<Box> Boxes,
    IReadOnlyList<Edge> Edges,
    IReadOnlyList<Note> Notes,
    IReadOnlyList<HiddenElement> Hidden,
    DiagramSettings Settings,
    string? Title = null,
    CanvasSize? Canvas = null,
    IReadOnlyList<string>? TypeNames = null);
