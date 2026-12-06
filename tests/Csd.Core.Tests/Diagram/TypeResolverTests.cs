using Csd.Core.Diagram.Internal;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

public class TypeResolverTests
{
    /// <summary>Resolves the type of member <c>M</c> of type <paramref name="contextId"/>.</summary>
    private static string? Resolve(string text, string contextId = "Shop.Orders.Order")
    {
        var model = CsdParser.Parse(text);
        var context = model.FindType(contextId)!;
        var member = context.Members.Single(m => m.Name == "M");
        return new TypeResolver(model).Resolve(member.Type!, context);
    }

    [Theory]
    [InlineData("namespace Shop.Orders; class Order { Line M; } class Line {}", "Shop.Orders.Line")]
    [InlineData("namespace Shop.Orders { class Order { Shop.Orders.Line M; } class Line {} }", "Shop.Orders.Line")]
    [InlineData("namespace Shop.Orders { class Order { global::Shop.Orders.Line M; } class Line {} }", "Shop.Orders.Line")]
    [InlineData("namespace Shop { class Line {} } namespace Shop.Orders { class Order { Line M; } }", "Shop.Line")]
    [InlineData("class Line {} namespace Shop.Orders { class Order { Line M; } }", "Line")]
    [InlineData("using Shop.Data; namespace Shop.Orders { class Order { Line M; } } namespace Shop.Data { class Line {} }", "Shop.Data.Line")]
    [InlineData("namespace Shop.Orders { using Shop.Data; class Order { Line M; } } namespace Shop.Data { class Line {} }", "Shop.Data.Line")]
    [InlineData("using D = Shop.Data; namespace Shop.Orders { class Order { D.Line M; } } namespace Shop.Data { class Line {} }", "Shop.Data.Line")]
    [InlineData("using L = Shop.Data.Line; namespace Shop.Orders { class Order { L M; } } namespace Shop.Data { class Line {} }", "Shop.Data.Line")]
    [InlineData("namespace Shop.Orders; class Order { State M; enum State { A } }", "Shop.Orders.Order.State")]
    [InlineData("namespace Shop.Orders; class Order { Order.State M; enum State { A } }", "Shop.Orders.Order.State")]
    [InlineData("namespace Shop.Orders; class Order { IRepository<Order> M; } interface IRepository<T> {} interface IRepository {}", "Shop.Orders.IRepository`1")]
    [InlineData("using State = Shop.Other.State; namespace Shop.Orders; class Order { State M; enum State { A } } namespace Shop.Other { class State {} }", "Shop.Orders.Order.State")]
    [InlineData("class Line {} namespace Shop.Orders { using Shop.Data; class Order { Line M; } } namespace Shop.Data { class Line {} }", "Shop.Data.Line")]
    [InlineData("using static Shop.Data.Holder; namespace Shop.Orders { class Order { Line M; } } namespace Shop.Data { class Holder { public class Line {} } }", "Shop.Data.Holder.Line")]
    [InlineData("using R = Shop.Data.IRepository<Shop.Orders.Order>; namespace Shop.Orders { class Order { R M; } } namespace Shop.Data { interface IRepository<T> {} }", "Shop.Data.IRepository`1")]
    [InlineData("namespace Shop.Orders; class Order { Outer<int>.Inner M; } class Outer<T> { public class Inner {} }", null)]
    public void Resolves(string text, string? expected)
    {
        Assert.Equal(expected, Resolve(text));
    }

    [Theory]
    [InlineData("namespace Shop.Orders; class Order { Guid M; }")]
    [InlineData("namespace Shop.Orders; class Order { Line[] M; } class Line {}")]
    [InlineData("namespace Shop.Orders; class Order { IRepository M; } interface IRepository<T> {}")]
    [InlineData("namespace Shop.Orders { class Order { Line M; } } namespace Shop.Data { class Line {} }")]
    public void NotDeclaredIsNull(string text)
    {
        Assert.Null(Resolve(text));
    }

    [Fact]
    public void InnermostNestedTypeWins()
    {
        var text = "namespace Shop.Orders; class State {} class Order { class Inner { State M; } enum State { A } }";

        Assert.Equal("Shop.Orders.Order.State", Resolve(text, "Shop.Orders.Order.Inner"));
    }
}
