using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace Csd.VisualStudio;

/// <summary>The <em>CSD</em> pane in the Output window: engine log and host events (T-0132). Thread-safe.</summary>
internal sealed class OutputPane
{
    private static readonly object FileLock = new();
    private static readonly Guid PaneId = new("7b1e5d0c-3f4a-4c8e-9a61-2d5c0e8f4b17");
    private readonly IVsOutputWindowPane pane;

    private OutputPane(IVsOutputWindowPane pane) => this.pane = pane;

    public static async Task<OutputPane> CreateAsync(AsyncPackage package, CancellationToken cancellationToken)
    {
        await package.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var window = await package.GetServiceAsync(typeof(SVsOutputWindow)) as IVsOutputWindow
            ?? throw new InvalidOperationException("The Output window is not available.");
        var id = PaneId;
        window.CreatePane(ref id, "CSD", fInitVisible: 1, fClearWithSolution: 0);
        window.GetPane(ref id, out var pane);
        return new OutputPane(pane);
    }

    // OutputStringThreadSafe is documented as callable from any thread; the analyzer only sees the interface.
#pragma warning disable VSTHRD010
    public void WriteLine(string line)
    {
        pane.OutputStringThreadSafe(line + Environment.NewLine);
        // Development aid for the scripted check (docs in README.md): a copy of the log in a file.
        if (Environment.GetEnvironmentVariable("CSD_LOG_FILE") is { Length: > 0 } file)
        {
            lock (FileLock)
            {
                try
                {
                    File.AppendAllText(file, DateTime.Now.ToString("HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture) + " " + line + Environment.NewLine);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    // Only a development aid: never let it fail the caller.
                }
            }
        }
    }
#pragma warning restore VSTHRD010
}
