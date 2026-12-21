using System.Text.Json;
using System.Text.Json.Nodes;
using Csd.Core.Contracts;
using Csd.VisualStudio.Session;

namespace Csd.VisualStudio.Tests;

/// <summary>The cases of packages/vscode/test/diagramSession.test.ts, for the C# session (T-0133).</summary>
public sealed class DiagramSessionTests
{
    private const string Model = """{"boxes":[],"edges":[],"notes":[],"hidden":[],"bounds":{"x":0,"y":0,"width":1,"height":1}}""";
    private static readonly TextMetrics Metrics = new("Consolas", 11, 6.048, 16, 8);
    private static readonly EditSettings Settings = new(TypeLevelEdgeForm.Generic, 4, 10);
    private static readonly MoveBoxEdit MoveBox = new("S.T", 1, 2);
    private static readonly TextEdit AnEdit = new(new Range(new Position(0, 0), new Position(0, 0)), "x");

    [Fact]
    public async Task Ready_renders_with_the_canvas_metrics_and_posts_the_model()
    {
        var s = new Setup();
        await s.ReadyAsync();
        var p = Assert.Single(s.Renders);
        Assert.Equal(("file:///a.csd", 1, "text v1", Metrics), (p.Uri, p.DocumentVersion, p.Text, p.Metrics));
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("{\"type\":\"model\",\"documentVersion\":1,\"diagnostics\":[],\"model\":" + Model + "}"), JsonNode.Parse(s.Posted[0])));
        Assert.Equal(Model, s.Session.Model?.GetRawText());
    }

    [Fact]
    public async Task Model_numbers_pass_through_unchanged()
    {
        var s = new Setup { RenderJson = _ => """{"documentVersion":1,"diagnostics":[],"model":{"boxes":[],"bounds":{"x":0.1234567890123456789,"y":1e-7,"width":3,"height":4}}}""" };
        await s.ReadyAsync();
        Assert.Contains("0.1234567890123456789", s.Posted[0]);
        Assert.Contains("1e-7", s.Posted[0]);
    }

    [Fact]
    public async Task Unreadable_text_posts_a_model_without_model_and_keeps_the_last_one()
    {
        var s = new Setup();
        await s.ReadyAsync();
        s.RenderJson = p => $$$"""{"documentVersion":{{{p.DocumentVersion}}},"diagnostics":[{"range":{"start":{"line":0,"character":0},"end":{"line":0,"character":1}},"severity":"error","code":"CS1002","message":"; expected"}]}""";
        await s.Session.RenderAsync();
        var last = JsonNode.Parse(s.Posted.Last())!;
        Assert.Null(last["model"]);
        Assert.Equal("CS1002", (string?)last["diagnostics"]![0]!["code"]);
        Assert.Equal(Model, s.Session.Model?.GetRawText());
    }

    [Fact]
    public async Task Engine_down_posts_a_host_diagnostic()
    {
        var s = new Setup { RenderError = new InvalidOperationException("CSD needs the .NET 10 runtime.") };
        await s.ReadyAsync();
        var diagnostic = JsonNode.Parse(Assert.Single(s.Posted))!["diagnostics"]![0]!;
        Assert.Equal(("CSD-HOST", "CSD needs the .NET 10 runtime.", "error"), ((string?)diagnostic["code"], (string?)diagnostic["message"], (string?)diagnostic["severity"]));
        Assert.Equal(["render failed: CSD needs the .NET 10 runtime."], s.Log);
    }

    [Fact]
    public async Task Text_changes_render_once_after_the_debounce()
    {
        var s = new Setup(debounceMs: 30);
        await s.ReadyAsync();
        s.Version++;
        s.Session.DocumentChanged();
        s.Version++;
        s.Session.DocumentChanged();
        await s.BackgroundAsync();
        Assert.Equal(2, s.Renders.Count);
        Assert.Equal(3, (int)JsonNode.Parse(s.Posted.Last())!["documentVersion"]!);
    }

    [Fact]
    public async Task A_render_result_older_than_the_document_is_dropped()
    {
        var s = new Setup();
        await s.ReadyAsync();
        s.RenderJson = p =>
        {
            s.Version++;
            return Setup.ModelResult(p.DocumentVersion);
        };
        await s.Session.RenderAsync();
        Assert.Single(s.Posted);
    }

    [Fact]
    public async Task Edit_calls_the_engine_with_the_settings_and_applies_the_edits_as_one_change()
    {
        var s = new Setup();
        await s.ReadyAsync();
        await s.Session.ReceiveAsync(new EditMessage(1, MoveBox));
        var p = Assert.Single(s.Edits);
        Assert.Equal(("file:///a.csd", 1, "text v1", Metrics, (CanvasEdit)MoveBox, Settings), (p.Uri, p.DocumentVersion, p.Text, p.Metrics, p.Edit, p.Settings));
        Assert.Equal([AnEdit], Assert.Single(s.Applied));
        Assert.Equal(["model"], s.Types());

        s.Version++;
        s.Session.DocumentChanged();
        await s.BackgroundAsync();
        Assert.Equal(["model", "model"], s.Types());
    }

    [Fact]
    public async Task PullIn_asks_the_host_for_the_box_references()
    {
        var s = new Setup();
        await s.ReadyAsync();
        s.RenderJson = p => $$$"""{"documentVersion":{{{p.DocumentVersion}}},"diagnostics":[],"model":{"boxes":[{"id":"S.T","references":["Money"]}]}}""";
        s.Version++;
        s.Session.DocumentChanged();
        await s.BackgroundAsync();
        await s.Session.ReceiveAsync(new PullInMessage("S.T"));
        await s.Session.ReceiveAsync(new PullInMessage("S.Nope"));
        Assert.Equal(["Money"], Assert.Single(s.Opened) as IReadOnlyList<string>);
    }

    [Fact]
    public async Task Arrange_all_sends_one_arrange_edit_for_the_current_version()
    {
        var s = new Setup();
        await s.ReadyAsync();
        await s.Session.ArrangeAllAsync();
        Assert.IsType<ArrangeEdit>(Assert.Single(s.Edits).Edit);
        Assert.Single(s.Applied);
    }

    [Fact]
    public async Task Renamed_ids_reach_the_canvas_before_the_new_model()
    {
        var s = new Setup { EditResult = p => new EditResult(p.DocumentVersion, [AnEdit], Renamed: [new RenamedId("S.T::a", "S.T::b")]) };
        await s.ReadyAsync();
        await s.Session.ReceiveAsync(new EditMessage(1, new RenameMemberEdit("S.T::a", "b")));
        Assert.Equal("""{"type":"renamed","ids":[{"from":"S.T::a","to":"S.T::b"}]}""", s.Posted.Last());
        Assert.Single(s.Applied);
    }

    [Fact]
    public async Task Added_ids_are_selected()
    {
        var s = new Setup { EditResult = p => new EditResult(p.DocumentVersion, [AnEdit], Added: ["S.T::b"]) };
        await s.ReadyAsync();
        await s.Session.ReceiveAsync(new EditMessage(1, MoveBox));
        Assert.Equal("""{"type":"select","ids":["S.T::b"]}""", s.Posted.Last());
    }

    [Fact]
    public async Task An_edit_for_an_older_version_is_stale()
    {
        var s = new Setup();
        await s.ReadyAsync();
        s.Version++;
        await s.Session.ReceiveAsync(new EditMessage(1, MoveBox));
        Assert.Empty(s.Edits);
        Assert.Equal(["model", "editRejected:stale", "model"], s.Types());
    }

    [Fact]
    public async Task Text_changing_while_the_engine_edits_is_stale_and_applies_nothing()
    {
        var s = new Setup();
        await s.ReadyAsync();
        s.EditResult = p =>
        {
            s.Version++;
            return new EditResult(p.DocumentVersion, [AnEdit]);
        };
        await s.Session.ReceiveAsync(new EditMessage(1, MoveBox));
        Assert.Empty(s.Applied);
        Assert.Equal(["model", "editRejected:stale", "model"], s.Types());
    }

    [Theory]
    [InlineData(ErrorCodes.InvalidEdit)]
    [InlineData(ErrorCodes.UnreadableText)]
    public async Task Engine_errors_are_rejected_as_invalid_with_the_message(int code)
    {
        var s = new Setup { EditError = new EngineCallException(code, "Unknown id 'S.T'.") };
        await s.ReadyAsync();
        await s.Session.ReceiveAsync(new EditMessage(1, MoveBox));
        Assert.Equal("""{"type":"editRejected","reason":"invalid","message":"Unknown id \u0027S.T\u0027."}""", s.Posted.Last());
        Assert.Empty(s.Log);
    }

    [Fact]
    public async Task Other_edit_failures_are_also_logged()
    {
        var s = new Setup { EditError = new InvalidOperationException("pipe closed") };
        await s.ReadyAsync();
        await s.Session.ReceiveAsync(new EditMessage(1, MoveBox));
        Assert.Equal(["edit failed: pipe closed"], s.Log);
    }

    [Fact]
    public async Task No_text_edits_resend_the_current_model()
    {
        var s = new Setup { EditResult = p => new EditResult(p.DocumentVersion, []) };
        await s.ReadyAsync();
        await s.Session.ReceiveAsync(new EditMessage(1, MoveBox));
        Assert.Equal([s.Posted[0], s.Posted[0]], s.Posted);
        Assert.Single(s.Renders);
    }

    [Fact]
    public async Task A_refused_buffer_edit_is_rejected_and_the_model_resent()
    {
        var s = new Setup { ApplyResult = false };
        await s.ReadyAsync();
        await s.Session.ReceiveAsync(new EditMessage(1, MoveBox));
        Assert.Equal(["model", "editRejected:invalid", "model"], s.Types());
    }

    [Fact]
    public async Task Theme_follows_ready_and_changes_and_select_waits_for_the_first_model()
    {
        var s = new Setup();
        s.Session.Theme(ThemeKind.Dark);
        s.Session.Select(["S.T"]);
        Assert.Empty(s.Posted);
        await s.ReadyAsync();
        Assert.Equal(["theme", "model", "select"], s.Types());
        s.Session.Theme(ThemeKind.Light);
        Assert.Equal("""{"type":"theme","kind":"light"}""", s.Posted.Last());
    }

    [Fact]
    public async Task OpenAsCode_export_and_metricsChanged()
    {
        var s = new Setup();
        await s.ReadyAsync();
        var range = new Range(new Position(3, 0), new Position(3, 9));
        await s.Session.ReceiveAsync(new OpenAsCodeMessage(range));
        await s.Session.ReceiveAsync(new ExportMessage(ExportFormat.Svg));
        Assert.Equal([range, ExportFormat.Svg], s.Opened);
        var wider = Metrics with { CharWidth = 7 };
        await s.Session.ReceiveAsync(new MetricsChangedMessage(wider));
        Assert.Equal(wider, s.Renders.Last().Metrics);
    }

    [Fact]
    public async Task A_newer_render_cancels_the_older_one()
    {
        var s = new Setup();
        await s.ReadyAsync();
        var gate = new TaskCompletionSource<bool>();
        CancellationToken first = default;
        s.RenderHook = async (p, token) =>
        {
            first = token;
            s.RenderHook = null;
            await gate.Task;
        };
        var older = s.Session.RenderAsync();
        await s.Session.RenderAsync();
        gate.SetResult(true);
        await older;
        Assert.True(first.IsCancellationRequested);
        Assert.Equal(["model", "model"], s.Types());
    }

    [Fact]
    public async Task After_a_reload_select_waits_for_the_new_model()
    {
        var s = new Setup();
        await s.ReadyAsync();
        var gate = new TaskCompletionSource<bool>();
        s.RenderHook = async (_, _) =>
        {
            s.RenderHook = null;
            await gate.Task;
        };
        var reload = s.Session.ReceiveAsync(new ReadyMessage(Metrics));
        s.Session.Select(["S.T"]);
        gate.SetResult(true);
        await reload;
        Assert.Equal(["model", "model", "select"], s.Types());
    }

    [Fact]
    public async Task Nothing_is_posted_after_dispose()
    {
        var s = new Setup();
        await s.ReadyAsync();
        s.Session.Dispose();
        await s.Session.RenderAsync();
        s.Session.Theme(ThemeKind.Dark);
        Assert.Single(s.Posted);
    }

    [Fact]
    public async Task Nothing_is_posted_when_dispose_comes_during_a_render()
    {
        var s = new Setup();
        await s.ReadyAsync();
        var gate = new TaskCompletionSource<bool>();
        s.RenderHook = async (_, _) => await gate.Task;
        var render = s.Session.RenderAsync();
        s.Session.Dispose();
        gate.SetResult(true);
        await render;
        Assert.Single(s.Posted);
    }

    [Fact]
    public async Task Dispose_cancels_a_pending_debounced_render()
    {
        var s = new Setup(debounceMs: 50);
        await s.ReadyAsync();
        s.Version++;
        s.Session.DocumentChanged();
        s.Session.Dispose();
        await s.BackgroundAsync();
        Assert.Single(s.Renders);
    }

    [Fact]
    public async Task PullIn_without_a_model_or_references_does_nothing()
    {
        var s = new Setup();
        await s.Session.ReceiveAsync(new PullInMessage("S.T"));
        s.RenderJson = p => $$$"""{"documentVersion":{{{p.DocumentVersion}}},"diagnostics":[],"model":{"boxes":[{"id":"S.T"}]}}""";
        await s.ReadyAsync();
        await s.Session.ReceiveAsync(new PullInMessage("S.T"));
        Assert.Empty(s.Opened);
    }

    private sealed class Setup : ISessionDocument, ISessionEngine, ISessionHost
    {
        private readonly List<Task> background = [];

        public Setup(int debounceMs = 0) => Session = new DiagramSession(this, this, this, debounceMs);

        public DiagramSession Session { get; }

        public int Version { get; set; } = 1;

        public bool ApplyResult { get; set; } = true;

        public Func<RenderParams, string> RenderJson { get; set; } = p => ModelResult(p.DocumentVersion);

        public Func<RenderParams, CancellationToken, Task>? RenderHook { get; set; }

        public Exception? RenderError { get; set; }

        public Func<EditParams, EditResult> EditResult { get; set; } = p => new EditResult(p.DocumentVersion, [AnEdit]);

        public Exception? EditError { get; set; }

        public List<RenderParams> Renders { get; } = [];

        public List<EditParams> Edits { get; } = [];

        public List<IReadOnlyList<TextEdit>> Applied { get; } = [];

        public List<string> Posted { get; } = [];

        public List<object?> Opened { get; } = [];

        public List<string> Log { get; } = [];

        public string Uri => "file:///a.csd";

        int ISessionDocument.Version => Version;

        public string Text => $"text v{Version}";

        public static string ModelResult(int version) => $$"""{"documentVersion":{{version}},"diagnostics":[],"model":{{Model}}}""";

        public Task ReadyAsync() => Session.ReceiveAsync(new ReadyMessage(Metrics));

        public async Task BackgroundAsync()
        {
            while (background.Count > 0)
            {
                var all = background.ToArray();
                background.Clear();
                await Task.WhenAll(all);
            }
        }

        public List<string> Types() => Posted.Select(m => JsonNode.Parse(m)!).Select(m => (string)m["type"]! == "editRejected" ? $"editRejected:{m["reason"]}" : (string)m["type"]!).ToList();

        public Task<bool> ApplyEditsAsync(IReadOnlyList<TextEdit> edits)
        {
            Applied.Add(edits);
            return Task.FromResult(ApplyResult);
        }

        public async Task<JsonElement> RenderAsync(RenderParams parameters, CancellationToken cancellationToken)
        {
            Renders.Add(parameters);
            if (RenderHook is { } hook)
            {
                await hook(parameters, cancellationToken);
            }

            return RenderError is { } error ? throw error : JsonDocument.Parse(RenderJson(parameters)).RootElement;
        }

        public Task<EditResult> EditAsync(EditParams parameters, CancellationToken cancellationToken)
        {
            Edits.Add(parameters);
            return EditError is { } error ? Task.FromException<EditResult>(error) : Task.FromResult(EditResult(parameters));
        }

        public void Post(string message) => Posted.Add(message);

        public EditSettings Settings() => DiagramSessionTests.Settings;

        public void OpenAsCode(Range? range) => Opened.Add(range);

        public void Export(ExportFormat format) => Opened.Add(format);

        public void PullIn(IReadOnlyList<string> names) => Opened.Add(names);

        void ISessionHost.Log(string line) => Log.Add(line);

        public void Run(Func<Task> work) => background.Add(work());
    }
}
