using System.Text.Json;
using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Diagram.Internal;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

public class BoxTests
{
    private static DiagramModel Build(string body, string file = "") =>
        DiagramBuilder.Build(CsdParser.Parse($"using Csd;\n{file}\nnamespace S;\n{body}"), TextMetrics.Default).Model;

    private static Box BoxOf(string body, string id = "S.T", string file = "") => Build(body, file).Boxes.Single(b => b.Id == id);

    private static string Line(string member, string style = "Uml")
    {
        var box = BoxOf($"class T {{ {member} }}", file: $"[diagram: MemberStyle(MemberStyleKind.{style})]");
        return Assert.Single(Assert.Single(box.Compartments).Lines).Text;
    }

    // --- 3.6 member display -----------------------------------------------------------------

    [Theory]
    [InlineData("private int _count;", "- _count : int", "- int _count")]
    [InlineData("public string Name { get; set; }", "+ Name : string", "+ string Name { get; set; }")]
    [InlineData("public Guid Id { get; }", "+ Id : Guid {readOnly}", "+ Guid Id { get; }")]
    [InlineData("public Guid Id { get; init; }", "+ Id : Guid {readOnly}", "+ Guid Id { get; init; }")]
    [InlineData("public void AddLine(Product product, int qty);", "+ AddLine(product : Product, qty : int)", "+ void AddLine(Product product, int qty)")]
    [InlineData("private decimal CalculateTotal();", "- CalculateTotal() : decimal", "- decimal CalculateTotal()")]
    [InlineData("public T(Guid id);", "+ T(id : Guid)", "+ T(Guid id)")]
    [InlineData("public event EventHandler Changed;", "+ «event» Changed : EventHandler", "+ event EventHandler Changed")]
    [InlineData("public Line this[int i] { get; }", "+ this[i : int] : Line", "+ Line this[int i] { get; }")]
    [InlineData("public static Money operator +(Money a, Money b);", "+ operator +(a : Money, b : Money) : Money", "+ Money operator +(Money a, Money b)")]
    [InlineData("public static implicit operator decimal(Money m);", "+ implicit operator(m : Money) : decimal", "+ implicit operator decimal(Money m)")]
    [InlineData("protected internal List<Dictionary<string,int>> M<TKey>(ref int a, out string? b, params int[] c);", "# M<TKey>(inout a : int, out b : string?, c : int[]) : List<Dictionary<string, int>>", "# List<Dictionary<string, int>> M<TKey>(ref int a, out string? b, params int[] c)")]
    [InlineData("void ILogger.Log(string m);", "- Log(m : string)", "- void Log(string m)")]
    [InlineData("int IList<A.B>.Count { get; }", "- Count : int {readOnly}", "- int Count { get; }")]
    [InlineData("internal (int, string) Pair();", "~ Pair() : (int, string)", "~ (int, string) Pair()")]
    public void MemberStyles(string member, string uml, string csharp)
    {
        Assert.Equal(uml, Line(member));
        Assert.Equal(csharp, Line(member, "CSharp"));
    }

    [Fact]
    public void EnumLiteralsInBothStyles()
    {
        var box = BoxOf("enum T { Draft, Placed }");

        var compartment = Assert.Single(box.Compartments);
        Assert.Equal(CompartmentKind.Literals, compartment.Kind);
        Assert.Equal(["Draft", "Placed"], compartment.Lines.Select(l => l.Text));
    }

    [Fact]
    public void StaticIsUnderlinedAndAbstractItalic()
    {
        var lines = Assert.Single(BoxOf("abstract class T { public static int Count(); public abstract void Run(); }").Compartments).Lines;

        Assert.Equal([(false, true), (true, false)], lines.Select(l => (l.Italic, l.Underline)));
    }

    // --- 3.6 members shown as edges ---------------------------------------------------------

    [Fact]
    public void MemberDrawnAsEdgeIsNotListed()
    {
        var box = BoxOf("class T { public Line Line { get; } public Guid Id { get; } [NoEdge] public Line Other { get; } public Missing M { get; } public Hidden H { get; } } class Line {} [Hide] class Hidden {}");

        Assert.Equal(["S.T::Id", "S.T::Other", "S.T::M", "S.T::H"], Assert.Single(box.Compartments).Lines.Select(l => l.Id));
    }

    [Fact]
    public void NoFieldsLeftMeansNoAttributesCompartment()
    {
        var box = BoxOf("class T { Line a; void M(); } class Line {}");

        Assert.Equal(CompartmentKind.Operations, Assert.Single(box.Compartments).Kind);
    }

    [Fact]
    public void HiddenMembersAndNestedTypesAreNotListed()
    {
        var box = BoxOf("class T { [Hide] int a; int b; class N {} }");

        Assert.Equal(["S.T::b"], Assert.Single(box.Compartments).Lines.Select(l => l.Id));
    }

    [Fact]
    public void RecordShowsSynthesizedMembers()
    {
        var box = BoxOf("record T(Guid Id, int Quantity);");

        Assert.Equal(["+ Id : Guid {readOnly}", "+ Quantity : int {readOnly}"], box.Compartments[0].Lines.Select(l => l.Text));
        Assert.Equal(["+ T(Id : Guid, Quantity : int)"], box.Compartments[1].Lines.Select(l => l.Text));
    }

    [Fact]
    public void DelegateShowsInvoke()
    {
        Assert.Equal("+ Invoke(order : Order) : bool", Assert.Single(Assert.Single(BoxOf("delegate bool T(Order order);").Compartments).Lines).Text);
    }

    // --- 3.7 headers -------------------------------------------------------------------------

