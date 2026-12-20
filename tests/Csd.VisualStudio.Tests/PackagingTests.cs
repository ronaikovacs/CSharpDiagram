using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Csd.VisualStudio.Tests;

/// <summary>Checks the built VSIX (T-0131): version, engine and canvas inside.</summary>
public sealed class PackagingTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    [Fact]
    public void VsixVersionEqualsTheVsCodeExtension()
    {
        var package = File.ReadAllText(Path.Combine(RepoRoot, "packages", "vscode", "package.json"));
        var expected = Regex.Match(package, "\"version\":\\s*\"([^\"]+)\"").Groups[1].Value;

        using var vsix = OpenVsix();
        using var manifest = vsix.GetEntry("extension.vsixmanifest")!.Open();
        var identity = XDocument.Load(manifest).Descendants().First(e => e.Name.LocalName == "Identity");

        Assert.Equal(expected, identity.Attribute("Version")!.Value);
    }

    [Theory]
    [InlineData("engine/Csd.Engine.dll")]
    [InlineData("engine/Csd.Engine.runtimeconfig.json")]
    [InlineData("canvas/index.html")]
    [InlineData("canvas/webview.js")]
    public void VsixContains(string path)
    {
        using var vsix = OpenVsix();

        Assert.Contains(vsix.Entries, e => e.FullName.Replace('\\', '/') == path);
    }

    [Fact]
    public void VsixShipsNoLibraryThatVisualStudioProvides()
    {
        using var vsix = OpenVsix();
        var shipped = vsix.Entries.Where(e => !e.FullName.StartsWith("engine", StringComparison.Ordinal)).Select(e => e.Name).ToList();

        Assert.DoesNotContain("StreamJsonRpc.dll", shipped);
        Assert.DoesNotContain("System.Text.Json.dll", shipped);
        Assert.DoesNotContain("Microsoft.Web.WebView2.Core.dll", shipped);
    }

    [Fact]
    public void HostUsesOnlyTheContractSourcesOfCsdCore()
    {
        var project = XDocument.Load(Path.Combine(RepoRoot, "src", "Csd.VisualStudio", "Csd.VisualStudio.csproj"));
        var items = project.Descendants().Where(e => e.Name.LocalName is "Compile" or "ProjectReference").Select(e => e.Attribute("Include")?.Value ?? "").ToList();

        Assert.DoesNotContain(items, i => i.Contains("Csd.Core") && !i.Contains(@"Csd.Core\Contracts\"));
        Assert.DoesNotContain(project.Descendants(), e => e.Name.LocalName == "ProjectReference");
    }

    private static ZipArchive OpenVsix()
    {
        var bin = Path.Combine(RepoRoot, "src", "Csd.VisualStudio", "bin");
        var vsix = Directory.GetFiles(bin, "Csd.VisualStudio.vsix", SearchOption.AllDirectories)
            .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault()
            ?? throw new InvalidOperationException("No VSIX built under " + bin);
        return ZipFile.OpenRead(vsix);
    }

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Csd.VisualStudio.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Repository root not found.");
    }
}
