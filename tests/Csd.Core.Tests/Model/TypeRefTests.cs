using Csd.Core.Model;

namespace Csd.Core.Tests.Model;

public class TypeRefTests
{
    private static TypeRef BaseOf(string type) =>
        Assert.Single(Assert.Single(CsdParser.Parse($"class A : {type} {{}}").Types).BaseTypes);

    [Fact]
    public void SimpleName()
    {
        Assert.Equal(new TypeRef("IEntity", [], false, 0, "IEntity"), BaseOf("IEntity"));
    }

    [Fact]
    public void TuplesKeepTheirElementNames()
    {
        var tuple = BaseOf("IBase<(string idA, int)>").Arguments[0];

        Assert.Equal(["string", "int"], tuple.Arguments.Select(a => a.Text));
        Assert.Equal(["idA", null], tuple.ElementNames);
        Assert.Empty(tuple.Arguments[0].ElementNames);
    }

    [Fact]
    public void QualifiedGenericKeepsQualifier()
    {
        var type = BaseOf("Shop.Data.IRepository< Order , int >");

        Assert.Equal("Shop.Data.IRepository", type.Name);
        Assert.Equal("Shop.Data.IRepository<Order,int>", type.Text);
        Assert.Equal(["Order", "int"], type.Arguments.Select(a => a.Name));
    }

    [Fact]
    public void NestedArgumentsAreParsed()
    {
        var type = BaseOf("IHandler<Dictionary<string, List<int?>>, (int Id, string)>");

        var dictionary = type.Arguments[0];
        Assert.Equal("Dictionary", dictionary.Name);
        var list = dictionary.Arguments[1];
        Assert.Equal("List", list.Name);
        var nullable = Assert.Single(list.Arguments);
        Assert.Equal("int", nullable.Name);
        Assert.True(nullable.IsNullable);
        Assert.Equal("int?", nullable.Text);
        var tuple = type.Arguments[1];
        Assert.Equal("(,)", tuple.Name);
        Assert.Equal(["int", "string"], tuple.Arguments.Select(a => a.Name));
    }

    [Fact]
    public void ArraysWrapTheirElement()
    {
        var type = BaseOf("IList<Order?[]>");

        var array = Assert.Single(type.Arguments);
        Assert.True(array.IsArray);
        Assert.Equal("[]", array.Name);
        Assert.Equal(1, array.ArrayRank);
        Assert.Equal("Order?[]", array.Text);
        var element = Assert.Single(array.Arguments);
        Assert.Equal("Order", element.Name);
        Assert.True(element.IsNullable);
    }

    [Fact]
    public void JaggedArrayOutermostRankFirst()
    {
        var array = Assert.Single(BaseOf("IList<int[][,]>").Arguments);

        Assert.Equal(1, array.ArrayRank);
        var inner = Assert.Single(array.Arguments);
        Assert.Equal(2, inner.ArrayRank);
        Assert.Equal("int[,]", inner.Text);
        Assert.Equal("int", Assert.Single(inner.Arguments).Name);
    }

    [Fact]
    public void PointerWrapsItsElement()
    {
        var pointer = Assert.Single(BaseOf("IList<int*>").Arguments);

        Assert.Equal("*", pointer.Name);
        Assert.Equal("int*", pointer.Text);
        Assert.Equal("int", Assert.Single(pointer.Arguments).Name);
    }

    [Fact]
    public void GlobalAliasIsKept()
    {
        var type = BaseOf("global::Shop.IEntity<int>");

        Assert.Equal("global::Shop.IEntity", type.Name);
        Assert.Equal("global::Shop.IEntity<int>", type.Text);
    }

    [Theory]
    [InlineData("int", "int", 0, false, 0)]
    [InlineData("string?", "string", 0, true, 0)]
    [InlineData("int?", "int", 0, true, 0)]
    [InlineData("T[]", "[]", 1, false, 1)]
    [InlineData("int[,]", "[]", 1, false, 2)]
    [InlineData("List<Order>", "List", 1, false, 0)]
    [InlineData("Dictionary<string, List<OrderLine>>", "Dictionary", 2, false, 0)]
    [InlineData("Shop.Data.IRepository<Order>", "Shop.Data.IRepository", 1, false, 0)]
    [InlineData("(int, string)", "(,)", 2, false, 0)]
    public void MemberAndParameterTypes(string written, string name, int arguments, bool nullable, int rank)
    {
        var member = Assert.Single(Assert.Single(CsdParser.Parse($"class A {{ {written} M({written} p); }}").Types).Members);

        foreach (var type in new[] { member.Type!, Assert.Single(member.Parameters).Type })
        {
            Assert.Equal((name, arguments, nullable, rank), (type.Name, type.Arguments.Count, type.IsNullable, type.ArrayRank));
            Assert.Equal(written.Replace(" ", "", StringComparison.Ordinal), type.Text);
        }
    }
}
