using System.Runtime.InteropServices;
using System.Text.Json;
using Csd.Core.Contracts;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.ComponentModelHost;
using Microsoft.VisualStudio.Editor;
using Microsoft.VisualStudio.PlatformUI;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Operations;
using Microsoft.VisualStudio.TextManager.Interop;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Csd.VisualStudio;

/// <summary>Spike: the canvas in WebView2 over the document's text buffer.</summary>
public sealed class DiagramPane : WindowPane
{
    private readonly IVsTextLines lines;
    private readonly WebView2 view = new();
    private TextMetrics? metrics;

    public DiagramPane(IVsTextLines lines, string path)
        : base(null)
    {
        (this.lines, Path) = (lines, path);
        Content = view;
        Last = this;
        view.Loaded += (_, _) => _ = ThreadHelper.JoinableTaskFactory.RunAsync(() => Probe.GuardAsync("webview", StartAsync));
    }

    public static DiagramPane? Last { get; private set; }

    public string Path { get; }

    public IVsTextLines Lines => lines;

    public WebView2 View => view;

    public ITextBuffer Buffer { get; private set; } = null!;

    public ITextUndoHistory History { get; private set; } = null!;

    public int Models { get; private set; }

    public string FirstBox { get; private set; } = "";

    public string LastError { get; private set; } = "";

    private async Task StartAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (Buffer is not null)
        {
            return;
        }

        var mef = (IComponentModel)GetService(typeof(SComponentModel));
        Buffer = mef.GetService<IVsEditorAdaptersFactoryService>().GetDocumentBuffer(lines)!;
        History = mef.GetService<ITextBufferUndoManagerProvider>().GetTextBufferUndoManager(Buffer).TextBufferUndoHistory;
        Probe.Log($"after load: can undo {History.CanUndo}; length {Buffer.CurrentSnapshot.Length}");
        Buffer.Changed += (_, _) => _ = ThreadHelper.JoinableTaskFactory.RunAsync(() => Probe.GuardAsync("render", RenderAsync));
        var data = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CSD", "SpikeWebView2");
        await view.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(null, data));
        var core = view.CoreWebView2;
        core.SetVirtualHostNameToFolderMapping("csd.invalid", System.IO.Path.Combine(CsdPackage.Folder, "canvas"), CoreWebView2HostResourceAccessKind.DenyCors);
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.WebMessageReceived += (_, e) => { var json = e.WebMessageAsJson; _ = ThreadHelper.JoinableTaskFactory.RunAsync(() => Probe.GuardAsync("message", () => ReceiveAsync(json))); };
        core.Navigate("https://csd.invalid/index.html");
    }

    private async Task ReceiveAsync(string json)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        Probe.Log("canvas: " + (json.Length > 160 ? json.Substring(0, 160) : json));
        switch (JsonSerializer.Deserialize<CanvasMessage>(json, ContractJson.Options))
        {
            case ReadyMessage ready:
                metrics = ready.Metrics;
                await view.CoreWebView2.ExecuteScriptAsync(ThemeScript());
                var back = VSColorTheme.GetThemedColor(EnvironmentColors.ToolWindowBackgroundColorKey);
                view.CoreWebView2.PostWebMessageAsJson($"{{\"type\":\"theme\",\"kind\":\"{(back.GetBrightness() < 0.5 ? "dark" : "light")}\"}}");
                await RenderAsync();
                break;
            case EditMessage edit:
                await EditAsync(edit);
                break;
        }
    }

    private async Task RenderAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (metrics is null)
        {
            return;
        }

        var snapshot = Buffer.CurrentSnapshot;
        var engine = await CsdPackage.EngineAsync();
        var result = await engine.CallAsync("diagram/render", new RenderParams(new Uri(Path).AbsoluteUri, snapshot.Version.VersionNumber, snapshot.GetText(), metrics), default);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (Buffer.CurrentSnapshot != snapshot)
        {
            return;
        }

        view.CoreWebView2.PostWebMessageAsJson("{\"type\":\"model\"," + result.GetRawText().TrimStart().Substring(1));
        FirstBox = result.GetProperty("model").GetProperty("boxes")[0].GetProperty("id").GetString()!;
        Models++;
    }

    private async Task EditAsync(EditMessage message)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var snapshot = Buffer.CurrentSnapshot;
        var engine = await CsdPackage.EngineAsync();
        JsonElement result;
        try
        {
            result = await engine.CallAsync("diagram/edit", new EditParams(new Uri(Path).AbsoluteUri, snapshot.Version.VersionNumber, snapshot.GetText(), metrics!, message.Edit, new EditSettings(default, 4, 10)), default);
        }
        catch (StreamJsonRpc.RemoteInvocationException e)
        {
            LastError = $"{e.ErrorCode} {e.Message}";
            return;
        }

        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var edits = JsonSerializer.Deserialize<EditResult>(result.GetRawText(), ContractJson.Options)!.Edits;
        using var edit = Buffer.CreateEdit();
        foreach (var e in edits)
        {
            int start = Offset(snapshot, e.Range.Start), end = Offset(snapshot, e.Range.End);
            edit.Replace(Span.FromBounds(start, end), e.NewText);
        }

        edit.Apply();
    }

    private static int Offset(ITextSnapshot snapshot, Position p) => snapshot.GetLineFromLineNumber(p.Line).Start.Position + p.Character;

    private static string ThemeScript()
    {
        static string Css(ThemeResourceKey key)
        {
            var c = VSColorTheme.GetThemedColor(key);
            return $"#{c.R:x2}{c.G:x2}{c.B:x2}";
        }

        return $"document.documentElement.style.setProperty('--vscode-editor-background','{Css(EnvironmentColors.ToolWindowBackgroundColorKey)}');"
            + $"document.documentElement.style.setProperty('--vscode-editor-foreground','{Css(EnvironmentColors.ToolWindowTextColorKey)}');";
    }
}
