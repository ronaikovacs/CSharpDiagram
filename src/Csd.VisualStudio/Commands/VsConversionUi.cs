using System.Text;
using Csd.Core.Contracts;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.ComponentModelHost;
using Microsoft.VisualStudio.Editor;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.TextManager.Interop;

namespace Csd.VisualStudio.Commands;

/// <summary>Visual Studio for the conversion commands (Adapter, T-0142): solution, open documents, dialogs, project, messages.</summary>
internal sealed class VsConversionUi : IConversionUi, IDiagramUi
{
    private readonly CsdPackage package;

    public VsConversionUi(CsdPackage package) => this.package = package;

    public string? SolutionFolder
    {
        get
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            return package.Service<SVsSolution, IVsSolution>() is { } solution
                && solution.GetSolutionInfo(out var folder, out _, out _) == VSConstants.S_OK
                && !string.IsNullOrEmpty(folder) ? folder : null;
        }
    }

    public string SourceRoot(string csdPath)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var folder = SolutionFolder;
        return folder is not null && csdPath.StartsWith(folder.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase) ? folder : Path.GetDirectoryName(csdPath)!;
    }

    public IReadOnlyDictionary<string, string> OpenTexts()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var texts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var document in new RunningDocumentTable(package))
        {
            var moniker = document.Moniker ?? "";
            // Virtual or generated documents may have monikers that are no paths.
            if (CommandRules.IsCs(moniker) && moniker.IndexOfAny(Path.GetInvalidPathChars()) < 0 && Path.IsPathRooted(moniker) && Buffer(document.DocData) is { } buffer)
            {
                texts[Path.GetFullPath(moniker)] = buffer.CurrentSnapshot.GetText();
            }
        }

        return texts;
    }

    public string? ActiveDiagram()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return package.ActiveDiagram()?.FilePath;
    }

    public IReadOnlyList<string> OpenDiagrams()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return package.OpenDiagrams();
    }

    public OpenDocument? Document(string csdPath)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return Find(csdPath) is { } buffer ? new OpenDocument(buffer.CurrentSnapshot.GetText(), buffer.CurrentSnapshot.Version.VersionNumber) : null;
    }

    public async Task<bool> ApplyEditsAsync(string csdPath, int version, IReadOnlyList<TextEdit> edits)
    {
        await package.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (Find(csdPath) is not { } buffer || buffer.CurrentSnapshot.Version.VersionNumber != version)
        {
            return false;
        }

        // One ITextEdit: one undo step (as the diagram's own edits, diagram-contract 2.3 step 5).
        var snapshot = buffer.CurrentSnapshot;
        using var edit = buffer.CreateEdit();
        foreach (var e in edits)
        {
            int Offset(Position p) => snapshot.GetLineFromLineNumber(p.Line).Start.Position + p.Character;
            if (!edit.Replace(Span.FromBounds(Offset(e.Range.Start), Offset(e.Range.End)), e.NewText))
            {
                throw new InvalidOperationException("Visual Studio did not apply the edits (is the file read-only?)");
            }
        }

        if (edit.HasFailedChanges)
        {
            throw new InvalidOperationException("Visual Studio did not apply the edits (is the file read-only?)");
        }

        edit.Apply();
        return !edit.Canceled;
    }

    public string? SaveFile(string title, string defaultPath)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = title,
            InitialDirectory = Path.GetDirectoryName(defaultPath),
            FileName = Path.GetFileName(defaultPath),
            Filter = "CSD diagram (*.csd)|*.csd",
            DefaultExt = ".csd",
            AddExtension = true,
            OverwritePrompt = true,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public int? PickOne(string title, IReadOnlyList<PickItem> items) => PickDialog.One(title, items);

    public TextMetrics? Metrics(string csdPath)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return package.DiagramsOf(csdPath).Select(p => p.Metrics).FirstOrDefault(m => m is not null);
    }

    public string? SaveExport(string title, string defaultPath, string filterName, string extension)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = title,
            InitialDirectory = Path.GetDirectoryName(defaultPath),
            FileName = Path.GetFileName(defaultPath),
            Filter = $"{filterName} (*.{extension})|*.{extension}",
            DefaultExt = "." + extension,
            AddExtension = true,
            OverwritePrompt = true,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public void WriteFile(string path, string text)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        File.WriteAllText(path, text, new UTF8Encoding(false));
    }

    public void CopyToClipboard(string text)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        // Another program may hold the clipboard for a moment (CLIPBRD_E_CANT_OPEN): try a few times.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                System.Windows.Clipboard.SetText(text);
                return;
            }
            catch (System.Runtime.InteropServices.COMException) when (attempt < 5)
            {
                Thread.Sleep(50);
            }
            catch (System.Runtime.InteropServices.COMException error)
            {
                throw new InvalidOperationException("the clipboard is in use by another program; try again", error);
            }
        }
    }

    public void ShowInDiagram(string csdPath, IReadOnlyList<string> ids)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        VsShellUtilities.OpenDocument(package, csdPath, VSConstants.LOGVIEWID_Designer, out _, out _, out var frame);
        frame?.Show();
        if (ids.Count > 0)
        {
            foreach (var pane in package.DiagramsOf(csdPath))
            {
                pane.Select(ids);
            }
        }
    }

    public IReadOnlyList<int>? PickMany(string title, IReadOnlyList<PickItem> items) => PickDialog.Many(title, items);

    public bool CreateFile(string path, string text)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text, new UTF8Encoding(false));
        return AddToProject(path);
    }

    /// <summary>
    /// Adds a written file to the project whose folder it is in, wherever the .csd is (B-0002). An SDK-style project (CPS)
    /// includes the file by its folder; an older project needs it added. <c>false</c> if that failed.
    /// </summary>
    private bool AddToProject(string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var projects = ProjectFiles();
        if (Conversion.OwningProject(projects.Keys, path) is not { } owner)
        {
            return true;
        }

        var project = projects[owner];
        if (project.IsCapabilityMatch("CPS") || project is not IVsProject vsProject || IsMember(project, vsProject, path))
        {
            return true;
        }

        try
        {
            // AddFromFile keeps the file where it is and adds the folders above it; IVsProject.AddItem on the root node need not.
            if (project.GetProperty(VSConstants.VSITEMID_ROOT, (int)__VSHPROPID.VSHPROPID_ExtObject, out var automation) == VSConstants.S_OK
                && automation is EnvDTE.Project { ProjectItems: { } items })
            {
                items.AddFromFile(path);
                return true;
            }

            package.Log($"{path}: not added to {owner}: the project has no automation object");
        }
        catch (Exception error) when (error is System.Runtime.InteropServices.COMException or ArgumentException or InvalidOperationException or NotImplementedException
            or IOException or UnauthorizedAccessException)
        {
            package.Log($"{path}: not added to {owner}: {error.Message}");
        }

        return false;
    }

    /// <summary>
    /// Whether the project includes the file. A non-member item (a file that only lies in the project's folder,
    /// greyed under Show All Files) does not count.
    /// </summary>
    private static bool IsMember(IVsHierarchy hierarchy, IVsProject project, string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return project.IsDocumentInProject(path, out var found, new VSDOCUMENTPRIORITY[1], out var item) == VSConstants.S_OK && found != 0
            && !(hierarchy.GetProperty(item, (int)__VSHPROPID.VSHPROPID_IsNonMemberItem, out var nonMember) == VSConstants.S_OK && nonMember is true);
    }

    /// <summary>
    /// The path of a project's file (<c>*proj</c>), or <c>null</c> for a solution folder and the like.
    /// Not from GetCanonicalName: an older C# project gives its folder there (B-0002).
    /// </summary>
    internal static string? ProjectFile(IVsHierarchy hierarchy)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return hierarchy is IVsProject project && project.GetMkDocument(VSConstants.VSITEMID_ROOT, out var file) == VSConstants.S_OK
            && file is not null && file.EndsWith("proj", StringComparison.OrdinalIgnoreCase) ? file : null;
    }

    /// <summary>The solution's loaded projects by project file.</summary>
    private Dictionary<string, IVsHierarchy> ProjectFiles()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var projects = new Dictionary<string, IVsHierarchy>(StringComparer.OrdinalIgnoreCase);
        var all = Guid.Empty;
        if (package.Service<SVsSolution, IVsSolution>() is not { } solution
            || solution.GetProjectEnum((uint)__VSENUMPROJFLAGS.EPF_LOADEDINSOLUTION, ref all, out var hierarchies) != VSConstants.S_OK)
        {
            return projects;
        }

        var next = new IVsHierarchy[1];
        while (hierarchies.Next(1, next, out var fetched) == VSConstants.S_OK && fetched == 1)
        {
            if (ProjectFile(next[0]) is { } file)
            {
                projects[file] = next[0];
            }
        }

        return projects;
    }

    public void OpenDiagram(string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        VsShellUtilities.OpenDocument(package, path);
    }

    public string? PickFolder(string title, string start)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (package.Service<SVsUIShell, IVsUIShell>() is not { } shell)
        {
            return null;
        }

        const int MaxPath = 260;
        var buffer = System.Runtime.InteropServices.Marshal.AllocCoTaskMem((MaxPath + 1) * 2);
        try
        {
            ErrorHandler.ThrowOnFailure(shell.GetDialogOwnerHwnd(out var owner));
            var info = new VSBROWSEINFOW[]
            {
                new() { lStructSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(VSBROWSEINFOW)), pwzDlgTitle = title, pwzInitialDir = start, nMaxDirName = MaxPath, pwzDirName = buffer, hwndOwner = owner },
            };
            var hr = shell.GetDirectoryViaBrowseDlg(info);
            if (hr == VSConstants.OLE_E_PROMPTSAVECANCELLED)
            {
                return null;
            }

            ErrorHandler.ThrowOnFailure(hr);
            return System.Runtime.InteropServices.Marshal.PtrToStringUni(buffer);
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FreeCoTaskMem(buffer);
        }
    }

    public bool Confirm(string question)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        // IDOK = 1; the second button (Cancel) is the default, so Enter never overwrites.
        return VsShellUtilities.ShowMessageBox(package, question, "CSD", OLEMSGICON.OLEMSGICON_WARNING, OLEMSGBUTTON.OLEMSGBUTTON_OKCANCEL, OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_SECOND) == 1;
    }

    public void Progress(string? text)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (package.Service<SVsStatusbar, IVsStatusbar>() is { } bar)
        {
            bar.SetText(text ?? "");
        }
    }

    public void Info(string message)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        Show(message, OLEMSGICON.OLEMSGICON_INFO);
    }

    public void Warning(string message)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        Show(message, OLEMSGICON.OLEMSGICON_WARNING);
    }

    private void Show(string message, OLEMSGICON icon)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        package.Log(message);
        VsShellUtilities.ShowMessageBox(package, message, "CSD", icon, OLEMSGBUTTON.OLEMSGBUTTON_OK, OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST);
    }

    private ITextBuffer? Find(string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var table = new RunningDocumentTable(package);
        return Buffer(table.FindDocument(path));
    }

    private ITextBuffer? Buffer(object? docData)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return docData is IVsTextLines lines && package.Service<SComponentModel, IComponentModel>() is { } mef
            ? mef.GetService<IVsEditorAdaptersFactoryService>().GetDocumentBuffer(lines)
            : null;
    }
}
