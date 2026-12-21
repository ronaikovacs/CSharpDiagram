using System.Diagnostics;
using System.Runtime.InteropServices;
using Csd.VisualStudio.Engine;
using Microsoft.VisualStudio.Shell;

namespace Csd.VisualStudio;

/// <summary>The extension's package: owns the Output pane and one engine for all diagrams (ADR 0011).</summary>
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[Guid("5f0c2a53-0f0b-4a7e-9d0a-6f6f1f0c5d11")]
public sealed class CsdPackage : AsyncPackage
{
    private OutputPane? output;
    private EngineClient? engine;

    /// <summary>The engine, started on the first request; the editor (T-0134) uses it.</summary>
    internal EngineClient Engine => engine ?? throw new InvalidOperationException("The package is not initialised.");

    internal void Log(string line) => output?.WriteLine(line);

    /// <inheritdoc/>
    protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
    {
        await base.InitializeAsync(cancellationToken, progress);
        output = await OutputPane.CreateAsync(this, cancellationToken);
        var folder = Path.GetDirectoryName(typeof(CsdPackage).Assembly.Location)!;
        var locator = RuntimeLocator.ForMachine(VisualStudioFolder());
        engine = new EngineClient(locator.Find, Path.Combine(folder, "engine", "Csd.Engine.dll"), Log);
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
