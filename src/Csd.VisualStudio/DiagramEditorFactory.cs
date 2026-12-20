using System.Runtime.InteropServices;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.OLE.Interop;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.TextManager.Interop;
using IServiceProvider = Microsoft.VisualStudio.OLE.Interop.IServiceProvider;

namespace Csd.VisualStudio;

/// <summary>Spike: .csd as a diagram (primary and designer view) or as code, on one text buffer.</summary>
[Guid(Id)]
public sealed class DiagramEditorFactory : IVsEditorFactory
{
    public const string Id = "a2a3c1b4-5c49-4d0e-8f3a-0b7f4a1c9e21";
    private const string CodeView = "Code";
    private ServiceProvider? services;

    public int SetSite(IServiceProvider psp)
    {
        services = new ServiceProvider(psp);
        return VSConstants.S_OK;
    }

    public int Close() => VSConstants.S_OK;

    public int MapLogicalView(ref Guid rguidLogicalView, out string? pbstrPhysicalView)
    {
        pbstrPhysicalView = null;
        if (rguidLogicalView == VSConstants.LOGVIEWID_Primary || rguidLogicalView == VSConstants.LOGVIEWID_Designer)
        {
            return VSConstants.S_OK;
        }

        if (rguidLogicalView == VSConstants.LOGVIEWID_Code || rguidLogicalView == VSConstants.LOGVIEWID_TextView || rguidLogicalView == VSConstants.LOGVIEWID_Debugging)
        {
            pbstrPhysicalView = CodeView;
            return VSConstants.S_OK;
        }

        return VSConstants.E_NOTIMPL;
    }

    public int CreateEditorInstance(uint grfCreateDoc, string pszMkDocument, string pszPhysicalView, IVsHierarchy pvHier, uint itemid, IntPtr punkDocDataExisting,
        out IntPtr ppunkDocView, out IntPtr ppunkDocData, out string pbstrEditorCaption, out Guid pguidCmdUI, out int pgrfCDW)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        ppunkDocView = ppunkDocData = IntPtr.Zero;
        Probe.Log($"CreateEditorInstance view '{pszPhysicalView}' existing {punkDocDataExisting != IntPtr.Zero}");
        pbstrEditorCaption = "";
        pguidCmdUI = Guid.Empty;
        pgrfCDW = 0;
        var buffer = punkDocDataExisting == IntPtr.Zero ? Create<IVsTextLines>(typeof(VsTextBufferClass)) : Marshal.GetObjectForIUnknown(punkDocDataExisting) as IVsTextLines;
        if (buffer is null)
        {
            return VSConstants.VS_E_INCOMPATIBLEDOCDATA;
        }

        if (punkDocDataExisting == IntPtr.Zero)
        {
            ((IObjectWithSite)buffer).SetSite(services!.GetService(typeof(IServiceProvider)));
        }

        if (pszPhysicalView == CodeView)
        {
            var window = Create<IVsCodeWindow>(typeof(VsCodeWindowClass));
            ErrorHandler.ThrowOnFailure(window.SetBuffer(buffer));
            pguidCmdUI = VSConstants.GUID_TextEditorFactory;
            ppunkDocView = Marshal.GetIUnknownForObject(window);
        }
        else
        {
            pguidCmdUI = new Guid(Id);
            ppunkDocView = Marshal.GetIUnknownForObject(new DiagramPane(buffer, pszMkDocument));
        }

        ppunkDocData = Marshal.GetIUnknownForObject(buffer);
        return VSConstants.S_OK;
    }

    private T Create<T>(Type type)
        where T : class
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var registry = (ILocalRegistry)services!.GetService(typeof(SLocalRegistry));
        var iid = typeof(T).GUID;
        ErrorHandler.ThrowOnFailure(registry.CreateInstance(type.GUID, null, ref iid, (uint)CLSCTX.CLSCTX_INPROC_SERVER, out var pointer));
        try
        {
            return (T)Marshal.GetObjectForIUnknown(pointer);
        }
        finally
        {
            Marshal.Release(pointer);
        }
    }
}
