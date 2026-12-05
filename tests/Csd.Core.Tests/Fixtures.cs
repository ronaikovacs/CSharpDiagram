namespace Csd.Core.Tests;

/// <summary>Locates the shared fixtures in tests/fixtures (diagram-contract 10).</summary>
internal static class Fixtures
{
    /// <summary>The repository root (the folder with Csd.slnx).</summary>
    public static string RepositoryRoot { get; } = FindRoot();

    /// <summary>Full path of a fixture file.</summary>
    public static string Path(string fileName) => System.IO.Path.Combine(RepositoryRoot, "tests", "fixtures", fileName);

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(System.IO.Path.Combine(dir.FullName, "Csd.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Repository root (Csd.slnx) not found.");
    }
}
