using System.Text.Json;
using Csd.Core.Contracts;

namespace Csd.VisualStudio.Session;

/// <summary>The document as the session sees it (Adapter over the Visual Studio text buffer).</summary>
public interface ISessionDocument
{
    string Uri { get; }

    int Version { get; }

    string Text { get; }

    /// <summary>Applies all edits as one change, so one undo step undoes them (diagram-contract 2.3 step 5).</summary>
    Task<bool> ApplyEditsAsync(IReadOnlyList<TextEdit> edits);
}

/// <summary>The engine calls the session needs.</summary>
public interface ISessionEngine
{
    /// <summary>`diagram/render`; the result stays raw JSON, so the model reaches the canvas exactly as the engine wrote it.</summary>
    Task<JsonElement> RenderAsync(RenderParams parameters, CancellationToken cancellationToken);

    Task<EditResult> EditAsync(EditParams parameters, CancellationToken cancellationToken);
}

/// <summary>Everything else of the host: canvas, settings, commands, log and background work.</summary>
public interface ISessionHost
{
    /// <summary>Sends one host message (JSON) to the canvas.</summary>
    void Post(string message);

    EditSettings Settings();

    void OpenAsCode(Range? range);

    void Export(ExportFormat format);

    /// <summary>T-0112: offer the named types found in the solution and add the chosen ones.</summary>
    void PullIn(IReadOnlyList<string> names);

    void Log(string line);

    /// <summary>Runs work started by the session itself (the debounced render) on the UI thread, e.g. with the JoinableTaskFactory, and observes its errors: the session is not thread-safe.</summary>
    void Run(Func<Task> work);
}

/// <summary>An error response of the engine, with its JSON-RPC code (thrown by the engine Adapter).</summary>
public sealed class EngineCallException : Exception
{
    public EngineCallException(int code, string message)
        : base(message)
    {
        Code = code;
    }

    public EngineCallException()
    {
    }

    public EngineCallException(string message)
        : base(message)
    {
    }

    public EngineCallException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public int Code { get; }
}
