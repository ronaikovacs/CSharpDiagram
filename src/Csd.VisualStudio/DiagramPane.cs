using System.Diagnostics;
using System.Text.Json;
using Csd.Core.Contracts;
using Csd.VisualStudio.Code;
using Csd.VisualStudio.Engine;
using Csd.VisualStudio.Session;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.ComponentModelHost;
using Microsoft.VisualStudio.Editor;
using Microsoft.VisualStudio.Imaging;
using Microsoft.VisualStudio.PlatformUI;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Operations;
using Microsoft.VisualStudio.TextManager.Interop;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Range = Csd.Core.Contracts.Range;

namespace Csd.VisualStudio;

/// <summary>
/// The diagram view of a .csd: the canvas in WebView2 over the document's text buffer (T-0134).
/// Adapters connect the buffer, the engine and the page to one <see cref="DiagramSession"/>.
/// </summary>
public sealed class DiagramPane : WindowPane, ISessionDocument, ISessionHost, IVsInfoBarUIEvents
{
    private const string Origin = "https://csd.invalid/";
    private const string DownloadUrl = "https://dotnet.microsoft.com/download/dotnet/10.0";
    private static readonly EditSettings DefaultSettings = new(TypeLevelEdgeForm.Generic, 4, 10);
    private readonly CsdPackage package;
    private readonly IVsTextLines lines;
    private readonly string path;
    private readonly WebView2 view = new();
    private DiagramSession? session;
    private ITextBuffer? buffer;
    private IVsInfoBarUIElement? infoBar;
    private uint infoBarCookie;
    private bool firstModelLogged;
    private bool disposed;
    private ErrorList? errors;

    public DiagramPane(CsdPackage package, IVsTextLines lines, string path)
        : base(null)
    {
        this.package = package;
        this.lines = lines;
        this.path = path;
        Content = view;
        view.Loaded += (_, _) => Run(StartAsync);
    }

    public string Uri => new Uri(path).AbsoluteUri;

    public int Version => buffer!.CurrentSnapshot.Version.VersionNumber;

    public string Text => buffer!.CurrentSnapshot.GetText();

    /// <summary>All edits as one <see cref="ITextEdit"/>, so one undo step undoes them (diagram-contract 2.3 step 5).</summary>
    public async Task<bool> ApplyEditsAsync(IReadOnlyList<TextEdit> edits)
    {
        await package.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (disposed)
        {
            return false;
        }

        var snapshot = buffer!.CurrentSnapshot;
        using var edit = buffer.CreateEdit();
        try
        {
            foreach (var e in edits)
            {
                if (!edit.Replace(Span.FromBounds(Offset(snapshot, e.Range.Start), Offset(snapshot, e.Range.End)), e.NewText))
                {
                    return false;
                }
            }
        }
        catch (ArgumentOutOfRangeException)
        {
            // A range outside the text: the session rejects the edit and resends the model.
            return false;
        }

        if (edit.HasFailedChanges)
        {
            return false;
        }

        edit.Apply();
        return !edit.Canceled;
    }

    public void Post(string message)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (message.StartsWith("{\"type\":\"model\"", StringComparison.Ordinal))
        {
            // Also before the page exists, so the Error List never misses a model.
            using var json = JsonDocument.Parse(message);
            if (json.RootElement.TryGetProperty("diagnostics", out var diagnostics))
            {
                errors?.Show(diagnostics);
            }

            if (!firstModelLogged && json.RootElement.TryGetProperty("model", out var model))
            {
                firstModelLogged = true;
                package.Log($"diagram {Path.GetFileName(path)}: first model shown ({model.GetProperty("boxes").GetArrayLength()} boxes)");
            }
        }

