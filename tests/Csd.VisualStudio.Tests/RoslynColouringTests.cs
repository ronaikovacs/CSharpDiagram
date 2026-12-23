using Csd.VisualStudio.Code;

namespace Csd.VisualStudio.Tests;

/// <summary>Colouring with Roslyn and in-memory stubs (ADR 0014, T-0140).</summary>
public sealed class RoslynColouringTests
{
    private static readonly string Example = File.ReadAllText(Path.Combine(PackagingTests.RepoRootPath, "examples", "AbstractFactory", "AbstractFactory.csd"));

    [Theory]
    [InlineData("IGuiFactory", CsdColour.Interface)]
    [InlineData("WinButton", CsdColour.Class)]
    [InlineData("CreateButton", CsdColour.Method)]
    [InlineData("Position", CsdColour.Class)]
    [InlineData("ShowDependencies", CsdColour.Class)]
    [InlineData("DependencySource", CsdColour.Enum)]
    [InlineData("ReturnType", CsdColour.EnumMember)]
    [InlineData("Examples", CsdColour.Namespace)]
    public void The_example_gets_CSharp_colours(string word, CsdColour expected)
    {
        var spans = RoslynColouring.Classify(Example);
        var found = spans.Where(s => Example.Substring(s.Start, s.Length) == word).Select(s => s.Colour).ToList();
        Assert.Contains(expected, found);
    }

    [Fact]
    public void The_qualifier_attribute_is_a_class()
    {
        const string text = "using Csd;\nclass Shop { [Qualifier(\"sku\")] Dictionary<string, Shop> bySku; }";
        var colours = RoslynColouring.Classify(text);
        Assert.Contains(colours, c => c.Colour == CsdColour.Class && text.Substring(c.Start, c.Length) == "Qualifier");
    }

    [Fact]
    public void Declarations_and_uses_inside_the_file()
    {
        const string text = """
            namespace N;
            public enum Side { Top, Bottom }
            public class Shape<T>
            {
                public Shape(int size) { }
                public Side Edge { get; } = Side.Top;
                private int count;
                public void Draw(Canvas canvas) { var n = count; canvas.Paint(n); }
            }
            """;
        string Of(CsdColour c) => string.Join(" ", RoslynColouring.Classify(text).Where(s => s.Colour == c).Select(s => text.Substring(s.Start, s.Length)));
        Assert.Equal("Side Side Side", Of(CsdColour.Enum));
        Assert.Equal("Top Bottom Top", Of(CsdColour.EnumMember));
        Assert.Equal("Shape Shape Canvas", Of(CsdColour.Class));
        Assert.Equal("T", Of(CsdColour.TypeParameter));
        Assert.Equal("Draw", Of(CsdColour.Method).Split(' ')[0]);
        Assert.Equal("Edge", Of(CsdColour.Property));
        Assert.Equal("count count", Of(CsdColour.Field));
        Assert.Equal("size canvas canvas", Of(CsdColour.Parameter));
        Assert.Contains("var", Of(CsdColour.Keyword));
    }

    [Fact]
    public void Stubs_cover_keyword_names_both_arities_and_loop_variables()
    {
        const string text = "class A { @class One; Box Plain; Box<int> Typed; void M() { Mode m = Mode.@default; foreach (var item in new int[0]) { } } }";
        string Of(CsdColour c) => string.Join(" ", RoslynColouring.Classify(text).Where(s => s.Colour == c).Select(s => text.Substring(s.Start, s.Length)));
        Assert.Equal("A @class Box Box", Of(CsdColour.Class));
        Assert.Equal("Mode Mode", Of(CsdColour.Enum));
        Assert.Equal("@default", Of(CsdColour.EnumMember));
        Assert.Contains("item", Of(CsdColour.Local));
    }

    [Theory]
    [InlineData("")]
    [InlineData("class")]
    [InlineData("public class A : { void M( }")]
    [InlineData("[Draw<>(] enum E { A = , } \"unclosed")]
    [InlineData("namespace ; namespace X { class Y<T where T : > { } }")]
    [InlineData("/* unclosed comment")]
    public void Half_typed_text_never_throws(string text)
    {
        var spans = RoslynColouring.Classify(text);
        Assert.All(spans, s => Assert.True(s.Start >= 0 && s.Length > 0 && s.Start + s.Length <= text.Length));
    }

    [Fact]
    public void Every_prefix_of_the_example_colours_without_failing()
    {
        for (var n = 0; n <= Example.Length; n += 97)
        {
            var text = Example.Substring(0, n);
            Assert.All(RoslynColouring.Classify(text), s => Assert.True(s.Start + s.Length <= text.Length));
        }
    }

    /// <summary>ADR 0014: Visual Studio 18.13 has Roslyn 5.13 (binding redirect 0.0.0.0-5.13.0.0); a newer pin would not load there.</summary>
    [Fact]
    public void The_pinned_Roslyn_is_not_newer_than_Visual_Studio_s()
    {
        var props = System.Xml.Linq.XDocument.Load(Path.Combine(PackagingTests.RepoRootPath, "Directory.Packages.props"));
        var version = props.Descendants("PackageVersion").Single(e => (string?)e.Attribute("Include") == "Microsoft.CodeAnalysis.CSharp").Attribute("Version")!.Value;
        Assert.True(new Version(version) <= new Version(5, 13), $"Microsoft.CodeAnalysis.CSharp {version} is newer than Visual Studio 18.13's Roslyn 5.13.");
    }

    [Fact]
    public void Colouring_the_example_is_fast_after_warm_up()
    {
        RoslynColouring.Classify(Example);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 5; i++)
        {
            RoslynColouring.Classify(Example);
        }

        Assert.True(watch.ElapsedMilliseconds / 5 < 100, $"{watch.ElapsedMilliseconds / 5} ms per run");
    }
}
