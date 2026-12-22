using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Csd.VisualStudio.Tests;

/// <summary>Checks the built VSIX (T-0131): version, engine and canvas inside.</summary>
public sealed class PackagingTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    internal static string RepoRootPath => RepoRoot;

    [Fact]
    public void VsixVersionEqualsTheVsCodeExtension()
    {
        var package = File.ReadAllText(Path.Combine(RepoRoot, "packages", "vscode", "package.json"));
        var expected = Regex.Match(package, "\"version\":\\s*\"(\\d+\\.\\d+\\.\\d+)").Groups[1].Value;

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
    [InlineData("Images/Csd.imagemanifest")]
    [InlineData("Marketplace/LICENSE.txt")]
    [InlineData("Marketplace/icon.png")]
    [InlineData("Marketplace/THIRD-PARTY-NOTICES.md")]
    public void VsixContains(string path)
    {
        using var vsix = OpenVsix();

        Assert.Contains(vsix.Entries, e => e.FullName.Replace('\\', '/') == path);
    }

    [Fact]
    public void ManifestNamesTheMarketplaceFilesItShips()
    {
        using var vsix = OpenVsix();
        using var manifest = vsix.GetEntry("extension.vsixmanifest")!.Open();
        var metadata = XDocument.Load(manifest).Descendants().First(e => e.Name.LocalName == "Metadata");
        foreach (var name in new[] { "License", "Icon", "PreviewImage" })
        {
            var path = metadata.Elements().Single(e => e.Name.LocalName == name).Value.Replace('\\', '/');
            Assert.Contains(vsix.Entries, e => e.FullName.Replace('\\', '/') == path);
        }
    }

    [Fact]
    public void ShortDescriptionFitsTheMarketplace()
    {
        using var vsix = OpenVsix();
        using var manifest = vsix.GetEntry("extension.vsixmanifest")!.Open();
        var description = XDocument.Load(manifest).Descendants().First(e => e.Name.LocalName == "Description").Value;

        // The Marketplace cuts longer ones (T-0151).
        Assert.InRange(description.Length, 1, 200);
    }

    [Fact]
    public void CsdFilesHaveTheIconOfTheImageManifest()
    {
        using var vsix = OpenVsix();
        var pkgdef = Read(vsix.Entries.Single(e => e.FullName.EndsWith(".pkgdef", StringComparison.OrdinalIgnoreCase)));
        var moniker = Regex.Match(pkgdef, @"\[\$RootKey\$\\ShellFileAssociations\\\.csd\]\s+""DefaultIconMoniker""=""([^"":]+):(\d+)""", RegexOptions.IgnoreCase);
        Assert.True(moniker.Success, "No icon registered for .csd.");

        var images = XDocument.Parse(Read(vsix.GetEntry("Images/Csd.imagemanifest")!).TrimStart('\uFEFF'));
        string Symbol(string name) => images.Descendants().Single(e => e.Attribute("Name")?.Value == name).Attribute("Value")!.Value.Trim('{', '}');
        Assert.Equal(Symbol("CsdImages"), moniker.Groups[1].Value, ignoreCase: true);
        Assert.Equal(Symbol("CsdFile"), moniker.Groups[2].Value);

        // Visual Studio takes only an image compiled into an assembly that it can find; anything else shows no icon, without an error.
        Assert.Equal("/Csd.VisualStudio;Component/Images/CsdFile.xaml", images.Descendants().Single(e => e.Name.LocalName == "Source").Attribute("Uri")!.Value);
        Assert.Matches(@"\[\$RootKey\$\\BindingPaths\\\{[^}]+\}\]\s+""\$PackageFolder\$""=""""", pkgdef);
        using var dll = new MemoryStream();
        using (var entry = vsix.GetEntry("Csd.VisualStudio.dll")!.Open())
        {
            entry.CopyTo(dll);
        }

        using var stream = System.Reflection.Assembly.Load(dll.ToArray()).GetManifestResourceStream("Csd.VisualStudio.g.resources")!;
        using var resources = new System.Resources.ResourceReader(stream);
        Assert.Contains("images/csdfile.baml", resources.Cast<System.Collections.DictionaryEntry>().Select(e => (string)e.Key));
    }

    [Fact]
    public void PublishManifestNamesThePublisherTheInternalNameAndAnExistingOverview()
    {
        var folder = Path.Combine(RepoRoot, "src", "Csd.VisualStudio", "Marketplace");
        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "publishManifest.json")));
        var root = json.RootElement;
        Assert.Equal("ronaikovacs", root.GetProperty("publisher").GetString());
        Assert.Equal("csd-visualstudio", root.GetProperty("identity").GetProperty("internalName").GetString());
        Assert.True(File.Exists(Path.Combine(folder, root.GetProperty("overview").GetString()!)));
        Assert.InRange(root.GetProperty("categories").GetArrayLength(), 1, 3);
        var overview = File.ReadAllText(Path.Combine(folder, "overview.md"));
        // VsixPublisher uploads only the overview: images must be absolute URLs.
        Assert.DoesNotMatch(@"!\[[^\]]*\]\((?!https://)", overview);
        Assert.DoesNotMatch(@"<img\s[^>]*src=""(?!https://)", overview);
    }

    [Fact]
    public void NoticesNameEveryThirdPartyLibraryOfTheEngine()
    {
        var notices = File.ReadAllText(Path.Combine(RepoRoot, "src", "Csd.VisualStudio", "Marketplace", "THIRD-PARTY-NOTICES.md"));
        using var vsix = OpenVsix();
        var libraries = vsix.Entries.Select(e => e.FullName.Replace('\\', '/'))
            .Where(n => n.StartsWith("engine/", StringComparison.Ordinal) && n.EndsWith(".dll", StringComparison.Ordinal) && n.IndexOf('/', 7) < 0)
            .Select(n => Path.GetFileNameWithoutExtension(n))
            .Where(n => !n.StartsWith("Csd.", StringComparison.Ordinal));
        foreach (var library in libraries)
        {
            // Package names may differ from the file (Threading.Only → Threading.dll; Roslyn's resource folders are skipped above).
            var name = library.Split('.').Length > 2 ? string.Join(".", library.Split('.').Take(3)) : library;
            Assert.True(notices.Contains(name) || notices.Contains(library.Split('.')[0] + "." + library.Split('.')[1]), $"{library} is not in the notices");
        }
    }

    [Fact]
    public void VsixShipsNoLibraryThatVisualStudioProvides()
    {
        using var vsix = OpenVsix();
        var shipped = vsix.Entries.Where(e => !e.FullName.StartsWith("engine", StringComparison.Ordinal)).Select(e => e.FullName).ToList();

        Assert.DoesNotContain(shipped, e => e.EndsWith("StreamJsonRpc.dll", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(shipped, e => e.IndexOf("Microsoft.CodeAnalysis", StringComparison.OrdinalIgnoreCase) >= 0);
        Assert.DoesNotContain(shipped, e => e.EndsWith("System.Collections.Immutable.dll", StringComparison.OrdinalIgnoreCase) || e.EndsWith("System.Reflection.Metadata.dll", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(shipped, e => e.EndsWith("System.Text.Json.dll", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(shipped, e => e.IndexOf("WebView2", StringComparison.OrdinalIgnoreCase) >= 0);
        Assert.DoesNotContain(shipped, e => e.StartsWith("runtimes", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void HostUsesOnlyTheContractSourcesOfCsdCore()
    {
        var project = XDocument.Load(Path.Combine(RepoRoot, "src", "Csd.VisualStudio", "Csd.VisualStudio.csproj"));
        var items = project.Descendants().Where(e => e.Name.LocalName is "Compile" or "ProjectReference").Select(e => e.Attribute("Include")?.Value ?? "").ToList();

        Assert.DoesNotContain(items, i => i.Contains("Csd.Core") && !i.Contains(@"Csd.Core\Contracts\"));
        Assert.DoesNotContain(project.Descendants(), e => e.Name.LocalName == "ProjectReference");
    }

    private static string Read(ZipArchiveEntry entry)
    {
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }

    private static ZipArchive OpenVsix()
    {
        // The VSIX of the same configuration as this test assembly (bin/<configuration>/net48).
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var vsix = Path.Combine(RepoRoot, "src", "Csd.VisualStudio", "bin", configuration, "net48", "Csd.VisualStudio.vsix");
        return File.Exists(vsix) ? ZipFile.OpenRead(vsix) : throw new InvalidOperationException("No VSIX at " + vsix);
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
