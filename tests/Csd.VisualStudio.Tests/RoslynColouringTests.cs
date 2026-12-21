using Csd.VisualStudio.Code;

namespace Csd.VisualStudio.Tests;

/// <summary>Spike T-0139: colouring with Roslyn and in-memory stubs.</summary>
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
