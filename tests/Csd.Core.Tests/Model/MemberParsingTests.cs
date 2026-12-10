using Csd.Core.Contracts;
using Csd.Core.Model;

namespace Csd.Core.Tests.Model;

public class MemberParsingTests
{
    private static CsdModel Parse(string text) => CsdParser.Parse(text);

    private static IReadOnlyList<MemberDecl> MembersOf(string text, string typeId = "T") => Parse(text).FindType(typeId)!.Members;

    private static MemberDecl MemberOf(string member, string typeKeyword = "class") =>
        Assert.Single(MembersOf($"{typeKeyword} T {{ {member} }}"));

    [Fact]
    public void Field()
    {
        var field = MemberOf("private static List<Order> _orders;");

        Assert.Equal(("T::_orders", "_orders", MemberKind.Field, Visibility.Private, true, false), (field.Id, field.Name, field.Kind, field.Visibility, field.IsStatic, field.IsAbstract));
        Assert.Equal("List<Order>", field.Type!.Text);
        Assert.Empty(field.Parameters);
        Assert.Empty(field.Accessors);
        Assert.False(field.IsSynthesized);
        Assert.NotNull(field.Syntax);
    }

    [Fact]
    public void StructMembersArePrivateByDefault()
    {
        Assert.Equal(Visibility.Private, MemberOf("int x;", "struct").Visibility);
    }

    [Fact]
    public void EachDeclaratorHasItsOwnSyntax()
    {
        var members = MembersOf("class T { [Hide] int a, b; }");

        Assert.Equal(["a", "b"], members.Select(m => ((Microsoft.CodeAnalysis.CSharp.Syntax.VariableDeclaratorSyntax)m.Syntax!).Identifier.ValueText));
        Assert.Equal(members[0].Source, members[1].Source);
        Assert.Equal(10, members[0].Source.Start.Character);
    }

    [Fact]
    public void CheckedConversionHasItsOwnId()
    {
        Assert.Equal("T::explicit operator checked int(T)", MemberOf("public static explicit operator checked int(T t);").Id);
    }

    [Fact]
    public void ConstIsStatic()
    {
        Assert.True(MemberOf("public const int Max;").IsStatic);
    }

    [Fact]
    public void SeveralDeclaratorsGiveOneMemberEach()
    {
        var members = MembersOf("class T { int a, b; public event EventHandler Changed, Closed; }");

        Assert.Equal(["T::a", "T::b", "T::Changed", "T::Closed"], members.Select(m => m.Id));
        Assert.All(members.Take(2), m => Assert.Equal("int", m.Type!.Text));
    }

    [Fact]
    public void SeveralDeclaratorsAreAnErrorOncePerDeclaration()
    {
        var diagnostics = Parse("class T { int a, b, c; public event EventHandler Changed, Closed; int d; }").Diagnostics;

        Assert.Equal([("CSD0015", DiagnosticSeverity.Error, 10), ("CSD0015", DiagnosticSeverity.Error, 23)], diagnostics.Select(d => (d.Code, d.Severity, d.Range.Start.Character)));
    }

    [Theory]
    [InlineData("private void M();", "private")]
    [InlineData("protected int P { get; }", "protected")]
    [InlineData("internal event EventHandler E;", "internal")]
    [InlineData("protected internal void M();", "protected")]
    public void AnInterfaceMemberThatIsNotPublicIsAnError(string member, string keyword)
    {
        var model = Parse($"interface I {{ {member} }}");

        var diagnostic = Assert.Single(model.Diagnostics);
        Assert.Equal(("CSD0016", DiagnosticSeverity.Error), (diagnostic.Code, diagnostic.Severity));
        Assert.Contains($"'{keyword}'", diagnostic.Message, StringComparison.Ordinal);
        Assert.Single(model.FindType("I")!.Members);
    }

    [Fact]
    public void PublicAndUnmodifiedInterfaceMembersAndNestedTypesAreFine()
    {
        Assert.Empty(Parse("interface I { void A(); public void B(); private class N { } }").Diagnostics);
    }

    [Fact]
    public void Property()
    {
        var property = MemberOf("public abstract string? Name { get; protected set; }");

        Assert.Equal(("T::Name", MemberKind.Property, Visibility.Public, false, true), (property.Id, property.Kind, property.Visibility, property.IsStatic, property.IsAbstract));
        Assert.Equal("string?", property.Type!.Text);
        Assert.Equal(["get", "set"], property.Accessors);
    }

    [Fact]
    public void InitOnlyProperty()
    {
        Assert.Equal(["get", "init"], MemberOf("public int Id { get; init; }").Accessors);
    }

    [Fact]
    public void GenericArityKeepsOverloadIdsApart()
    {
        var members = MembersOf("class T { void Get(int id); T1 Get<T1>(int id); T1 Get<T1, T2>(int id); void ILogger.Log(string m); }");

        Assert.Equal(["T::Get(int)", "T::Get`1(int)", "T::Get`2(int)", "T::ILogger.Log(string)"], members.Select(m => m.Id));
    }

