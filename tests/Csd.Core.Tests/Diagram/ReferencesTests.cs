using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

/// <summary>T-0112: <c>Box.references</c>, the types a box names that the file doesn't declare.</summary>
public class ReferencesTests
{
    private static Box Box(string text, string id) => DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default).Model.Boxes.Single(b => b.Id == id);

    [Fact]
    public void BaseMemberAndParameterTypesThatTheFileDoesNotDeclare()
    {
        const string text = """
            using Csd;
            namespace S;
            public class Known { }
            public class Order<T> : EntityBase, IComparable<Order<T>>
            {
                private List<OrderLine> _lines;
                public Money? Total { get; }
                public Known K;
                public int Count;
                public void Ship(Address to, T item, global::System.Guid id) { }
                public TResult Map<TResult>(Func<T, TResult> f) => default!;
                public OrderLine[] Lines() => [];
            }
            """;

        Assert.Equal(["EntityBase", "IComparable", "List", "OrderLine", "Money", "Address", "Guid", "Func"], Box(text, "S.Order`1").References);
    }

    [Fact]
    public void ANestedTypeSeesTheTypeParametersOfItsContainingType() =>
        Assert.Null(Box("using Csd;\nnamespace S;\npublic class Outer<T> { public class Inner { public T X; } }", "S.Outer`1.Inner").References);

    [Fact]
    public void NoneGivesNull() =>
        Assert.Null(Box("using Csd;\nnamespace S;\npublic class A { public int X; public A? Next; }", "S.A").References);
}
