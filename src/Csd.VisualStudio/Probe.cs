using System.Diagnostics;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.TextManager.Interop;
using Microsoft.Web.WebView2.Core;

namespace Csd.VisualStudio;

/// <summary>Spike: a scripted check inside Visual Studio; results go to the file in CSD_SPIKE_PROBE, written last.</summary>
internal static class Probe
{
    private static readonly List<string> Lines = [];
    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    public static string? File { get; } = Environment.GetEnvironmentVariable("CSD_SPIKE_PROBE");

    public static void Log(string line)
    {
        lock (Lines)
        {
            Lines.Add($"{Clock.ElapsedMilliseconds,6} {line}");
            if (!string.IsNullOrEmpty(File))
            {
                System.IO.File.AppendAllText(File + ".log", Lines[Lines.Count - 1] + "\r\n");
            }
        }
    }

    public static async Task GuardAsync(string what, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception e)
        {
            Log($"FAILED {what}: {e}");
        }
    }

    public static async Task RunAsync(AsyncPackage package)
    {
        if (string.IsNullOrEmpty(File))
        {
            return;
        }

        await GuardAsync("scenario", () => ScenarioAsync(package));
        lock (Lines)
        {
            System.IO.File.WriteAllLines(File + ".tmp", Lines);
        }

        System.IO.File.Move(File + ".tmp", File);
    }

    private static async Task<bool> UntilAsync(string what, Func<bool> condition, int seconds = 30)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed.TotalSeconds < seconds)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            if (condition())
            {
                Log($"ok   {what}");
                return true;
            }

            await Task.Delay(50);
        }

        Log($"FAIL {what}");
        return false;
    }

    private static async Task ScenarioAsync(AsyncPackage package)
    {
        if (!await UntilAsync("diagram editor opened", () => DiagramPane.Last is not null, 60) || !await UntilAsync("first model sent", () => DiagramPane.Last!.Models > 0, 60))
        {
            return;
        }

        var pane = DiagramPane.Last!;
        var core = pane.View.CoreWebView2;
        async Task<string> JsAsync(string script)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            return await core.ExecuteScriptAsync(script);
        }

        Log("svg elements: " + await JsAsync("document.querySelectorAll('svg *').length"));
        Log("background: " + await JsAsync("getComputedStyle(document.documentElement).getPropertyValue('--vscode-editor-background')"));
        var before = pane.Buffer.CurrentSnapshot.GetText();
        Log($"content type {pane.Buffer.ContentType.TypeName}; dirty {Dirty(pane)}; can undo {pane.History.CanUndo}");
        var models = pane.Models;
        var box = pane.FirstBox;
        await JsAsync($"chrome.webview.postMessage({{type:'edit',documentVersion:1,edit:{{kind:'moveBox',box:'{box}',x:400,y:300}}}})");
        if (!await UntilAsync($"edit of {box} changed the buffer", () => pane.Buffer.CurrentSnapshot.GetText() != before, 10))
        {
            Log("engine said: " + pane.LastError);
            return;
        }

        await UntilAsync("new model after the edit", () => pane.Models > models, 10);
        Log($"dirty {Dirty(pane)}; can undo {pane.History.CanUndo}");
        Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        using (var png = System.IO.File.Create(File + ".png"))
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, png);
        }

        pane.History.Undo(1);
        Log($"one undo restores the text: {pane.Buffer.CurrentSnapshot.GetText() == before}; dirty {Dirty(pane)}; can undo {pane.History.CanUndo}; can redo {pane.History.CanRedo}");
        pane.History.Redo(1);
        await JsAsync("chrome.webview.postMessage({type:'edit',documentVersion:1,edit:{kind:'moveBox',box:'NoSuchBox',x:1,y:1}})");
        await UntilAsync("unknown box is rejected", () => pane.LastError.Length > 0 && pane.LastError.Contains("NoSuchBox"), 10);
        Log("engine error: " + pane.LastError);

        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var open = (IVsUIShellOpenDocument)(await package.GetServiceAsync(typeof(SVsUIShellOpenDocument)))!;
        var view = VSConstants.LOGVIEWID_Code;
        ErrorHandler.ThrowOnFailure(open.OpenDocumentViaProject(pane.Path, ref view, out _, out _, out _, out var frame));
        ErrorHandler.ThrowOnFailure(frame.Show());
        frame.GetProperty((int)__VSFPROPID.VSFPROPID_DocView, out var docView);
        frame.GetProperty((int)__VSFPROPID.VSFPROPID_DocData, out var docData);
        Log($"code view: {docView is IVsCodeWindow}; same buffer: {ReferenceEquals(docData, pane.Lines)}; diagram pane still alive: {pane.View.CoreWebView2 is not null}");
        Log($"content type with code view: {pane.Buffer.ContentType.TypeName}");
        var mef = (Microsoft.VisualStudio.ComponentModelHost.IComponentModel)(await package.GetServiceAsync(typeof(Microsoft.VisualStudio.ComponentModelHost.SComponentModel)))!;
        ErrorHandler.ThrowOnFailure(((IVsCodeWindow)docView).GetPrimaryView(out var textView));
        var wpfView = mef.GetService<Microsoft.VisualStudio.Editor.IVsEditorAdaptersFactoryService>().GetWpfTextView(textView)!;
        var classifier = mef.GetService<Microsoft.VisualStudio.Text.Classification.IViewClassifierAggregatorService>().GetClassifier(wpfView);
        string[] Classes() => classifier.GetClassificationSpans(new SnapshotSpan(pane.Buffer.CurrentSnapshot, 0, pane.Buffer.CurrentSnapshot.Length)).Select(c => c.ClassificationType.Classification).Distinct().ToArray();
        // Spike: is Visual Studio's TextMate service the language service that colours the buffer?
        var textMate = new Guid("CBED51B8-2910-4E95-86CE-7DB0D15A49C8");
        Log($"SetLanguageServiceID(TextMate): {pane.Lines.SetLanguageServiceID(ref textMate)}; content type now {pane.Buffer.ContentType.TypeName}");
        var registry = mef.GetService<Microsoft.VisualStudio.Utilities.IContentTypeRegistryService>();
        Log("candidate types: " + string.Join(", ", registry.ContentTypes.Select(t => t.TypeName).Where(t => t.IndexOf("csd", StringComparison.OrdinalIgnoreCase) >= 0 || t.StartsWith("code++", StringComparison.OrdinalIgnoreCase)).Take(40)));
        var type = mef.GetService<Microsoft.VisualStudio.Utilities.IFileToContentTypeService>().GetContentTypeForFilePath(pane.Path);
        Log($"type for the file: {type.TypeName} <- {string.Join(", ", type.BaseTypes.Select(t => t.TypeName))}");
        if (type.TypeName != "UNKNOWN")
        {
            pane.Buffer.ChangeContentType(type, null);
        }

        await UntilAsync("code view is coloured", () => Classes().Any(c => c.Contains("keyword")), 15);
        Log("classifications: " + string.Join(", ", Classes()));
        // The whole history, as a user holding Ctrl+Z: the loaded text must stay.
        for (var i = 0; i < 5; i++)
        {
            pane.History.Undo(1);
        }

        Log($"five more undos keep the loaded text: {pane.Buffer.CurrentSnapshot.GetText() == before}; length {pane.Buffer.CurrentSnapshot.Length}");
        models = pane.Models;
        pane.Buffer.Insert(0, "// typed in the code view\r\n");
        await UntilAsync("typing re-renders the diagram while both are open", () => pane.Models > models, 10);
        var table = (IVsRunningDocumentTable)(await package.GetServiceAsync(typeof(SVsRunningDocumentTable)))!;
        table.FindAndLockDocument((uint)_VSRDTFLAGS.RDT_NoLock, pane.Path, out _, out _, out var data, out var cookie);
        System.Runtime.InteropServices.Marshal.Release(data);
        table.SaveDocuments((uint)__VSRDTSAVEOPTIONS.RDTSAVEOPT_SaveNoChildren, null, VSConstants.VSITEMID_NIL, cookie);
        Log($"saved: {System.IO.File.ReadAllText(pane.Path) == pane.Buffer.CurrentSnapshot.GetText()}; dirty {Dirty(pane)}");
        Log($"engine pid {(await CsdPackage.EngineAsync()).ProcessId}");
    }

    private static bool Dirty(DiagramPane pane)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        ((IVsPersistDocData)pane.Lines).IsDocDataDirty(out var dirty);
        return dirty != 0;
    }
}
