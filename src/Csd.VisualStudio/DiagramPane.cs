using System.Diagnostics;
using System.Text.Json;
using Csd.Core.Contracts;
using Csd.VisualStudio.Code;
using Csd.VisualStudio.Session;
using Csd.VisualStudio.Theme;
using Microsoft.VisualStudio.PlatformUI;
using Microsoft.VisualStudio.Text.Operations;
using Csd.VisualStudio.Engine;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.ComponentModelHost;
using Microsoft.VisualStudio.Editor;
using Microsoft.VisualStudio.Imaging;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Text;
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
    private IUndoTarget? undo;
    private IReadOnlyList<string>? pendingSelect;

    public DiagramPane(CsdPackage package, IVsTextLines lines, string path)
        : base(null)
    {
        this.package = package;
        this.lines = lines;
        this.path = path;
        Content = view;
        package.Opened(this);
        CsdClassifier.WarmUp();
        view.Loaded += (_, _) => Run(StartAsync);
    }

    public string Uri => new Uri(path).AbsoluteUri;

    public string FilePath => path;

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
                BufferDiagnostics.For(buffer!).Update(buffer!.CurrentSnapshot, diagnostics);
            }

            if (!firstModelLogged && json.RootElement.TryGetProperty("model", out var model))
            {
                firstModelLogged = true;
                package.Log($"diagram {Path.GetFileName(path)}: first model shown ({model.GetProperty("boxes").GetArrayLength()} boxes)");
            }
        }

        view.CoreWebView2?.PostWebMessageAsJson(message);
    }

    public EditSettings Settings()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return package.EditSettings();
    }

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

    public void Export(ExportFormat format) => package.RunCommand(format == ExportFormat.Svg ? "Export as SVG" : "Export as Mermaid", () => package.Diagram().ExportAsync(path, format));

    /// <summary>The text metrics the canvas reported, for exports (D-80).</summary>
    public TextMetrics? Metrics => session?.TextMetrics;

    /// <summary>Selects elements (Reveal in Diagram); waits for the session if the view has not started yet.</summary>
    public void Select(IReadOnlyList<string> ids)
    {
        if (session is null)
        {
            pendingSelect = ids;
        }
        else
        {
            session.Select(ids);
        }
    }

    public void PullIn(IReadOnlyList<string> names) => package.RunCommand("Add Referenced Type", () => package.Conversion(null).PullInAsync(path, names));

    public void Log(string line) => package.Log(line);

    /// <summary>Whether this view is the active document's window (Arrange All, Open as Code, T-0141).</summary>
    public bool IsActiveDocument()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var monitor = (IVsMonitorSelection?)GetService(typeof(SVsShellMonitorSelection));
        return monitor is not null
            && monitor.GetCurrentElementValue((uint)VSConstants.VSSELELEMID.SEID_DocumentFrame, out var active) == VSConstants.S_OK
            && active is not null
            && ReferenceEquals(active, GetService(typeof(SVsWindowFrame)));
    }

    /// <summary>Renders again, e.g. after Restart Engine.</summary>
    public void RenderAgain() => Run(() => session?.RenderAsync() ?? Task.CompletedTask);

    /// <summary>Arrange All: one edit, so one undo step undoes it.</summary>
    public void ArrangeAll()
    {
        if (session?.TextMetrics is null)
        {
            package.Log("Arrange All: the diagram is still loading; try again in a moment.");
            return;
        }

        Run(() => session.ArrangeAllAsync());
    }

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

            package.Closed(this);
            session?.Dispose();
            errors?.Dispose();
            if (buffer is not null)
            {
                BufferDiagnostics.For(buffer).Clear();
            }

            Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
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
        var history = mef.GetService<ITextBufferUndoManagerProvider>().GetTextBufferUndoManager(buffer).TextBufferUndoHistory;
        undo = new HistoryTarget(history);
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
        if (pendingSelect is not null)
        {
            session.Select(pendingSelect);
            pendingSelect = null;
        }

        buffer.Changed += OnBufferChanged;
        VSColorTheme.ThemeChanged += OnThemeChanged;

        if (disposed)
        {
            return;
        }

        if (undo is not null)
        {
            AddUndoCommands(undo);
        }

        // Windows high contrast does not raise Visual Studio's theme event (T-0138). After the disposed check, so Dispose always removes it.
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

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
            if (json.StartsWith("{\"type\":\"csd.vs.focus\"", StringComparison.Ordinal))
            {
                Run(ActivateAsync);
                return;
            }

            if (UndoCommands.KeyCommand(json) is { } command)
            {
                Run(() => KeyAsync(command));
                return;
            }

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

    private void OnUserPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (e.Category is Microsoft.Win32.UserPreferenceCategory.Accessibility or Microsoft.Win32.UserPreferenceCategory.Color)
        {
            Run(() =>
            {
                session?.Theme(CurrentTheme());
                return ApplyThemeColorsAsync();
            });
        }
    }

    private void OnThemeChanged(ThemeChangedEventArgs e)
    {
        session?.Theme(CurrentTheme());
        Run(ApplyThemeColorsAsync);
    }

    /// <summary>Visual Studio colours as the canvas's CSS variables (T-0135); called at load and on every theme change.</summary>
    private async Task ApplyThemeColorsAsync()
    {
        if (view.CoreWebView2 is not { } core)
        {
            return;
        }

        var kind = CurrentTheme();
        var colors = ThemeColors(kind).ToList();
        string Hex(string variable) => colors.FirstOrDefault(c => c.Variable == variable) is { A: > 0 } c ? $"#{c.R:x2}{c.G:x2}{c.B:x2}" : "-";
        package.Log($"theme {kind}: background {Hex("--vscode-editor-background")}, text {Hex("--vscode-editor-foreground")}, lines {Hex(kind == ThemeKind.HighContrast ? "--vscode-contrastBorder" : "--vscode-editorWidget-border")}");
        await core.ExecuteScriptAsync(ThemeCss.Script(colors));
    }

    /// <summary>
    /// D-213: Visual Studio has no error or warning colours for tool windows; those use VS Code's default values for the theme kind.
    /// The contrast borders are only set in high contrast, as in VS Code.
    /// </summary>
    private static IEnumerable<CssColor> ThemeColors(ThemeKind kind)
    {
        static CssColor Vs(string variable, ThemeResourceKey key)
        {
            var c = VSColorTheme.GetThemedColor(key);
            return new CssColor(variable, c.R, c.G, c.B, c.A);
        }

        static CssColor Fixed(string variable, uint rgb, byte alpha = 255) => new(variable, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);

        // Light high contrast themes get the light values.
        var background = VSColorTheme.GetThemedColor(EnvironmentColors.ToolWindowBackgroundColorKey);
        var dark = ThemeCss.Kind(false, (background.R, background.G, background.B), (0, 0, 0)) == ThemeKind.Dark;
        var contrast = kind == ThemeKind.HighContrast;
        return
        [
            Vs("--vscode-editor-background", EnvironmentColors.ToolWindowBackgroundColorKey),
            Vs("--vscode-editor-foreground", EnvironmentColors.ToolWindowTextColorKey),
            Vs("--vscode-descriptionForeground", EnvironmentColors.SystemGrayTextColorKey),
            Vs("--vscode-focusBorder", EnvironmentColors.SystemHighlightColorKey),
            // The canvas draws lines with this in high contrast: the text colour always stands out from the background (T-0138).
            contrast ? Vs("--vscode-contrastBorder", EnvironmentColors.ToolWindowTextColorKey) : Fixed("--vscode-contrastBorder", 0, 0),
            contrast ? Vs("--vscode-contrastActiveBorder", EnvironmentColors.SystemHighlightColorKey) : Fixed("--vscode-contrastActiveBorder", 0, 0),
            Vs("--vscode-editorWidget-background", EnvironmentColors.CommandBarMenuBackgroundGradientBeginColorKey),
            Vs("--vscode-editorWidget-border", EnvironmentColors.CommandBarMenuBorderColorKey),
            Vs("--vscode-button-background", CommonControlsColors.ButtonDefaultColorKey),
            Vs("--vscode-button-foreground", CommonControlsColors.ButtonDefaultTextColorKey),
            Vs("--vscode-button-border", CommonControlsColors.ButtonBorderColorKey),
            Vs("--vscode-button-secondaryBackground", CommonControlsColors.ButtonColorKey),
            Vs("--vscode-button-secondaryForeground", CommonControlsColors.ButtonTextColorKey),
            Vs("--vscode-input-background", CommonControlsColors.TextBoxBackgroundColorKey),
            Vs("--vscode-input-foreground", CommonControlsColors.TextBoxTextColorKey),
            Vs("--vscode-input-border", CommonControlsColors.TextBoxBorderColorKey),
            Vs("--vscode-menu-background", EnvironmentColors.CommandBarMenuBackgroundGradientBeginColorKey),
            Vs("--vscode-menu-foreground", EnvironmentColors.CommandBarTextActiveColorKey),
            Vs("--vscode-menu-border", EnvironmentColors.CommandBarMenuBorderColorKey),
            Vs("--vscode-menu-selectionBackground", EnvironmentColors.CommandBarMenuItemMouseOverColorKey),
            Vs("--vscode-menu-selectionForeground", EnvironmentColors.CommandBarMenuItemMouseOverTextColorKey),
            Vs("--vscode-menu-separatorBackground", EnvironmentColors.CommandBarMenuSeparatorColorKey),
            Vs("--vscode-toolbar-activeBackground", EnvironmentColors.CommandBarMouseOverBackgroundBeginColorKey),
            Fixed("--vscode-errorForeground", dark ? 0xf48771u : 0xa1260du),
            // Notes: the canvas's own fill outside high contrast; in high contrast the window colour, so note text (the text colour) stays readable.
            contrast ? Vs("--vscode-editorWarning-background", EnvironmentColors.ToolWindowBackgroundColorKey) : Fixed("--vscode-editorWarning-background", 0, 0),
            contrast ? Vs("--vscode-editorWarning-border", EnvironmentColors.ToolWindowTextColorKey) : Fixed("--vscode-editorWarning-border", dark ? 0xcca700u : 0xbf8803u),
            Fixed("--vscode-inputValidation-errorBackground", dark ? 0x5a1d1du : 0xf2dedeu),
            Fixed("--vscode-inputValidation-errorForeground", dark ? 0xccccccu : 0x616161u),
            Fixed("--vscode-inputValidation-errorBorder", 0xbe1100u),
        ];
    }

    /// <summary>Asks Windows directly: WPF's cached SystemParameters.HighContrast may still be old when the change event arrives.</summary>
    private static bool HighContrastOn()
    {
        var info = new HighContrastInfo { Size = (uint)System.Runtime.InteropServices.Marshal.SizeOf<HighContrastInfo>() };
        return SystemParametersInfo(0x0042 /* SPI_GETHIGHCONTRAST */, info.Size, ref info, 0) && (info.Flags & 1 /* HCF_HIGHCONTRASTON */) != 0;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint param, ref HighContrastInfo info, uint winIni);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct HighContrastInfo
    {
        public uint Size;
        public uint Flags;
        public IntPtr DefaultScheme;
    }

    private static ThemeKind CurrentTheme()
    {
        var background = VSColorTheme.GetThemedColor(EnvironmentColors.ToolWindowBackgroundColorKey);
        var text = VSColorTheme.GetThemedColor(EnvironmentColors.ToolWindowTextColorKey);
        return ThemeCss.Kind(HighContrastOn(), (background.R, background.G, background.B), (text.R, text.G, text.B));
    }

    /// <summary>Edit.Undo / Edit.Redo (Ctrl+Z / Ctrl+Y) while the diagram is active undo the text, as in VS Code (T-0135).</summary>
    private void AddUndoCommands(IUndoTarget target)
    {
        if (GetService(typeof(System.ComponentModel.Design.IMenuCommandService)) is not OleMenuCommandService commands)
        {
            package.Log("diagram: no command service, undo keys not connected");
            return;
        }

        foreach (var id in new[] { UndoCommands.UndoId, UndoCommands.RedoId })
        {
            var command = new OleMenuCommand((_, _) => UndoCommands.Execute(id, target), new System.ComponentModel.Design.CommandID(VSConstants.GUID_VSStandardCommandSet97, (int)id));
            command.BeforeQueryStatus += (_, _) => command.Enabled = UndoCommands.Query(id, target) == true;
            commands.AddCommand(command);
        }
    }

    /// <summary>Makes the diagram the active tab after a click into the canvas, unless it already is (T-0138).</summary>
    private async Task ActivateAsync()
    {
        await package.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (GetService(typeof(SVsWindowFrame)) is not IVsWindowFrame frame)
        {
            return;
        }

        if (GetService(typeof(SVsShellMonitorSelection)) is IVsMonitorSelection selection
            && selection.GetCurrentElementValue((uint)VSConstants.VSSELELEMID.SEID_WindowFrame, out var active) == VSConstants.S_OK
            && ReferenceEquals(active, frame))
        {
            return;
        }

        frame.Show();
        // Show() may leave the keyboard focus on the frame: give it back to the canvas.
        view.Focus();
    }

    /// <summary>Ctrl+Z / Ctrl+Y / Ctrl+S forwarded by the host page while the canvas has the focus (T-0135).</summary>
    private async Task KeyAsync(uint command)
    {
        await package.JoinableTaskFactory.SwitchToMainThreadAsync();
        if (command == UndoCommands.SaveId)
        {
            var group = VSConstants.GUID_VSStandardCommandSet97;
            object arg = null!;
            (GetService(typeof(SVsUIShell)) as IVsUIShell)?.PostExecCommand(ref group, command, 0, ref arg);
        }
        else if (undo is not null)
        {
            UndoCommands.Execute(command, undo);
        }
    }

    private sealed class HistoryTarget(ITextUndoHistory history) : IUndoTarget
    {
        public bool CanUndo => history.CanUndo;

        public bool CanRedo => history.CanRedo;

        public void Undo() => history.Undo(1);

        public void Redo() => history.Redo(1);
    }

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
