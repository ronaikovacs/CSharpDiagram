namespace Csd.VisualStudio.Commands;

/// <summary>The CSD commands (one per VS Code command, T-0141); the numbers are the ids in CsdCommands.vsct.</summary>
public enum CsdCommand
{
    CreateCsd = 0x0100,
    AddToDiagram = 0x0101,
    UpdateFromCode = 0x0102,
    GenerateSkeleton = 0x0103,
    OpenAsCode = 0x0104,
    RevealInDiagram = 0x0105,
    RestartEngine = 0x0106,
    ExportSvg = 0x0107,
    ExportMermaid = 0x0108,
    ArrangeAll = 0x0109,
}

/// <summary>What a Solution Explorer node is.</summary>
public enum NodeKind
{
    File,
    Folder,
    Project,

    /// <summary>Anything else: the solution, references, nodes without a file.</summary>
    Other,
}

/// <summary>One selected Solution Explorer node: its full path (for a project, the project file).</summary>
public sealed record SelectedNode(string Path, NodeKind Kind);

/// <summary>Where a command was asked for: Solution Explorer's selection, or the active document.</summary>
public sealed record CommandContext(IReadOnlyList<SelectedNode> Selection, bool SolutionExplorerActive, bool DiagramActive, bool CsdCodeActive)
{
    public static readonly CommandContext None = new(Array.Empty<SelectedNode>(), false, false, false);
}

/// <summary>
/// When each command is shown: the Visual Studio counterpart of the VS Code extension's <c>when</c> clauses (package.json menus).
/// Pure, so it is tested without Visual Studio.
/// </summary>
public static class CommandRules
{
    public static bool Visible(CsdCommand command, CommandContext context)
    {
        var explorer = context.SolutionExplorerActive;
        var sources = explorer && context.Selection.Count > 0 && context.Selection.All(n => n.Kind is NodeKind.Folder or NodeKind.Project || (n.Kind == NodeKind.File && IsCs(n.Path)));
        var csdDocument = context.DiagramActive || context.CsdCodeActive;
        return command switch
        {
            CsdCommand.CreateCsd or CsdCommand.AddToDiagram => sources,
            CsdCommand.GenerateSkeleton => explorer
                ? context.Selection.Count == 1 && context.Selection[0].Kind == NodeKind.File && IsCsd(context.Selection[0].Path)
                : csdDocument,
            CsdCommand.UpdateFromCode or CsdCommand.ExportSvg or CsdCommand.ExportMermaid => !explorer && csdDocument,
            CsdCommand.OpenAsCode or CsdCommand.ArrangeAll => !explorer && context.DiagramActive,
            CsdCommand.RevealInDiagram => !explorer && context.CsdCodeActive,
            CsdCommand.RestartEngine => true,
            _ => false,
        };
    }

    public static bool IsCs(string path) => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);

    public static bool IsCsd(string path) => path.EndsWith(".csd", StringComparison.OrdinalIgnoreCase);
}
