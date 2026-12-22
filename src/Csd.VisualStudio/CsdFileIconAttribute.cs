using Microsoft.VisualStudio.Shell;

namespace Csd.VisualStudio;

/// <summary>Registers the icon of .csd files in Solution Explorer and on document tabs: the image in Images/Csd.imagemanifest (T-0150).</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class CsdFileIconAttribute : RegistrationAttribute
{
    private const string FileKey = @"ShellFileAssociations\.csd";

    /// <summary>The image's GUID and ID, as in Images/Csd.imagemanifest.</summary>
    private const string Moniker = "8c1f6d0e-3b52-4f5b-9a57-2f0c4f7b6e21:1";

    public override void Register(RegistrationContext context)
    {
        using var key = context.CreateKey(FileKey);
        key.SetValue("DefaultIconMoniker", Moniker);
    }

    public override void Unregister(RegistrationContext context) => context.RemoveKey(FileKey);
}
