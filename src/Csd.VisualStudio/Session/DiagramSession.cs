using System.Text;
using System.Text.Json;
using Csd.Core.Contracts;

namespace Csd.VisualStudio.Session;

/// <summary>
/// The Mediator between one canvas and the engine for one document (diagram-contract 2.1–2.3),
/// ported from <c>packages/vscode/src/diagramSession.ts</c>. No Visual Studio types: everything comes in as ports.
/// </summary>
public sealed class DiagramSession : IDisposable
{
    public const int RenderDebounceMs = 150;

    private readonly ISessionDocument document;
    private readonly ISessionEngine engine;
    private readonly ISessionHost host;
    private readonly int debounceMs;
    private TextMetrics? metrics;
    private ThemeKind? themeKind;
    private string? lastMessage;
    private int lastMessageVersion;
    private IReadOnlyList<string>? pendingSelect;
    private CancellationTokenSource? debounce;
    private CancellationTokenSource? renderCancel;
    private int renderSeq;
    private bool disposed;

    public DiagramSession(ISessionDocument document, ISessionEngine engine, ISessionHost host, int debounceMs = RenderDebounceMs)
    {
        this.document = document;
        this.engine = engine;
        this.host = host;
        this.debounceMs = debounceMs;
    }

    /// <summary>The metrics the canvas reported, if it has.</summary>
    public TextMetrics? TextMetrics => metrics;

    /// <summary>The last model the engine could build, as raw JSON.</summary>
    public JsonElement? Model { get; private set; }

    public async Task ReceiveAsync(CanvasMessage message)
    {
        switch (message)
        {
            case ReadyMessage ready:
                // A reloaded canvas sends ready again: hold selections until it has a model.
                lastMessage = null;
                metrics = ready.Metrics;
                if (themeKind is { } kind)
                {
                    Post(new ThemeMessage(kind));
                }

                await RenderAsync();
                return;
            case MetricsChangedMessage changed:
                metrics = changed.Metrics;
                await RenderAsync();
                return;
            case EditMessage edit:
                await EditAsync(edit.DocumentVersion, edit.Edit);
                return;
            case OpenAsCodeMessage open:
                host.OpenAsCode(open.Range);
                return;
            case ExportMessage export:
                host.Export(export.Format);
                return;
            case PullInMessage pullIn:
                var names = References(pullIn.Box);
                if (names.Count > 0)
                {
                    host.PullIn(names);
                }

                return;
        }
    }