    [Fact]
    public void Method()
    {
        var method = MemberOf("public static T2 Find<T2>(ref int id, params string[] names, bool exact = false) where T2 : IEntity;");

        Assert.Equal("T::Find`1(int,string[],bool)", method.Id);
        Assert.Equal(("Find", MemberKind.Method, Visibility.Public, true), (method.Name, method.Kind, method.Visibility, method.IsStatic));
        Assert.Equal("T2", method.Type!.Text);
        Assert.Equal(["T2"], method.TypeParameters);
        Assert.Equal("IEntity", Assert.Single(Assert.Single(method.Constraints).Types).Text);
        Assert.Equal(
            [("id", "ref", false), ("names", "params", false), ("exact", null, true)],
            method.Parameters.Select(p => (p.Name, p.Modifier, p.HasDefault)));
        Assert.Equal(["int", "string[]", "bool"], method.Parameters.Select(p => p.Type.Text));
    }

    [Fact]
    public void Constructor()
    {
        var members = MembersOf("class Order { public Order(Guid id); static Order(); }", "Order");

        Assert.Equal(["Order::Order(Guid)", "Order::Order()"], members.Select(m => m.Id));
        Assert.All(members, m => Assert.Equal(MemberKind.Constructor, m.Kind));
        Assert.All(members, m => Assert.Null(m.Type));
        Assert.Equal([false, true], members.Select(m => m.IsStatic));
        Assert.Equal(Visibility.Private, members[1].Visibility);
    }

    [Fact]
    public void FieldLikeEvent()
    {
        var @event = MemberOf("public event EventHandler<OrderEventArgs> Paid;");

        Assert.Equal(("T::Paid", MemberKind.Event, "EventHandler<OrderEventArgs>"), (@event.Id, @event.Kind, @event.Type!.Text));
        Assert.Empty(@event.Accessors);
    }

    [Fact]
    public void EventWithAccessors()
    {
        var @event = MemberOf("public event EventHandler Paid { add; remove; }");

        Assert.Equal(["add", "remove"], @event.Accessors);
    }

    [Fact]
    public void Indexer()
    {
        var indexer = MemberOf("public OrderLine this[int index, string key] { get; }");

        Assert.Equal(("T::this[int,string]", "this", MemberKind.Indexer, "OrderLine"), (indexer.Id, indexer.Name, indexer.Kind, indexer.Type!.Text));
        Assert.Equal(["get"], indexer.Accessors);
        Assert.Equal(2, indexer.Parameters.Count);
    }

    [Fact]
    public void Operator()
    {
        var @operator = MemberOf("public static Money operator +(Money a, Money b);");

        Assert.Equal(("T::operator+(Money,Money)", "operator+", MemberKind.Operator, true, "Money"), (@operator.Id, @operator.Name, @operator.Kind, @operator.IsStatic, @operator.Type!.Text));
    }

    [Fact]
    public void ConversionOperator()
    {
        var conversion = MemberOf("public static implicit operator decimal(Money m);");

        Assert.Equal(("T::implicit operator decimal(Money)", "implicit operator decimal", MemberKind.ConversionOperator, "decimal"), (conversion.Id, conversion.Name, conversion.Kind, conversion.Type!.Text));
        Assert.Equal("T::explicit operator Money(decimal)", MemberOf("public static explicit operator Money(decimal d);").Id);
    }

    [Fact]
    public void EnumLiterals()
    {
        var members = MembersOf("enum T { New, Paid = 2 }");

        Assert.Equal(["T::New", "T::Paid"], members.Select(m => m.Id));
        Assert.All(members, m => Assert.Equal((MemberKind.EnumLiteral, Visibility.Public, false), (m.Kind, m.Visibility, m.IsStatic)));
        Assert.All(members, m => Assert.Null(m.Type));
        Assert.Empty(Parse("enum T { New, Paid = 2 }").Diagnostics);
    }

    [Fact]
    public void InterfaceMembersArePublicAndNotImplicitlyAbstract()
    {
        var members = MembersOf("interface T { void Pay(); string Name { get; } abstract void Ship(); }");

        Assert.All(members, m => Assert.Equal(Visibility.Public, m.Visibility));
        Assert.Equal([false, false, true], members.Select(m => m.IsAbstract));
    }

    [Fact]
    public void DelegateHasSynthesizedInvoke()
    {
        var invoke = Assert.Single(MembersOf("public delegate bool OrderHandler(Order order, ref int count);", "OrderHandler"));

        Assert.Equal(("OrderHandler::Invoke(Order,int)", "Invoke", MemberKind.Method, Visibility.Public, "bool"), (invoke.Id, invoke.Name, invoke.Kind, invoke.Visibility, invoke.Type!.Text));
        Assert.True(invoke.IsSynthesized);
        Assert.Null(invoke.Syntax);
    }

    [Fact]
    public void DocSummariesAreRead()
    {
        Assert.Equal("The total.", MemberOf("/// <summary>The total.</summary>\npublic decimal Total { get; }").Doc);
    }

    [Fact]
    public void MembersOfPartsAreInFileOrder()
    {
        var members = MembersOf("partial class T { int a; } class U {} partial class T { int b; }");

        Assert.Equal(["T::a", "T::b"], members.Select(m => m.Id));
    }

    [Fact]
    public void NestedTypesAreNotMembers()
    {
        Assert.Empty(MembersOf("class T { class Inner {} enum State { A } }"));
    }
}
