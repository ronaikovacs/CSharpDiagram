using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;

namespace Csd.VisualStudio;

/// <summary>The extension's package. Registrations are added by the editor tasks (T-0132, T-0134).</summary>
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[Guid("5f0c2a53-0f0b-4a7e-9d0a-6f6f1f0c5d11")]
public sealed class CsdPackage : AsyncPackage
{
}
