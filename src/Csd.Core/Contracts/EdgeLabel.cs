namespace Csd.Core.Contracts;

/// <summary>A text label at an edge end (diagram-contract 4.2).</summary>
/// <param name="Role">What the label shows.</param>
/// <param name="Text">The label text.</param>
/// <param name="Position">Absolute position of the text baseline start.</param>
/// <param name="Anchor">How the text is aligned at <c>position</c>.</param>
/// <param name="Underline">True for a static member.</param>
/// <param name="Moved">Role name only: true if <c>Label(…)</c> sets its position.</param>
public sealed record EdgeLabel(LabelRole Role, string Text, Point Position, TextAnchor Anchor, bool Underline, bool Moved);
