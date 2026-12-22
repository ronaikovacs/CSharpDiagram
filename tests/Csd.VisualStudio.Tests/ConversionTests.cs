using Csd.Core.Contracts;
using Csd.VisualStudio.Commands;
using Range = Csd.Core.Contracts.Range;

namespace Csd.VisualStudio.Tests;

/// <summary>The conversion helpers: the cases of the VS Code extension's conversion.test.ts, plus the file search (T-0142).</summary>
public sealed class ConversionTests
{
    [Fact]
    public void Adds_to_the_active_diagram_else_the_only_open_one_else_asks()
    {
        Assert.Equal("a.csd", Conversion.ChooseTarget("a.csd", ["b.csd", "c.csd"]).Use);
        Assert.Equal("b.csd", Conversion.ChooseTarget(null, ["b.csd"]).Use);
        Assert.Equal(["b.csd", "c.csd"], Conversion.ChooseTarget(null, ["b.csd", "c.csd"]).Pick);
        Assert.True(Conversion.ChooseTarget(null, []).None);
    }

    [Theory]
    [InlineData("Orders.cs", false, "Orders.csd")]
    [InlineData("Orders.CS", false, "Orders.csd")]
    [InlineData("Orders", true, "Orders.csd")]
    [InlineData(".cs", false, "Diagram.csd")]
    public void Suggests_the_items_name(string name, bool folder, string expected) => Assert.Equal(expected, Conversion.SuggestedName(name, folder));

    [Fact]
    public void Limits_the_number_of_source_files()
    {
        var (files, truncated) = Conversion.LimitFiles([1, 2, 3], 2);
        Assert.Equal([1, 2], files);
        Assert.True(truncated);
        Assert.False(Conversion.LimitFiles([1, 2], 2).Truncated);
        Assert.Equal(["bin", "obj", "node_modules", ".git"], Conversion.SkippedFolders);
    }

    [Fact]
    public void Turns_diagnostics_into_warnings_and_notes()
    {
        var range = new Range(new Position(0, 0), new Position(0, 0));
        Diagnostic D(DiagnosticSeverity severity, string message) => new(range, severity, "CSD0200", message);
        var (warnings, infos) = Conversion.MessagesOf([D(DiagnosticSeverity.Warning, "w"), D(DiagnosticSeverity.Info, "i"), D(DiagnosticSeverity.Error, "e")]);
        Assert.Equal(["w", "e"], warnings);
        Assert.Equal(["i"], infos);
    }

    private static readonly SourceFile[] Sources =
    [
        new("a.cs", "namespace A;\npublic sealed class Order { }\npublic record struct Money(decimal Amount);\n"),
        new("b.cs", "public interface IOrderRepository<T> { }\npublic delegate void OrderHandler(Order o);\npublic enum State { A }\nclass OrderLine { }\n"),
        new("c.cs", "public partial class Order { }\n"),
    ];

    [Fact]
    public void Finds_classes_records_interfaces_delegates_and_enums_in_every_file_that_declares_one()
    {
        Assert.Equal(
            [new("Order", "a.cs"), new("Order", "c.cs"), new("Money", "a.cs"), new("IOrderRepository", "b.cs"), new("OrderHandler", "b.cs"), new Declaration("State", "b.cs")],
            Conversion.DeclarationsOf(["Order", "Money", "IOrderRepository", "OrderHandler", "State"], Sources));
    }

    [Fact]
    public void Matches_whole_names_only_and_skips_names_that_are_not_identifiers()
    {
        Assert.Empty(Conversion.DeclarationsOf(["Orde", "Line", "List", "a.b"], Sources));
        Assert.Empty(Conversion.DeclarationsOf(["Foo"], [new SourceFile("x.cs", "var x = delegate { Foo(); };")]));
    }

    [Fact]
    public void Counts_the_files_that_exist()
    {
        Assert.Equal("1 file already exists (of 12 to generate). Overwrite it?", Conversion.OverwriteQuestion(1, 12));
        Assert.Equal("3 files already exist (of 12 to generate). Overwrite them?", Conversion.OverwriteQuestion(3, 12));
    }

