using Csd.Core.Contracts;
using Csd.Core.Model;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Tests.Model;

public class ImplementationWarningTests
{
    [Theory]
    [InlineData("public void Pay() { }", "{ }")]
    [InlineData("public int Total() => 1;", "=> 1")]
    [InlineData("public int Count { get { return 1; } }", "{ return 1; }")]
    [InlineData("public int Count { get => 1; }", "=> 1")]
    [InlineData("public int Count => 1;", "=> 1")]
    [InlineData("private int _count = 1;", "= 1")]
    [InlineData("public int Count { get; } = 1;", "= 1")]
    [InlineData("public T(int x) : base(x);", ": base(x)")]
    [InlineData("public static T operator +(T a, T b) => a;", "=> a")]
    public void ImplementationGivesWarningAndMemberStays(string member, string flagged)
    {
        var text = $"class T {{ {member} }}";
        var model = CsdParser.Parse(text);

        var diagnostic = Assert.Single(model.Diagnostics);
        Assert.Equal(("CSD0002", DiagnosticSeverity.Warning), (diagnostic.Code, diagnostic.Severity));
        var start = text.IndexOf(flagged, StringComparison.Ordinal);
        Assert.Equal(new Range(new Position(0, start), new Position(0, start + flagged.Length)), diagnostic.Range);
        Assert.Single(model.FindType("T")!.Members);
    }

    [Fact]
    public void DeclarationsOnlyGiveNoWarning()
    {
        var model = CsdParser.Parse("class T { int a; int B { get; set; } void C(int x = 1); T(); event EventHandler E; }");

        Assert.Empty(model.Diagnostics);
    }
}