        view.CoreWebView2?.PostWebMessageAsJson(message);
    }

    public EditSettings Settings() => DefaultSettings;

    public void OpenAsCode(Range? range)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        VsShellUtilities.OpenDocument(package, path, VSConstants.LOGVIEWID_Code, out _, out _, out var frame, out var textView);
        frame?.Show();
        if (range is not null && textView is not null)
        {
            textView.SetSelection(range.Start.Line, range.Start.Character, range.End.Line, range.End.Character);
            textView.CenterLines(range.Start.Line, 1);
        }
    }

    public void Export(ExportFormat format) => package.Log($"Export ({format}) comes with phase 20.");

    public void PullIn(IReadOnlyList<string> names) => package.Log("Pull in comes with phase 20.");

    public void Log(string line) => package.Log(line);

    public void Run(Func<Task> work) => package.JoinableTaskFactory.RunAsync(async () =>
    {
        await package.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (disposed)
        {
            return;
        }

        try
        {
            await work();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            package.Log("diagram: " + error);
        }
    }).FileAndForget("csd/diagram");

    public void OnClosed(IVsInfoBarUIElement infoBarUIElement)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        infoBarUIElement.Unadvise(infoBarCookie);
        infoBar = null;
    }

    public void OnActionItemClicked(IVsInfoBarUIElement infoBarUIElement, IVsInfoBarActionItem actionItem)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (actionItem.ActionContext as string == "download")
        {
            Process.Start(new ProcessStartInfo(DownloadUrl) { UseShellExecute = true })?.Dispose();
            return;
        }

        infoBarUIElement.Close();
        package.Engine.Reset();
        Run(() => session!.RenderAsync());
    }

    protected override void Dispose(bool disposing)
    {
        // Unconditional (VSTHRD108); WindowPane has no finalizer, so Dispose always comes from the UI thread.
        ThreadHelper.ThrowIfNotOnUIThread();
        if (disposing)
        {
            disposed = true;
            if (infoBar is not null)
            {
                infoBar.Unadvise(infoBarCookie);
                infoBar.Close();
            }

            session?.Dispose();
            errors?.Dispose();
            if (buffer is not null)
            {
                buffer.Changed -= OnBufferChanged;
            }

            VSColorTheme.ThemeChanged -= OnThemeChanged;
            view.Dispose();
        }

        base.Dispose(disposing);
    }

    private async Task StartAsync()
    {
        if (session is not null)
        {
            return;
        }

        var mef = (IComponentModel?)GetService(typeof(SComponentModel)) ?? throw new InvalidOperationException("No component model.");
        buffer = mef.GetService<IVsEditorAdaptersFactoryService>().GetDocumentBuffer(lines) ?? throw new InvalidOperationException("The document has no text buffer.");
        // Without an undo manager the diagram's edits would not be recorded (T-0129).
        mef.GetService<ITextBufferUndoManagerProvider>().GetTextBufferUndoManager(buffer);
        // The code view's colouring hangs on the csd content type (P-1); a buffer made by our factory starts as plain text.
        if (!buffer.ContentType.IsOfType(CsdContentType.Name) && mef.GetService<Microsoft.VisualStudio.Utilities.IContentTypeRegistryService>().GetContentType(CsdContentType.Name) is { } csd)
        {
            buffer.ChangeContentType(csd, null);
        }

        package.Log($"diagram {Path.GetFileName(path)}: content type {buffer.ContentType.TypeName}");
        errors = new ErrorList(package, path, (line, column) =>
        {
            // The Error List raises Navigate on the UI thread.
            ThreadHelper.ThrowIfNotOnUIThread();
            OpenAsCode(new Range(new Position(line, column), new Position(line, column)));
        });
        session = new DiagramSession(this, new EngineAdapter(this), this);
        session.Theme(CurrentTheme());
        buffer.Changed += OnBufferChanged;
        VSColorTheme.ThemeChanged += OnThemeChanged;

        if (disposed)
        {
            return;
        }

        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CSD", "WebView2");
        await view.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(null, data));
        var core = view.CoreWebView2;
        core.SetVirtualHostNameToFolderMapping("csd.invalid", package.CanvasFolder, CoreWebView2HostResourceAccessKind.DenyCors);
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.Settings.AreHostObjectsAllowed = false;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.AreDefaultScriptDialogsEnabled = false;
        // Only the canvas page: no other origin is loaded, opened or listened to.
        core.NavigationStarting += (_, e) => e.Cancel = !e.Uri.StartsWith(Origin, StringComparison.OrdinalIgnoreCase);
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.WebMessageReceived += (_, e) =>
        {
            if (!e.Source.StartsWith(Origin, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var json = e.WebMessageAsJson;
            Run(() => ReceiveAsync(json));
        };
        core.NavigationCompleted += (_, _) => Run(ApplyThemeColorsAsync);
        core.Navigate(Origin + "index.html");
    }

    private async Task ReceiveAsync(string json)
    {
        if (JsonSerializer.Deserialize<CanvasMessage>(json, ContractJson.Options) is { } message)
        {
            if (message is ReadyMessage)
            {
                await ApplyThemeColorsAsync();
            }

            await session!.ReceiveAsync(message);
        }
    }

    private void OnBufferChanged(object? sender, TextContentChangedEventArgs e) => session?.DocumentChanged();

    private void OnThemeChanged(ThemeChangedEventArgs e)
    {
        session?.Theme(CurrentTheme());
        Run(ApplyThemeColorsAsync);
    }

    /// <summary>Visual Studio colours as the canvas's CSS variables; the full mapping is T-0135.</summary>
    private async Task ApplyThemeColorsAsync()
    {
        if (view.CoreWebView2 is not { } core)
        {
            return;
        }

        static string Css(ThemeResourceKey key)
        {
            var c = VSColorTheme.GetThemedColor(key);
            return $"#{c.R:x2}{c.G:x2}{c.B:x2}";
        }

        await core.ExecuteScriptAsync(
            $"document.documentElement.style.setProperty('--vscode-editor-background','{Css(EnvironmentColors.ToolWindowBackgroundColorKey)}');"
            + $"document.documentElement.style.setProperty('--vscode-editor-foreground','{Css(EnvironmentColors.ToolWindowTextColorKey)}');");
    }

    private static ThemeKind CurrentTheme() =>
        VSColorTheme.GetThemedColor(EnvironmentColors.ToolWindowBackgroundColorKey).GetBrightness() < 0.5 ? ThemeKind.Dark : ThemeKind.Light;

    private void ShowRuntimeInfoBar()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (infoBar is not null
            || GetService(typeof(SVsInfoBarUIFactory)) is not IVsInfoBarUIFactory factory
            || GetService(typeof(SVsWindowFrame)) is not IVsWindowFrame frame
            || ErrorHandler.Failed(frame.GetProperty((int)__VSFPROPID7.VSFPROPID_InfoBarHost, out var hostObject))
            || hostObject is not IVsInfoBarHost host)
        {
            return;
        }

        var model = new InfoBarModel(
            "CSD needs the .NET 10 runtime (or later) to show diagrams.",
            [new InfoBarHyperlink("Download .NET 10", "download"), new InfoBarButton("Retry", "retry")],
            KnownMonikers.StatusWarning);
        infoBar = factory.CreateInfoBar(model);
        infoBar.Advise(this, out infoBarCookie);
        host.AddInfoBar(infoBar);
    }

    private static int Offset(ITextSnapshot snapshot, Position p) => snapshot.GetLineFromLineNumber(p.Line).Start.Position + p.Character;

    /// <summary>The package's engine for this diagram; no runtime shows the download bar (ADR 0012).</summary>
    private sealed class EngineAdapter : ISessionEngine
    {
        private readonly DiagramPane pane;

        public EngineAdapter(DiagramPane pane) => this.pane = pane;

        public async Task<JsonElement> RenderAsync(RenderParams parameters, CancellationToken cancellationToken)
        {
            try
            {
                return await pane.package.Engine.RenderAsync(parameters, cancellationToken);
            }
            catch (EngineUnavailableException error) when (error.Reason == EngineUnavailableReason.Runtime)
            {
                await pane.package.JoinableTaskFactory.SwitchToMainThreadAsync();
                pane.ShowRuntimeInfoBar();
                throw;
            }
        }

        public Task<EditResult> EditAsync(EditParams parameters, CancellationToken cancellationToken) => pane.package.Engine.EditAsync(parameters, cancellationToken);
    }
}
