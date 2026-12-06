using Csd.Core.Model;

namespace Csd.Core.Tests.Model;

public class RecordTests
{
    private static TypeDecl TypeOf(string text) => Assert.Single(CsdParser.Parse(text).Types);

    [Fact]
    public void PositionalRecordIsExpanded()
    {
        var type = TypeOf("public record OrderLine(Product Product, int Quantity);");

        Assert.Equal(["OrderLine::Product", "OrderLine::Quantity", "OrderLine::OrderLine(Product,int)"], type.Members.Select(m => m.Id));
        Assert.All(type.Members, m => Assert.True(m.IsSynthesized));
        Assert.All(type.Members, m => Assert.Equal(Visibility.Public, m.Visibility));
        Assert.Equal(["get", "init"], type.Members[0].Accessors);
        Assert.Equal("Product", type.Members[0].Type!.Text);
        Assert.Equal(MemberKind.Constructor, type.Members[2].Kind);
    }

    [Fact]
    public void RecordStructPropertiesAreSettable()
    {
        Assert.Equal(["get", "set"], TypeOf("record struct Point(int X, int Y);").Members[0].Accessors);
    }

    [Fact]
    public void ReadonlyRecordStructPropertiesAreInitOnly()
    {
        Assert.Equal(["get", "init"], TypeOf("readonly record struct Point(int X, int Y);").Members[0].Accessors);
    }

    [Fact]
    public void ClassPrimaryConstructorGivesOnlyAConstructor()
    {
        var type = TypeOf("class Service(ILogger logger, int retries) { }");

        var constructor = Assert.Single(type.Members);
        Assert.Equal("Service::Service(ILogger,int)", constructor.Id);
        Assert.True(constructor.IsSynthesized);
    }

    [Fact]
    public void DeclaredMemberSuppressesSynthesizedProperty()
    {
        var type = TypeOf("record Order(Guid Id, string Name) { public Guid Id { get; } }");

        Assert.Equal(["Order::Name", "Order::Order(Guid,string)", "Order::Id"], type.Members.Select(m => m.Id));
        Assert.False(type.Members[2].IsSynthesized);
        Assert.Equal(["get"], type.Members[2].Accessors);
    }

    [Fact]
    public void PropertyInAnotherPartSuppressesSynthesizedProperty()
    {
        var type = TypeOf("partial record Order(Guid Id); partial record Order { public Guid Id { get; } }");

        Assert.Equal(["Order::Order(Guid)", "Order::Id"], type.Members.Select(m => m.Id));
    }

    [Fact]
    public void ReadonlyOnAnotherPartMakesPropertiesInitOnly()
    {
        var type = TypeOf("partial record struct P(int X); readonly partial record struct P;");

        Assert.Equal(["get", "init"], type.Members[0].Accessors);
    }

    [Fact]
    public void RecordWithoutParametersHasNoSynthesizedMembers()
    {
        Assert.Empty(TypeOf("record Empty;").Members);
    }
}
