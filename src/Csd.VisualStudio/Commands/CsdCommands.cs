using System.ComponentModel.Design;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace Csd.VisualStudio.Commands;

/// <summary>
/// The CSD commands of CsdCommands.vsct (T-0141): one <see cref="OleMenuCommand"/> each (Command pattern), shown by <see cref="CommandRules"/>.
/// Reads Solution Explorer's selection and the active document; the work itself is done by the package, the diagram pane and the engine.
/// </summary>
internal sealed class CsdCommands
{
    public static readonly Guid CommandSet = new("9b1d7e0a-3c55-4f0e-8a2b-1d6c0f4e7a21");

    /// <summary>The persistence slot of Solution Explorer (StandardToolWindows.SolutionExplorer).</summary>
    private static readonly Guid SolutionExplorer = new("3AE79031-E1BC-11D0-8F78-00A0C9110057");

    private readonly CsdPackage package;
    private readonly IVsMonitorSelection selection;
    private CommandContext? cached;
    private int cachedAt;
    private IVsHierarchy? selectedProject;

    private CsdCommands(CsdPackage package, IVsMonitorSelection selection)
    {
        this.package = package;
        this.selection = selection;
    }

    public static async Task InitializeAsync(CsdPackage package)
    {
        await package.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);
        var menus = (OleMenuCommandService?)await package.GetServiceAsync(typeof(IMenuCommandService)) ?? throw new InvalidOperationException("No menu command service.");
        var selection = (IVsMonitorSelection?)await package.GetServiceAsync(typeof(SVsShellMonitorSelection)) ?? throw new InvalidOperationException("No selection service.");
        var commands = new CsdCommands(package, selection);
        foreach (CsdCommand command in Enum.GetValues(typeof(CsdCommand)))
        {
            var menuCommand = new OleMenuCommand((_, _) => commands.Execute(command), new CommandID(CommandSet, (int)command));
            menuCommand.BeforeQueryStatus += (sender, _) => commands.Query((OleMenuCommand)sender, command);
            menus.AddCommand(menuCommand);
        }
    }

    private void Query(OleMenuCommand menuCommand, CsdCommand command)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        bool visible;
        try
        {
            visible = command == CsdCommand.RestartEngine || CommandRules.Visible(command, Context());
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // A menu query must never throw: the shell would blame the package.
            package.Log($"{command}: {error.Message}");
            visible = false;
        }

        menuCommand.Visible = visible;
        menuCommand.Enabled = visible;
    }

    private void Execute(CsdCommand command)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            Run(command);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            package.Log($"{command} failed: {error}");
        }
    }

    private void Run(CsdCommand command)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        switch (command)
        {
            case CsdCommand.RestartEngine:
                package.RestartEngine();
                break;
            case CsdCommand.OpenAsCode:
                package.ActiveDiagram()?.OpenAsCode(null);
                break;
            case CsdCommand.ArrangeAll:
                package.ActiveDiagram()?.ArrangeAll();
                break;
            case CsdCommand.CreateCsd:
            {
                var context = ReadContext();
                var project = selectedProject;
                package.RunCommand("Create .csd", () => package.Conversion(project).CreateAsync(context.Selection));
                break;
            }

            case CsdCommand.AddToDiagram:
            {
                var context = ReadContext();
                package.RunCommand("Add to Diagram", () => package.Conversion(null).AddToDiagramAsync(context.Selection));
                break;
            }

            case CsdCommand.UpdateFromCode:
            {
                var csd = ActiveCsd();
                package.RunCommand("Update from Code", () => package.Conversion(null).UpdateFromCodeAsync(csd));
                break;
            }

            case CsdCommand.GenerateSkeleton:
            {
                // From Solution Explorer: the selected .csd; else the active diagram or .csd code view.
                var context = ReadContext();
                var csd = context.SolutionExplorerActive ? context.Selection.FirstOrDefault()?.Path
                    : package.ActiveDiagram()?.FilePath ?? (ActiveDocumentPath() is { } path && CommandRules.IsCsd(path) ? path : null);
                var project = selectedProject ?? (csd is null ? null : package.ProjectOf(csd));
                package.RunCommand("Generate C# Skeleton", () => package.Conversion(project).GenerateSkeletonAsync(csd));
                break;
            }

            case CsdCommand.ExportSvg or CsdCommand.ExportMermaid:
            {
                var csd = ActiveCsd();
                var format = command == CsdCommand.ExportSvg ? Csd.Core.Contracts.ExportFormat.Svg : Csd.Core.Contracts.ExportFormat.Mermaid;
                package.RunCommand(command == CsdCommand.ExportSvg ? "Export as SVG" : "Export as Mermaid", () => package.Diagram().ExportAsync(csd, format));
                break;
            }

            case CsdCommand.RevealInDiagram:
            {
                if (ActiveDocumentPath() is { } csd && CommandRules.IsCsd(csd))
                {
                    if (Caret() is { } caret)
                    {
                        package.RunCommand("Reveal in Diagram", () => package.Diagram().RevealAsync(csd, caret));
                    }
                    else
                    {
                        package.Log("Reveal in Diagram: no caret in the code view.");
                    }
                }

                break;
            }
        }
    }

    /// <summary>The active diagram, else the .csd open as code.</summary>
    private string? ActiveCsd()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return package.ActiveDiagram()?.FilePath ?? (ActiveDocumentPath() is { } path && CommandRules.IsCsd(path) ? path : null);
    }

    /// <summary>
    /// The caret of the active document's code view (its last active view, so split views count), line and character 0-based.
    /// Clamped to the line: with virtual space the caret can be past its end.
    /// </summary>
    private Csd.Core.Contracts.Position? Caret()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (selection.GetCurrentElementValue((uint)VSConstants.VSSELELEMID.SEID_DocumentFrame, out var value) != VSConstants.S_OK
            || value is not IVsWindowFrame frame
            || frame.GetProperty((int)__VSFPROPID.VSFPROPID_DocView, out var docView) != VSConstants.S_OK
            || docView is not Microsoft.VisualStudio.TextManager.Interop.IVsCodeWindow codeWindow
            || codeWindow.GetLastActiveView(out var view) != VSConstants.S_OK
            || view is null
            || view.GetCaretPos(out var line, out var column) != VSConstants.S_OK)
        {
            return null;
        }

        if (view.GetBuffer(out var lines) == VSConstants.S_OK && lines.GetLengthOfLine(line, out var length) == VSConstants.S_OK)
        {
            column = Math.Min(column, length);
        }

        return new Csd.Core.Contracts.Position(line, column);
    }

    /// <summary>One context for all queries of one menu opening (they come within milliseconds of each other).</summary>
    private CommandContext Context()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var now = Environment.TickCount;
        if (cached is null || unchecked(now - cachedAt) > 200)
        {
            cached = ReadContext();
            cachedAt = now;
        }

        return cached;
    }

    private CommandContext ReadContext()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        selectedProject = null;
        var explorer = selection.GetCurrentElementValue((uint)VSConstants.VSSELELEMID.SEID_WindowFrame, out var window) == VSConstants.S_OK
            && window is IVsWindowFrame frame
            && frame.GetGuidProperty((int)__VSFPROPID.VSFPROPID_GuidPersistenceSlot, out var slot) == VSConstants.S_OK
            && slot == SolutionExplorer;
        var diagram = package.ActiveDiagram() is not null;
        var code = !diagram && ActiveDocumentPath() is { } path && CommandRules.IsCsd(path);
        return new CommandContext(explorer ? SelectedNodes() : Array.Empty<SelectedNode>(), explorer, diagram, code);
    }

    private string? ActiveDocumentPath()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return selection.GetCurrentElementValue((uint)VSConstants.VSSELELEMID.SEID_DocumentFrame, out var value) == VSConstants.S_OK
            && value is IVsWindowFrame frame
            && frame.GetProperty((int)__VSFPROPID.VSFPROPID_pszMkDocument, out var document) == VSConstants.S_OK
            ? document as string
            : null;
    }

    /// <summary>Solution Explorer's selected nodes; the solution, solution folders, references and other nodes without a file are <see cref="NodeKind.Other"/>.</summary>
    private List<SelectedNode> SelectedNodes()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var nodes = new List<SelectedNode>();
        selectedProject = null;
        var hierarchyPointer = IntPtr.Zero;
        var containerPointer = IntPtr.Zero;
        try
        {
            if (selection.GetCurrentSelection(out hierarchyPointer, out var item, out var multi, out containerPointer) != VSConstants.S_OK)
            {
                return nodes;
            }

            if (multi is not null)
            {
                multi.GetSelectionInfo(out var count, out _);
                var items = new VSITEMSELECTION[count];
                multi.GetSelectedItems(0, count, items);
                nodes.AddRange(items.Select(i => Node(i.pHier, i.itemid)));
                selectedProject = items.Select(i => i.pHier).FirstOrDefault(h => h is not null and not IVsSolution);
            }
            else if (hierarchyPointer != IntPtr.Zero && Marshal.GetObjectForIUnknown(hierarchyPointer) is IVsHierarchy hierarchy)
            {
                nodes.Add(Node(hierarchy, item));
                selectedProject = hierarchy as IVsSolution is null ? hierarchy : null;
            }
        }
        finally
        {
            if (hierarchyPointer != IntPtr.Zero)
            {
                Marshal.Release(hierarchyPointer);
            }

            if (containerPointer != IntPtr.Zero)
            {
                Marshal.Release(containerPointer);
            }
        }

        return nodes;
    }

    private static SelectedNode Node(IVsHierarchy? hierarchy, uint item)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var other = new SelectedNode("", NodeKind.Other);
        if (hierarchy is null or IVsSolution || hierarchy.GetCanonicalName(item, out var name) != VSConstants.S_OK || string.IsNullOrEmpty(name) || name.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathRooted(name))
        {
            return other;
        }

        if (item == VSConstants.VSITEMID_ROOT)
        {
            // A project file; a solution (.sln, .slnx) or a solution folder is not a project.
            return name.EndsWith("proj", StringComparison.OrdinalIgnoreCase) ? new SelectedNode(name, NodeKind.Project) : other;
        }

        // Source files without touching the disk; anything else is a folder if it is one.
        if (CommandRules.IsCs(name) || CommandRules.IsCsd(name))
        {
            return new SelectedNode(name, NodeKind.File);
        }

        return Directory.Exists(name) ? new SelectedNode(name.TrimEnd('\\'), NodeKind.Folder) : new SelectedNode(name, NodeKind.File);
    }
}
