using System.Reflection;

namespace Csd.Core;

/// <summary>
/// Anchor for the Csd.Core assembly, used by architecture tests and tools.
/// </summary>
/// <remarks>
/// Modules live in sub-namespaces: Contracts, Model, Diagram, Editing, Conversion, Export and Service.
/// See docs/architecture.md for the dependency rules between them.
/// </remarks>
public static class CsdCore
{
    /// <summary>The Csd.Core assembly.</summary>
    public static Assembly Assembly => typeof(CsdCore).Assembly;
}
