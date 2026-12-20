using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace Csd.VisualStudio;

/// <summary>The extension's package. Spike: loads at startup and writes a probe file if CSD_SPIKE_PROBE names one.</summary>
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[ProvideAutoLoad(UIContextGuids80.NoSolution, PackageAutoLoadFlags.BackgroundLoad)]
[Guid("5f0c2a53-0f0b-4a7e-9d0a-6f6f1f0c5d11")]
public sealed class CsdPackage : AsyncPackage
{
    /// <inheritdoc/>
    protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
    {
        await base.InitializeAsync(cancellationToken, progress);
        if (Environment.GetEnvironmentVariable("CSD_SPIKE_PROBE") is { Length: > 0 } probe)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(new Csd.Core.Contracts.Point(1.5, 2), Csd.Core.Contracts.ContractJson.Options);
            File.WriteAllText(probe, $"loaded; contract {json}; System.Text.Json {typeof(System.Text.Json.JsonSerializer).Assembly.GetName().Version}");
        }
    }
}
