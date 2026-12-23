namespace Csd.Core.Contracts;

/// <summary>File settings, for the Diagram Settings popup (diagram-contract 4).</summary>
/// <param name="MemberStyle">From <c>MemberStyle(…)</c>; <c>uml</c> when absent.</param>
/// <param name="Dependencies">Dependency sources shown at file level.</param>
/// <param name="ScopedDependencies">True if a type, method or parameter has its own dependency attribute.</param>
/// <param name="TemplateBoxes">True with <c>ShowTemplateBoxes</c>.</param>
/// <param name="Include">Include patterns in file order.</param>
/// <param name="Exclude">Exclude patterns in file order.</param>
public sealed record DiagramSettings(
    MemberStyle MemberStyle,
    IReadOnlyList<DependencySourceKind> Dependencies,
    bool ScopedDependencies,
    bool TemplateBoxes,
    IReadOnlyList<string> Include,
    IReadOnlyList<string> Exclude);
