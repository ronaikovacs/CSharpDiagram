using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Threading;

namespace Csd.VisualStudio;

/// <summary>The extension's package (spike).</summary>
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[ProvideAutoLoad(UIContextGuids80.NoSolution, PackageAutoLoadFlags.BackgroundLoad)]
[ProvideEditorFactory(typeof(DiagramEditorFactory), 110, TrustLevel = __VSEDITORTRUSTLEVEL.ETL_AlwaysTrusted)]
[ProvideEditorExtension(typeof(DiagramEditorFactory), ".csd", 100)]
[ProvideEditorLogicalView(typeof(DiagramEditorFactory), LogicalViewID.Designer)]
[ProvideEditorLogicalView(typeof(DiagramEditorFactory), LogicalViewID.Code)]
[ProvideEditorLogicalView(typeof(DiagramEditorFactory), LogicalViewID.TextView)]
[Guid("5f0c2a53-0f0b-4a7e-9d0a-6f6f1f0c5d11")]
public sealed class CsdPackage : AsyncPackage
{
    private static readonly AsyncLazy<EngineClient> Engine = new(StartEngineAsync, ThreadHelper.JoinableTaskFactory);

    public static string Folder { get; } = Path.GetDirectoryName(typeof(CsdPackage).Assembly.Location)!;

    public static Task<EngineClient> EngineAsync() => Engine.GetValueAsync();

    /// <inheritdoc/>
    protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
    {
        Probe.Log("package initializing");
        await Probe.GuardAsync("initialize", async () =>
        {
            await base.InitializeAsync(cancellationToken, progress);
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            RegisterEditorFactory(new DiagramEditorFactory());
        });
        Probe.Log("package loaded");
        _ = JoinableTaskFactory.RunAsync(() => Probe.RunAsync(this));
    }

    private static async Task<EngineClient> StartEngineAsync()
    {
        await TaskScheduler.Default;
        // Only Visual Studio's own copy here: the case without an installed .NET 10 (ADR 0012 step 2).
        var ide = AppDomain.CurrentDomain.BaseDirectory;
        var dotnet = Path.GetFullPath(Path.Combine(ide, "..", "..", "dotnet", "net10.0", "runtime", "dotnet.exe"));
        Probe.Log($"starting the engine with {dotnet}");
        var client = await EngineClient.StartAsync(dotnet, Path.Combine(Folder, "engine", "Csd.Engine.dll"), line => Probe.Log("engine: " + line));
        Probe.Log("engine initialized");
        return client;
    }
}
