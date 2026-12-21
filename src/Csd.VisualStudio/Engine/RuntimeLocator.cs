namespace Csd.VisualStudio.Engine;

/// <summary>
/// Finds a `dotnet.exe` that can run the engine (ADR 0012): an installed .NET 10 or later
/// (<c>DOTNET_ROOT</c>, then the default folder), then the copy inside Visual Studio. <see langword="null"/>: none,
/// so the host shows <em>Download .NET 10</em>.
/// </summary>
public sealed class RuntimeLocator
{
    public const int MinimumMajor = 10;

    private readonly Func<string, string?> environment;
    private readonly Func<string, bool> fileExists;
    private readonly Func<string, IEnumerable<string>> directories;
    private readonly string? visualStudioFolder;

    /// <param name="visualStudioFolder">Visual Studio's install folder (the parent of <c>Common7</c>), if known.</param>
    public RuntimeLocator(Func<string, string?> environment, Func<string, bool> fileExists, Func<string, IEnumerable<string>> directories, string? visualStudioFolder)
    {
        this.environment = environment;
        this.fileExists = fileExists;
        this.directories = directories;
        this.visualStudioFolder = visualStudioFolder;
    }

    /// <summary>The real machine.</summary>
    public static RuntimeLocator ForMachine(string? visualStudioFolder) => new(
        Environment.GetEnvironmentVariable,
        File.Exists,
        path => Directory.Exists(path) ? Directory.EnumerateDirectories(path) : [],
        visualStudioFolder);

    public string? Find()
    {
        foreach (var root in Installed())
        {
            if (HasRuntime(root))
            {
                return Path.Combine(root, "dotnet.exe");
            }
        }

        if (visualStudioFolder is null)
        {
            return null;
        }

        // <install>\dotnet\net10.0\runtime (undocumented, so only a fallback); a later Visual Studio may ship net11.0 etc.
        return directories(Path.Combine(visualStudioFolder, "dotnet"))
            .Select(dir => (dir, major: Major(Path.GetFileName(dir).StartsWith("net", StringComparison.OrdinalIgnoreCase) ? Path.GetFileName(dir).Substring(3) : "")))
            .Where(x => x.major >= MinimumMajor)
            .OrderByDescending(x => x.major)
            .Select(x => Path.Combine(x.dir, "runtime"))
            .Where(HasRuntime)
            .Select(root => Path.Combine(root, "dotnet.exe"))
            .FirstOrDefault();
    }

    private IEnumerable<string> Installed()
    {
        if (environment("DOTNET_ROOT") is { Length: > 0 } root)
        {
            yield return root;
        }

        // ProgramW6432 is the 64-bit folder even in a 32-bit process.
        if ((environment("ProgramW6432") ?? environment("ProgramFiles")) is { Length: > 0 } programFiles)
        {
            yield return Path.Combine(programFiles, "dotnet");
        }
    }

    private bool HasRuntime(string root) =>
        fileExists(Path.Combine(root, "dotnet.exe"))
        && directories(Path.Combine(root, "shared", "Microsoft.NETCore.App")).Any(dir => Major(Path.GetFileName(dir)) >= MinimumMajor);

    private static int Major(string version)
    {
        var dot = version.IndexOf('.');
        return int.TryParse(dot < 0 ? version : version.Substring(0, dot), out var major) ? major : -1;
    }
}
