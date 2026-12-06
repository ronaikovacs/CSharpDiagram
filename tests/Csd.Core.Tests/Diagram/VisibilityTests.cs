using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Diagram.Internal;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

public class VisibilityTests
{
    private static (CsdModel Model, VisibilityResolver Visibility, List<Diagnostic> Diagnostics) Resolve(string body)
    {
        var model = CsdParser.Parse("using Csd;\n" + body);
        var diagnostics = new List<Diagnostic>();
        return (model, new VisibilityResolver(model, diagnostics), diagnostics);
    }

    private static bool TypeHidden(string body, string id)
    {
        var (model, visibility, _) = Resolve(body);
        return visibility.IsHidden(model.FindType(id)!);
    }

    [Fact]
    public void ShownByDefault()
    {
        Assert.False(TypeHidden("class A { class B {} }", "A.B"));
    }

    [Fact]
    public void HideHidesNestedTypesAndMembers()
    {
        var (model, visibility, _) = Resolve("[Hide] class A { int x; class B { int y; } }");

        Assert.True(visibility.IsHidden(model.FindType("A.B")!));
        Assert.True(visibility.IsHidden(model.FindType("A")!.Members[0]));
        Assert.True(visibility.IsHidden(model.FindType("A.B")!.Members[0]));
    }

    [Fact]
    public void ShowOnNestedTypeOverridesHiddenContainer()
    {
        var (model, visibility, diagnostics) = Resolve("""
            [Hide]
            public class Order
            {
                public Guid Id { get; }

                [Show, Position(40, 300)]
                public enum OrderState { Draft, Placed, Shipped }

                private class Snapshot { }
            }
            """);

        Assert.True(visibility.IsHidden(model.FindType("Order")!));
        Assert.True(visibility.IsHidden(model.FindType("Order")!.Members[0]));
        Assert.False(visibility.IsHidden(model.FindType("Order.OrderState")!));
        Assert.All(model.FindType("Order.OrderState")!.Members, m => Assert.False(visibility.IsHidden(m)));
        Assert.True(visibility.IsHidden(model.FindType("Order.Snapshot")!));
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void HiddenInsideShownInsideHidden()
    {
        Assert.True(TypeHidden("[Hide] class A { [Show] class B { [Hide] class C {} } }", "A.B.C"));
        Assert.False(TypeHidden("[Hide] class A { [Show] class B { class C {} } }", "A.B.C"));
    }

    [Fact]
    public void ShowWhereNothingIsHiddenHasNoEffect()
    {
        var (model, visibility, diagnostics) = Resolve("[Show] class A { [Show] int x; }");

        Assert.False(visibility.IsHidden(model.FindType("A")!));
        Assert.False(visibility.IsHidden(model.FindType("A")!.Members[0]));
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void HideOnMember()
    {
        var (model, visibility, _) = Resolve("class A { [Hide] int x; int y; }");

        Assert.Equal([true, false], model.FindType("A")!.Members.Select(visibility.IsHidden));
    }

    [Fact]
    public void ShowOnMemberOfHiddenTypeWarns()
    {
        var (model, visibility, diagnostics) = Resolve("[Hide] class A { [Show] int x; }");

        Assert.True(visibility.IsHidden(model.FindType("A")!.Members[0]));
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(("CSD0104", DiagnosticSeverity.Warning, 1), (diagnostic.Code, diagnostic.Severity, diagnostic.Range.Start.Line));
    }

    [Fact]
    public void LastOfHideAndShowOnOneElementWins()
    {
        Assert.False(TypeHidden("[Hide, Show] class A {}", "A"));
        Assert.True(TypeHidden("[Show] [Hide] class A {}", "A"));
    }

    [Fact]
    public void HiddenMembersAreNamedShortWithOverloadsApart()
    {
        var result = DiagramBuilder.Build(CsdParser.Parse("using Csd;\nnamespace Shop;\nclass Cart { [Hide] void Get(int id); [Hide] T Get<T>(int id); [Hide] void ILogger.Log(string m); }"), TextMetrics.Default);

        Assert.Equal(["Cart.Get(int)", "Cart.Get<T>(int)", "Cart.Log(string)"], result.Model.Hidden.Select(h => h.Name));
    }

    [Fact]
    public void HiddenListHasTypesAndMembersOfVisibleTypes()
    {
        var result = DiagramBuilder.Build(CsdParser.Parse("using Csd;\nnamespace Shop;\n[Hide] class Order { int a; class Snapshot {} }\nclass Cart { [Hide] int Total; }"), TextMetrics.Default);

        Assert.Equal(
            [new HiddenElement("Shop.Order", "Order"), new HiddenElement("Shop.Order.Snapshot", "Order.Snapshot"), new HiddenElement("Shop.Cart::Total", "Cart.Total")],
            result.Model.Hidden);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void BuilderCarriesTitleAndCanvas()
    {
        var result = DiagramBuilder.Build(CsdParser.Parse("using Csd;\n[diagram: Title(\"T\"), Canvas(800, 600)]\nclass A {}"), TextMetrics.Default);

        Assert.Equal(("T", new CanvasSize(800, 600)), (result.Model.Title, result.Model.Canvas));
    }
}
