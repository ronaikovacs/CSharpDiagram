using System.Text.Json;
using Microsoft.VisualStudio.Shell;

namespace Csd.VisualStudio.Code;

/// <summary>Engine diagnostics of a diagram in the Error List; a double-click goes to the line (T-0136).</summary>
internal sealed class ErrorList : IDisposable
{
    private readonly ErrorListProvider provider;
    private readonly string path;
    private readonly Action<int, int> goTo;

    public ErrorList(IServiceProvider services, string path, Action<int, int> goTo)
    {
        provider = new ErrorListProvider(services) { ProviderName = "CSD" };
        this.path = path;
        this.goTo = goTo;
    }

    /// <summary>Replaces this document's problems with the diagnostics of a <c>model</c> message.</summary>
    public void Show(JsonElement diagnostics)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        provider.SuspendRefresh();
        try
        {
            provider.Tasks.Clear();
            foreach (var d in diagnostics.ValueKind == JsonValueKind.Array ? diagnostics.EnumerateArray() : default)
            {
                var start = d.TryGetProperty("range", out var range) && range.TryGetProperty("start", out var s) ? s : default;
                var task = new ErrorTask
                {
                    Document = path,
                    Line = Number(start, "line"),
                    Column = Number(start, "character"),
                    Text = $"{Text(d, "code")}: {Text(d, "message")}",
                    ErrorCategory = Text(d, "severity") switch
                    {
                        "error" => TaskErrorCategory.Error,
                        "warning" => TaskErrorCategory.Warning,
                        _ => TaskErrorCategory.Message,
                    },
                    Category = TaskCategory.BuildCompile,
                };
                task.Navigate += (sender, _) =>
                {
                    var t = (ErrorTask)sender!;
                    goTo(t.Line, t.Column);
                };
                provider.Tasks.Add(task);
            }
        }
        finally
        {
            provider.ResumeRefresh();
        }
    }

    private static int Number(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.TryGetInt32(out var n) ? n : 0;

    private static string Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";

    public void Dispose()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        provider.Tasks.Clear();
        provider.Dispose();
    }
}
