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
            foreach (var d in diagnostics.EnumerateArray())
            {
                var start = d.GetProperty("range").GetProperty("start");
                var task = new ErrorTask
                {
                    Document = path,
                    Line = start.GetProperty("line").GetInt32(),
                    Column = start.GetProperty("character").GetInt32(),
                    Text = $"{d.GetProperty("code").GetString()}: {d.GetProperty("message").GetString()}",
                    ErrorCategory = d.GetProperty("severity").GetString() switch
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

    public void Dispose()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        provider.Tasks.Clear();
        provider.Dispose();
    }
}