    [Theory]
    [InlineData("Shop/Orders/Order.cs", true)]
    [InlineData("Order{T}.cs", true)]
    [InlineData("", false)]
    [InlineData("../x.cs", false)]
    [InlineData("a/../../x.cs", false)]
    [InlineData("/x.cs", false)]
    [InlineData("C:/x.cs", false)]
    [InlineData("a\\b.cs", false)]
    [InlineData("a//b.cs", false)]
    [InlineData("./x.cs", false)]
    public void Accepts_relative_paths_inside_the_folder_only(string path, bool safe) => Assert.Equal(safe, Conversion.SafePath(path));

    [Theory]
    [InlineData(@"C:\s\Legacy\Sub\Deep\A.cs", @"C:\s\Legacy\Legacy.csproj")] // not the .csd's project (B-0002)
    [InlineData(@"c:\S\legacy\A.cs", @"C:\s\Legacy\Legacy.csproj")]
    [InlineData(@"C:\s\Shop\Tests\T.cs", @"C:\s\Shop\Tests\Tests.csproj")] // nested: the innermost
    [InlineData(@"C:\s\Shop\TestsOther\T.cs", @"C:\s\Shop\Shop.csproj")] // whole folder names only
    [InlineData(@"C:\s\A.cs", null)]
    [InlineData(@"C:\s\Legacy2\A.cs", null)]
    public void Finds_the_project_that_owns_a_file(string path, string? expected)
    {
        string[] projects = [@"C:\s\Shop\Shop.csproj", @"C:\s\Legacy\Legacy.csproj", @"C:\s\Shop\Tests\Tests.csproj", "{2150E333-8FDC-42A3-9474-1A3956D46DE8}", @"C:\s\Shop.slnx", "Miscellaneous Files"];

        Assert.Equal(expected, Conversion.OwningProject(projects, path));
    }

    [Fact]
    public void Finds_cs_files_below_folders_without_bin_obj_node_modules_and_git()
    {
        using var temp = new TempFolder();
        foreach (var file in new[] { "a.cs", "b.csd", "src/c.cs", "src/Deep/d.CS", "bin/x.cs", "obj/y.cs", "node_modules/z.cs", ".git/w.cs", "src/e.txt" })
        {
            temp.Write(file, "");
        }

        var found = Conversion.FindSources([temp.Path, temp.Path + @"\a.cs", temp.Path + @"\b.csd"]).Select(f => Conversion.RelativePath(temp.Path, f));

        Assert.Equal(["a.cs", "src/c.cs", "src/Deep/d.CS"], found);
    }

    [Fact]
    public void Stops_one_file_after_the_limit()
    {
        using var temp = new TempFolder();
        for (var i = 0; i < 5; i++)
        {
            temp.Write($"f{i}.cs", "");
        }

        Assert.Equal(3, Conversion.FindSources([temp.Path], limit: 2).Count);
    }

    [Fact]
    public void Paths_are_relative_to_the_root_with_slashes_or_full_outside_it()
    {
        Assert.Equal("Shop/Order.cs", Conversion.RelativePath(@"C:\s", @"C:\s\Shop\Order.cs"));
        Assert.Equal("C:/t/Order.cs", Conversion.RelativePath(@"C:\s", @"C:\t\Order.cs"));
        Assert.Equal("C:/sx/Order.cs", Conversion.RelativePath(@"C:\s", @"C:\sx\Order.cs"));
        Assert.Equal("C:/t/Order.cs", Conversion.RelativePath(null, @"C:\t\Order.cs"));
    }
}

/// <summary>A folder that is deleted afterwards.</summary>
internal sealed class TempFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "csd-test-" + Guid.NewGuid().ToString("N"));

    public TempFolder() => Directory.CreateDirectory(Path);

    public string Write(string relative, string text)
    {
        var full = System.IO.Path.Combine(Path, relative.Replace('/', '\\'));
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
        return full;
    }

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
