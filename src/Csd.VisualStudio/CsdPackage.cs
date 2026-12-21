using System.Diagnostics;
using System.Runtime.InteropServices;
using Csd.VisualStudio.Engine;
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
[Guid("5f0c2a53-0f0b-4a7e-9d0a-6f6f1f0c5d11")]
public sealed class CsdPackage : AsyncPackage
{
    private OutputPane? output;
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
