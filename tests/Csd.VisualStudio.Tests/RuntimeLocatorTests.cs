using Csd.VisualStudio.Engine;

namespace Csd.VisualStudio.Tests;

/// <summary>ADR 0012 order on fake folders (T-0132).</summary>
public sealed class RuntimeLocatorTests
{
    private const string Vs = @"C:\VS";

    [Fact]
    public void Dotnet_root_with_net10_comes_first()
    {
        var fs = new FakeFolders(@"C:\custom", "10.0.16").And(@"C:\PF\dotnet", "10.0.16").And(@"C:\VS\dotnet\net10.0\runtime", "10.0.16");
        Assert.Equal(@"C:\custom\dotnet.exe", fs.Locator(dotnetRoot: @"C:\custom").Find());
    }

    [Fact]
    public void The_default_folder_comes_before_Visual_Studio()
    {
        var fs = new FakeFolders(@"C:\PF\dotnet", "11.0.1").And(@"C:\VS\dotnet\net10.0\runtime", "10.0.16");
        Assert.Equal(@"C:\PF\dotnet\dotnet.exe", fs.Locator().Find());
    }

    [Fact]
    public void An_installed_runtime_older_than_10_is_skipped_for_Visual_Studio_s_copy()
    {
        var fs = new FakeFolders(@"C:\PF\dotnet", "8.0.20").And(@"C:\VS\dotnet\net10.0\runtime", "10.0.16");
        Assert.Equal(@"C:\VS\dotnet\net10.0\runtime\dotnet.exe", fs.Locator().Find());
    }

    [Fact]
    public void The_newest_Visual_Studio_copy_is_used()
    {
        var fs = new FakeFolders(@"C:\VS\dotnet\net10.0\runtime", "10.0.16").And(@"C:\VS\dotnet\net11.0\runtime", "11.0.1").And(@"C:\VS\dotnet\net8.0\runtime", "8.0.1");
        Assert.Equal(@"C:\VS\dotnet\net11.0\runtime\dotnet.exe", fs.Locator().Find());
    }

    [Fact]
    public void Nothing_found_is_null()
    {
        var fs = new FakeFolders(@"C:\PF\dotnet", "9.0.1");
        Assert.Null(fs.Locator().Find());
        Assert.Null(fs.Locator(visualStudio: null).Find());
    }

    private sealed class FakeFolders
    {
        private readonly Dictionary<string, List<string>> dirs = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> files = new(StringComparer.OrdinalIgnoreCase);

        public FakeFolders(string root, string version) => And(root, version);

        public FakeFolders And(string root, string version)
        {
            files.Add(Path.Combine(root, "dotnet.exe"));
            Add(Path.Combine(root, "shared", "Microsoft.NETCore.App"), version);
            var parent = Path.GetDirectoryName(Path.GetDirectoryName(root) ?? "") ?? "";
            if (parent.EndsWith(@"\dotnet", StringComparison.OrdinalIgnoreCase) && Path.GetFileName(root) == "runtime")
            {
                Add(parent, Path.GetFileName(Path.GetDirectoryName(root))!);
            }

            return this;
        }

        public RuntimeLocator Locator(string? dotnetRoot = null, string? visualStudio = Vs) => new(
            name => name switch { "DOTNET_ROOT" => dotnetRoot, "ProgramFiles" => @"C:\PF", _ => null },
            files.Contains,
            path => dirs.TryGetValue(path, out var children) ? children.Select(c => Path.Combine(path, c)) : [],
            visualStudio);

        private void Add(string path, string child)
        {
            if (!dirs.TryGetValue(path, out var children))
            {
                dirs[path] = children = [];
            }

            children.Add(child);
        }
    }
}
