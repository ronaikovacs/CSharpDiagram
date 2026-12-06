namespace Csd.Core.Model;

/// <summary>One diagram attribute of csd-syntax 4.2, as listed by <see cref="DiagramAttributeCatalog"/>.</summary>
/// <param name="Name">The attribute name without the <c>Attribute</c> suffix, e.g. <c>Draw</c>.</param>
/// <param name="Placement">Where the attribute may be written (for <c>Draw</c>, <c>From</c>, <c>To</c>: the form without a target).</param>
/// <param name="TargetPlacement">Where the form with a target type (<c>Draw&lt;T&gt;</c>, <c>Draw("T", …)</c>) may be written; <see cref="AttributePlacement.None"/> if there is none.</param>
/// <param name="Repeatable">True if one element may carry it more than once (for target forms: once per target).</param>
public sealed record DiagramAttributeInfo(string Name, AttributePlacement Placement, AttributePlacement TargetPlacement, bool Repeatable);
