using System.Diagnostics;
using System.Runtime.InteropServices;
using Csd.VisualStudio.Engine;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace Csd.VisualStudio;

/// <summary>The extension's package: owns the Output pane and one engine for all diagrams (ADR 0011).</summary>
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[ProvideOptionPage(typeof(Settings.CsdOptionsPage), "CSD", "General", 0, 0, supportsAutomation: true)]
[ProvideEditorFactory(typeof(DiagramEditorFactory), 110, TrustLevel = __VSEDITORTRUSTLEVEL.ETL_AlwaysTrusted)]
[ProvideEditorExtension(typeof(DiagramEditorFactory), ".csd", 100)]
[ProvideEditorLogicalView(typeof(DiagramEditorFactory), LogicalViewID.Designer)]
[ProvideEditorLogicalView(typeof(DiagramEditorFactory), LogicalViewID.Code)]
[ProvideEditorLogicalView(typeof(DiagramEditorFactory), LogicalViewID.TextView)]
[ProvideMenuResource("Menus.ctmenu", 1)]
// The Solution Explorer commands are shown once the package is loaded: load it in the background when a solution opens.
[ProvideAutoLoad(VSConstants.UICONTEXT.SolutionExists_string, PackageAutoLoadFlags.BackgroundLoad)]
[Guid("5f0c2a53-0f0b-4a7e-9d0a-6f6f1f0c5d11")]
public sealed class CsdPackage : AsyncPackage
{
    private OutputPane? output;
    private readonly List<DiagramPane> panes = new();
    private EngineClient? engine;

    /// <summary>The engine, started on the first request; the editor (T-0134) uses it.</summary>
    internal EngineClient Engine => engine ?? throw new InvalidOperationException("The package is not initialised.");

    internal void Log(string line) => output?.WriteLine(line);

    /// <summary>The settings for <c>diagram/edit</c>, read for each edit, so changes apply at once.</summary>
    internal Csd.Core.Contracts.EditSettings EditSettings()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return ((Settings.CsdOptionsPage)GetDialogPage(typeof(Settings.CsdOptionsPage))).ToEditSettings();
    }

    /// <summary>Called by each diagram pane when it opens and closes (UI thread).</summary>
    internal void Opened(DiagramPane pane) => panes.Add(pane);

    internal void Closed(DiagramPane pane) => panes.Remove(pane);

    /// <summary>The diagram view of the active document, if the active document is shown as a diagram.</summary>
    internal DiagramPane? ActiveDiagram()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return panes.FirstOrDefault(p => p.IsActiveDocument());
    }

    /// <summary>Restart Engine: forgets earlier exits, restarts the engine and renders every open diagram again (as VS Code).</summary>
    internal void RestartEngine()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        Engine.Restart();
        Log("engine restart requested");
        foreach (var pane in panes)
        {
            pane.RenderAgain();
        }
    }

    /// <summary>The canvas page and bundle inside the extension folder.</summary>
    internal string CanvasFolder { get; private set; } = "";

    /// <inheritdoc/>
    protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
    {
        await base.InitializeAsync(cancellationToken, progress);
        output = await OutputPane.CreateAsync(this, cancellationToken);
        Code.CsdClassifier.Log = Log;
        Code.CsdClassifier.WarmUp();
        var folder = Path.GetDirectoryName(typeof(CsdPackage).Assembly.Location)!;
        var locator = RuntimeLocator.ForMachine(VisualStudioFolder());
        engine = new EngineClient(locator.Find, Path.Combine(folder, "engine", "Csd.Engine.dll"), Log);
        CanvasFolder = Path.Combine(folder, "canvas");
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        RegisterEditorFactory(new DiagramEditorFactory(this));
        await Commands.CsdCommands.InitializeAsync(this);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            engine?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>The install folder: devenv.exe is in &lt;install&gt;\Common7\IDE.</summary>
    private static string? VisualStudioFolder()
    {
        using var process = Process.GetCurrentProcess();
        var ide = Path.GetDirectoryName(process.MainModule?.FileName);
        return ide is null ? null : Path.GetDirectoryName(Path.GetDirectoryName(ide));
    }
}
