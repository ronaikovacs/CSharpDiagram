using Csd.Core.Contracts;
using Csd.Core.Model;
using A = Csd.Core.Model.DiagramAttribute;

namespace Csd.Core.Tests.Model;

/// <summary>One positive and one negative case per Model diagnostic (phase 03 contract table).</summary>
public class ModelDiagnosticTests
{
    private static CsdModel Parse(string body) => CsdParser.Parse("using Csd;\n" + body);

    public static TheoryData<string, string, DiagnosticSeverity> Positive() => new()
    {
        { "CSD0001", "class T { [diagram: Title(\"x\")] int a; }", DiagnosticSeverity.Warning },
        { "CSD0002", "class T { void M() { } }", DiagnosticSeverity.Warning },
        { "CSD0003", "[Position(1, 2), Position(3, 4)] class T {}", DiagnosticSeverity.Warning },
        { "CSD0004", "[Csd.Bogus] class T {}", DiagnosticSeverity.Warning },
        { "CSD0005", "class T { [Position(1, 2)] int a; }", DiagnosticSeverity.Warning },
        { "CSD0006", "[Position(1)] class T {}", DiagnosticSeverity.Warning },
        { "CSD0007", "[Color(\"#12345\")] class T {}", DiagnosticSeverity.Warning },
        { "CSD0008", "class T { [From(Side.Top, 1.5)] Line a; }", DiagnosticSeverity.Warning },
        { "CSD0009", "class T { [From(Side.Top), Draw(0, 20)] Line a; }", DiagnosticSeverity.Warning },
        { "CSD0010", "class T { [Composition, NoEdge] Line a; }", DiagnosticSeverity.Warning },
        { "CSD0011", "class T { void M([ShowDependencies(DependencySource.Parameter)] Cart c); }", DiagnosticSeverity.Warning },
        { "CSD0012", "[Note(\"x\", 1, 2)] class T {} class Note {}", DiagnosticSeverity.Info },
        { "CSD0013", "[diagram: Version(\"9.0\")]\nclass T {}", DiagnosticSeverity.Warning },
        { "CSD0014", "class T { [Composition(\"1..*\")] Line a; }", DiagnosticSeverity.Warning },
    };

    [Theory]
    [MemberData(nameof(Positive))]
    public void Reported(string code, string text, DiagnosticSeverity severity)
    {
        var diagnostic = Assert.Single(Parse(text).Diagnostics);

        Assert.Equal((code, severity), (diagnostic.Code, diagnostic.Severity));
        Assert.False(string.IsNullOrWhiteSpace(diagnostic.Message));
    }

    public static TheoryData<string, string> Negative() => new()
    {
        { "CSD0001", "[diagram: Title(\"x\")]\nclass T {}" },
        { "CSD0002", "class T { void M(); int P { get; } }" },
        { "CSD0003", "[Note(\"a\", 1, 2), Note(\"b\", 3, 4), Draw<IA>(10), Draw<IB>(20)] class T : IA, IB {}" },
        { "CSD0004", "[Csd.Hide] class T {}" },
        { "CSD0005", "class T { [Composition] Line a; }" },
        { "CSD0006", "[Position(1, 2)] class T {}" },
        { "CSD0007", "[Color(\"Moccasin\"), Collapsed] class T {} [Color(\"#ffeecc80\")] class U {} [Color(\"#a1b2c3\")] class V {}" },
        { "CSD0008", "class T { [From(Side.Top, 0), To(Side.Left, 1)] Line a; }" },
        { "CSD0009", "class T { [From(Side.Top), Draw(20, -40, 0)] Line a; }" },
        { "CSD0010", "class T { [Composition] Line a; [NoEdge] Line b; }" },
        { "CSD0011", "[ShowDependencies(DependencySource.Parameter)] class T { [HideDependencies(DependencySource.All)] void M([ShowDependencies] Cart c); }" },
        { "CSD0012", "[Csd.Note(\"x\", 1, 2)] class T {} class Note {}" },
        { "CSD0013", "[diagram: Version(\"0.1\")]\nclass T {}" },
        { "CSD0014", "[diagram: Version(\"0.1\")] class T { [Composition(\"1..*\"), Label(\"a\", 1, 2)] Line a; }" },
    };

    [Theory]
    [MemberData(nameof(Negative))]
    public void NotReported(string code, string text)
    {
        var diagnostics = Parse(text).Diagnostics;

        Assert.DoesNotContain(diagnostics, d => d.Code == code);
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void EveryCodeHasACase()
    {
        var codes = Enumerable.Range(1, 14).Select(i => $"CSD{i:0000}");

        Assert.Equal(codes, Positive().Select(row => (string)row[0]));
        Assert.Equal(codes, Negative().Select(row => (string)row[0]));
    }

    [Fact]
    public void SetTwiceAcrossPartsWarnsOnTheLaterOne()
    {
        var model = Parse("[Position(1, 2)] partial class T {}\n[Position(3, 4)] partial class T {}");

        var diagnostic = Assert.Single(model.Diagnostics);
        Assert.Equal(("CSD0003", 1), (diagnostic.Code, diagnostic.Range.Start.Line - 1));
        Assert.Equal(2, model.FindType("T")!.Attributes.OfType<A.Position>().Count());
    }

    [Fact]
    public void SetTwiceAtFileLevel()
    {
        var model = Parse("[diagram: Title(\"a\")]\n[diagram: Title(\"b\")]\nclass T {}");

        Assert.Equal("CSD0003", Assert.Single(model.Diagnostics).Code);
        Assert.Equal("b", model.File.Title);
    }

    [Fact]
    public void MemberFormDrawTwiceIsSetTwice()
    {
        Assert.Equal("CSD0003", Assert.Single(Parse("class T { [From(Side.Top), Draw(10), Draw(20)] Line a; }").Diagnostics).Code);
    }

    [Fact]
    public void InvalidColourAndPathBecomeInvalid()
    {
        var model = Parse("[Color(\"nocolour\")] class T { [From(Side.Top), Draw] Line a; }");

        var type = model.FindType("T")!;
        Assert.IsType<A.Invalid>(Assert.Single(type.Attributes));
        Assert.IsType<A.Invalid>(Assert.Single(type.Members).Attributes[1]);
        Assert.Equal(["CSD0007", "CSD0009"], model.Diagnostics.Select(d => d.Code));
    }

    [Fact]
    public void AnchorIsClamped()
    {
        var model = Parse("class T { [From(Side.Top, -0.5), To(Side.Left, 2)] Line a; }");

        var attributes = Assert.Single(model.FindType("T")!.Members).Attributes;
        Assert.Equal(0, Assert.IsType<A.From>(attributes[0]).At);
        Assert.Equal(1, Assert.IsType<A.To>(attributes[1]).At);
        Assert.Equal(2, model.Diagnostics.Count(d => d.Code == "CSD0008"));
    }

    [Fact]
    public void ParameterSourcesAreIgnored()
    {
        var parameter = Assert.Single(Assert.Single(Parse("class T { void M([HideDependencies(DependencySource.Parameter)] Cart c); }").FindType("T")!.Members).Parameters);

        var hide = Assert.IsType<A.HideDependencies>(Assert.Single(parameter.Attributes));
        Assert.Equal((DependencySource.All, false), (hide.Sources, hide.SourcesGiven));
    }

    [Fact]
    public void UnsupportedVersionIsKept()
    {
        Assert.Equal("9.0", Parse("[diagram: Version(\"9.0\")]\nclass T {}").File.Version);
    }
}