    /// <summary>The text changed (typing, undo, an applied edit): render again after a short pause (2.2, D-59).</summary>
    public void DocumentChanged()
    {
        if (metrics is null || disposed)
        {
            return;
        }

        debounce?.Cancel();
        var token = (debounce = new CancellationTokenSource()).Token;
        host.Run(async () =>
        {
            try
            {
                await Task.Delay(debounceMs, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            // The delay can end just before a newer change cancels it.
            if (!token.IsCancellationRequested)
            {
                await RenderAsync();
            }
        });
    }

    /// <summary>Select elements; waits for the first model if the canvas has none yet.</summary>
    public void Select(IReadOnlyList<string> ids)
    {
        if (lastMessage is null)
        {
            pendingSelect = ids.ToList();
        }
        else
        {
            Post(new SelectMessage(ids));
        }
    }

    public void Theme(ThemeKind kind)
    {
        themeKind = kind;
        if (metrics is not null)
        {
            Post(new ThemeMessage(kind));
        }
    }

    public void Dispose()
    {
        disposed = true;
        debounce?.Cancel();
        debounce?.Dispose();
        debounce = null;
        renderCancel?.Cancel();
    }

    /// <summary>Renders the current text and sends `model`; a result older than a later request or the document is dropped.</summary>
    public async Task RenderAsync()
    {
        debounce?.Cancel();
        if (metrics is not { } current || disposed)
        {
            return;
        }

        var seq = ++renderSeq;
        // An obsolete render is cancelled (diagram-contract 6.1); its result would be dropped anyway.
        renderCancel?.Cancel();
        var cancel = renderCancel = new CancellationTokenSource();
        var documentVersion = document.Version;
        string message;
        JsonElement? model = null;
        try
        {
            var result = await engine.RenderAsync(new RenderParams(document.Uri, documentVersion, document.Text, current), cancel.Token);
            model = result.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.Object ? m.Clone() : null;
            message = ModelJson(result.GetProperty("documentVersion").GetInt32(), result.GetProperty("diagnostics").GetRawText(), model?.GetRawText());
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            if (seq != renderSeq)
            {
                return;
            }

            host.Log($"render failed: {error.Message}");
            message = ModelJson(documentVersion, JsonSerializer.Serialize(new[] { HostDiagnostic(error.Message) }, ContractJson.Options), null);
        }
        finally
        {
            // Cleared before disposing, so a later Cancel never meets a disposed source.
            if (renderCancel == cancel)
            {
                renderCancel = null;
            }

            cancel.Dispose();
        }

        if (seq != renderSeq || document.Version != documentVersion || disposed)
        {
            return;
        }

        if (model is not null)
        {
            Model = model;
        }

        lastMessage = message;
        lastMessageVersion = documentVersion;
        host.Post(message);
        if (pendingSelect is { } ids)
        {
            pendingSelect = null;
            Post(new SelectMessage(ids));
        }
    }

    /// <summary>T-0111: Arrange All from a command, as if the canvas had sent `arrange`.</summary>
    public Task ArrangeAllAsync() => EditAsync(document.Version, new ArrangeEdit());

    private async Task EditAsync(int documentVersion, CanvasEdit edit)
    {
        if (metrics is not { } current || documentVersion != document.Version)
        {
            await RejectStaleAsync();
            return;
        }

        EditResult result;
        try
        {
            result = await engine.EditAsync(new EditParams(document.Uri, documentVersion, document.Text, current, edit, host.Settings()), CancellationToken.None);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            if (error is not EngineCallException { Code: ErrorCodes.InvalidEdit or ErrorCodes.UnreadableText })
            {
                host.Log($"edit failed: {error.Message}");
            }

            Post(new EditRejectedMessage(RejectReason.Invalid, error.Message));
            return;
        }

        if (document.Version != documentVersion)
        {
            // The text changed while the engine worked: these edits belong to the old text.
            await RejectStaleAsync();
            return;
        }

        if (result.Edits.Count == 0)
        {
            // Nothing changes, so no new model follows: send the current one again (2.3 step 7, P-03).
            await ResendAsync();
            return;
        }

        if (result.Renamed is { Count: > 0 } renamed)
        {
            // D-110: before the new model, so the canvas keeps the renamed selection.
            Post(new RenamedMessage(renamed));
        }

        if (!await document.ApplyEditsAsync(result.Edits))
        {
            Post(new EditRejectedMessage(RejectReason.Invalid, "The edit could not be applied to the document."));
            await ResendAsync();
            return;
        }

        if (result.Added is { Count: > 0 } added)
        {
            // D-156: new members are selected once the text has them.
            Post(new SelectMessage(added));
        }

        // Applied: the buffer change calls DocumentChanged, which delivers the new model (2.3 step 6).
    }

    private async Task RejectStaleAsync()
    {
        Post(new EditRejectedMessage(RejectReason.Stale));
        await RenderAsync();
    }

    private async Task ResendAsync()
    {
        if (lastMessage is not null && lastMessageVersion == document.Version)
        {
            Post(lastMessage);
        }
        else
        {
            await RenderAsync();
        }
    }

    private List<string> References(string box)
    {
        if (Model is { } model && model.TryGetProperty("boxes", out var boxes) && boxes.ValueKind == JsonValueKind.Array)
        {
            foreach (var b in boxes.EnumerateArray())
            {
                if (b.ValueKind == JsonValueKind.Object && b.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && id.GetString() == box)
                {
                    return b.TryGetProperty("references", out var refs) && refs.ValueKind == JsonValueKind.Array
                        ? refs.EnumerateArray().Where(r => r.ValueKind == JsonValueKind.String).Select(r => r.GetString()!).ToList()
                        : [];
                }
            }
        }

        return [];
    }

    private void Post(HostMessage message) => Post(JsonSerializer.Serialize(message, ContractJson.Options));

    private void Post(string message)
    {
        if (!disposed)
        {
            host.Post(message);
        }
    }

    private static string ModelJson(int documentVersion, string diagnostics, string? model)
    {
        var json = new StringBuilder("{\"type\":\"model\",\"documentVersion\":").Append(documentVersion).Append(",\"diagnostics\":").Append(diagnostics);
        if (model is not null)
        {
            json.Append(",\"model\":").Append(model);
        }

        return json.Append('}').ToString();
    }

    /// <summary>A problem of the host itself (no runtime, engine down), shown by the canvas like a text error.</summary>
    private static Diagnostic HostDiagnostic(string message) =>
        new(new Range(new Position(0, 0), new Position(0, 0)), DiagnosticSeverity.Error, "CSD-HOST", message);
}