    [Theory]
    [InlineData("class T {}", null, false, false)]
    [InlineData("abstract class T {}", null, true, false)]
    [InlineData("static class T {}", null, false, true)]
    [InlineData("interface T {}", "interface", false, false)]
    [InlineData("enum T { A }", "enumeration", false, false)]
    [InlineData("struct T {}", "struct", false, false)]
    [InlineData("record T;", "record", false, false)]
    [InlineData("record class T;", "record", false, false)]
    [InlineData("record struct T;", "record struct", false, false)]
    [InlineData("delegate void T();", "delegate", false, false)]
    public void Headers(string body, string? stereotype, bool italic, bool underline)
    {
        Assert.Equal(new BoxHeader("T", italic, underline, stereotype), BoxOf(body).Header);
    }

    [Fact]
    public void GenericHeader()
    {
        Assert.Equal("Repository<TKey, TValue>", BoxOf("class Repository<TKey, TValue> {}", "S.Repository`2").Header.Name);
    }

    [Fact]
    public void NestedHeaderNames()
    {
        // D-105: NoEdge no longer drops the nesting edge, so the nested type keeps its short name.
        var model = Build("class Order { enum State { A } [NoEdge] class Snapshot {} }");

        Assert.Equal("State", model.Boxes.Single(b => b.Id == "S.Order.State").Header.Name);
        Assert.Equal("Snapshot", model.Boxes.Single(b => b.Id == "S.Order.Snapshot").Header.Name);
    }

    [Fact]
    public void ShownNestedTypeOfHiddenContainerHasQualifiedName()
    {
        var model = Build("[Hide] class Order { [Show] enum State { A } }");

        Assert.Equal("Order.State", Assert.Single(model.Boxes).Header.Name);
    }

    [Fact]
    public void ShowTypeVisibility()
    {
        var model = Build("public class Order { enum State { A } private class Snapshot {} }", "[diagram: ShowTypeVisibility]");

        Assert.Equal(["+ Order", "- State", "- Snapshot"], model.Boxes.Select(b => b.Header.Name));
    }

    // --- Geometry ------------------------------------------------------------------------------

    [Fact]
    public void GeometryFollowsTheConventions()
    {
        var m = TextMetrics.Default;
        var box = BoxOf("interface T { void A(); void B(); }");

        var headerHeight = (2 * m.LineHeight) + m.Padding;
        var compartment = Assert.Single(box.Compartments);
        Assert.Equal(headerHeight, compartment.Top);
        Assert.Equal([headerHeight + m.LineHeight, headerHeight + (2 * m.LineHeight)], compartment.Lines.Select(l => l.Baseline));
        Assert.Equal(headerHeight + (2 * m.LineHeight) + m.Padding, box.Bounds.Height);
        // Sizes are whole units, rounded up (B-0001).
        Assert.Equal(Math.Ceiling(("«interface»".Length * m.CharWidth) + (2 * m.Padding)), box.Bounds.Width);
    }

    [Fact]
    public void SizeCollapsedAndColor()
    {
        var sized = BoxOf("[Size(300, 200), Color(\"Moccasin\")] class T { int a; }");
        Assert.Equal((300.0, 200.0, true, "moccasin"), (sized.Bounds.Width, sized.Bounds.Height, sized.Sized, sized.Fill));

        var collapsed = BoxOf("[Collapsed] class T { int a; }");
        Assert.Equal((true, 0, TextMetrics.Default.LineHeight + TextMetrics.Default.Padding), (collapsed.Collapsed, collapsed.Compartments.Count, collapsed.Bounds.Height));
    }

    [Fact]
    public void BoxCarriesDocSourceAndPositioned()
    {
        var box = BoxOf("/// <summary>Doc.</summary>\n[Position(1, 2)] class T {}");

        Assert.Equal(("Doc.", true, 4), (box.Doc, box.Positioned, box.Source.Start.Line));
    }

    [Fact]
    public void WideCharactersCountTwice()
    {
        Assert.Equal(6, TextMeasurer.Columns("ab注文"));
        Assert.Equal(4, TextMeasurer.Columns("a😀b"));
        Assert.Equal(3, TextMeasurer.Columns("äöü"));
        Assert.All(["🚀", "✅", "🫠", "🀄"], e => Assert.Equal(2, TextMeasurer.Columns(e)));
        Assert.Equal(Math.Ceiling((4 * TextMetrics.Default.CharWidth) + (2 * TextMetrics.Default.Padding)), BoxOf("class 注文 {}", "S.注文").Bounds.Width);
    }

    // --- Fixture -------------------------------------------------------------------------------

    [Fact]
    public void AbstractFactoryTextsMatchTheFixture()
    {
        var model = DiagramBuilder.Build(CsdParser.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.csd"))), TextMetrics.Default).Model;
        using var json = JsonDocument.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.model.json")));

        foreach (var expected in json.RootElement.GetProperty("model").GetProperty("boxes").EnumerateArray())
        {
            var box = model.Boxes.Single(b => b.Id == expected.GetProperty("id").GetString());
            var header = expected.GetProperty("header");
            Assert.Equal(header.GetProperty("name").GetString(), box.Header.Name);
            Assert.Equal(header.TryGetProperty("stereotype", out var s) ? s.GetString() : null, box.Header.Stereotype);
            Assert.Equal(
                expected.GetProperty("compartments").EnumerateArray().Select(c => $"{c.GetProperty("kind").GetString()}: {string.Join(" | ", c.GetProperty("lines").EnumerateArray().Select(l => l.GetProperty("text").GetString()))}"),
                box.Compartments.Select(c => $"{JsonNamingPolicy.CamelCase.ConvertName(c.Kind.ToString())}: {string.Join(" | ", c.Lines.Select(l => l.Text))}"));
        }
    }
}
