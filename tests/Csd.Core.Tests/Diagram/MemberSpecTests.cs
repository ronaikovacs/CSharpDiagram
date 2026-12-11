using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

/// <summary>Member specs, member kinds and type names in the model (diagram-contract 4.1, T-0083).</summary>
public class MemberSpecTests
{
    private static DiagramModel Build(string body) =>
        DiagramBuilder.Build(CsdParser.Parse("using Csd;\nusing System;\nusing System.Collections.Generic;\nnamespace S;\n" + body), TextMetrics.Default).Model;

    private static MemberSpec? SpecOf(string body, string member)
    {
        var model = Build(body);
        return model.Boxes.SelectMany(b => b.Compartments).SelectMany(c => c.Lines).Where(l => l.Id == member).Select(l => l.Spec)
            .Concat(model.Edges.Where(e => e.Member == member).Select(e => e.Spec))
            .First();
    }

    [Fact]
    public void FieldsKeepTheWrittenTypeWithTheirMultiplicity()
    {
        Assert.Equal(
            new MemberSpec(MemberSpecKind.Field, "_lines", Access.Private, "List<Line>", Multiplicity.Many, IsReadonly: true),
            SpecOf("class T { private readonly List<Line> _lines; } class Line { }", "S.T::_lines"));
        Assert.Equal(
            new MemberSpec(MemberSpecKind.Field, "Max", Access.Public, "int", Multiplicity.One, IsStatic: true),
            SpecOf("class T { public const int Max = 3; }", "S.T::Max"));
    }

    [Theory]
    [InlineData("public string? Name { get; set; }", PropertyAccessors.GetSet, Multiplicity.ZeroOrOne)]
    [InlineData("public string Name { get; }", PropertyAccessors.Get, Multiplicity.One)]
    [InlineData("public string Name { get; init; }", PropertyAccessors.GetInit, Multiplicity.One)]
    [InlineData("public string Name { get; private set; }", PropertyAccessors.GetSet, Multiplicity.One)]
    public void PropertiesHaveTheirAccessors(string declaration, PropertyAccessors accessors, Multiplicity multiplicity)
    {
        var spec = SpecOf($"class T {{ {declaration} }}", "S.T::Name")!;

        Assert.Equal((MemberSpecKind.Property, accessors, multiplicity), (spec.Kind, spec.Accessors, spec.Multiplicity));
    }

    [Fact]
    public void DictionariesHaveNoMultiplicity()
    {
        Assert.Null(SpecOf("class T { public Dictionary<string, Line> ByName { get; } } class Line { }", "S.T::ByName")!.Multiplicity);
    }

    [Fact]
    public void MethodsHaveReturnTypeModifierAndParameters()
    {
        var spec = SpecOf("class T { protected virtual void Add(Line line, ref int count); } class Line { }", "S.T::Add(Line,int)")!;

        Assert.Equal(new MemberSpec(MemberSpecKind.Method, "Add", Access.Protected, "void", Modifier: MemberModifier.Virtual), spec with { Parameters = null });
        Assert.Equal([new ParameterSpec("line", "Line"), new ParameterSpec("count", "int")], spec.Parameters!);
        Assert.Equal(MemberModifier.Abstract, SpecOf("abstract class T { public abstract int Count(); }", "S.T::Count()")!.Modifier);
    }

    [Theory]
    [InlineData("abstract class T : B { public abstract override int M(); } abstract class B { public abstract int M(); }", MemberModifier.Override)]
    [InlineData("interface T { abstract int M(); }", null)]
    public void ModifiersFollowTheSpec(string body, MemberModifier? modifier)
    {
        Assert.Equal(modifier, SpecOf(body, "S.T::M()")!.Modifier);
    }

    [Fact]
    public void TypeNamesSplitGenericsAndSkipTypeParameters()
    {
        var model = Build("record R(Customer C); class Repo<T> { public Dictionary<string, T> ById { get; } public U Get<U>(Func<Line, bool> f); }");

        Assert.Equal(["Customer", "Func<Line,bool>", "Line", "R", "Repo", "bool", "string"], model.TypeNames);
    }

    [Fact]
    public void EventsAndLiterals()
    {
        Assert.Equal(new MemberSpec(MemberSpecKind.Event, "Changed", Access.Public, "EventHandler"), SpecOf("class T { public event EventHandler Changed; }", "S.T::Changed"));
        Assert.Equal(new MemberSpec(MemberSpecKind.Literal, "Open", Access.Public), SpecOf("enum E { Open, Closed }", "S.E::Open"));
    }

    [Fact]
    public void InstanceConstructorsHaveAccessAndParameters()
    {
        // D-184: no type, no modifiers; the name is the type's name without type parameters.
        Assert.Equal(
            new MemberSpec(MemberSpecKind.Constructor, "T", Access.Protected, Parameters: [new ParameterSpec("id", "Guid"), new ParameterSpec("n", "int")]),
            SpecOf("class T<U> { protected T(Guid id, ref int n) : base() { } }", "S.T`1::T(Guid,int)") is { } spec ? spec with { Parameters = [.. spec.Parameters!] } : null,
            new SpecComparer());
        Assert.Equal(Access.Private, SpecOf("struct T { T(int a) { } }", "S.T::T(int)")!.Access);
    }

    private sealed class SpecComparer : IEqualityComparer<MemberSpec?>
    {
        public bool Equals(MemberSpec? x, MemberSpec? y) =>
            x is not null && y is not null && x with { Parameters = null } == y with { Parameters = null } && x.Parameters!.SequenceEqual(y.Parameters!);

        public int GetHashCode(MemberSpec? obj) => 0;
    }

    [Theory]
    [InlineData("record T(int X) { }", "S.T::X")]
    [InlineData("class T { static T() { } }", "S.T::T()")]
    [InlineData("class T(int x) { }", "S.T::T(int)")]
    [InlineData("class T { public int this[int i] => 0; }", "S.T::this[int]")]
    [InlineData("class T : IDisposable { void IDisposable.Dispose(); }", "S.T::IDisposable.Dispose()")]
    [InlineData("partial class T { public partial void M(); }", "S.T::M()")]
    public void MembersTheFormCannotEditHaveNoSpec(string body, string member)
    {
        var line = Build(body).Boxes.SelectMany(b => b.Compartments).SelectMany(c => c.Lines).Single(l => l.Id == member);

        Assert.Null(line.Spec);
    }

    [Theory]
    [InlineData("class T { }", new[] { MemberSpecKind.Field, MemberSpecKind.Property, MemberSpecKind.Constructor, MemberSpecKind.Method, MemberSpecKind.Event })]
    [InlineData("record struct T;", new[] { MemberSpecKind.Field, MemberSpecKind.Property, MemberSpecKind.Constructor, MemberSpecKind.Method, MemberSpecKind.Event })]
    [InlineData("static class T { }", new[] { MemberSpecKind.Field, MemberSpecKind.Property, MemberSpecKind.Method, MemberSpecKind.Event })]
    [InlineData("interface T { }", new[] { MemberSpecKind.Property, MemberSpecKind.Method, MemberSpecKind.Event })]
    [InlineData("enum T { A }", new[] { MemberSpecKind.Literal })]
    [InlineData("delegate void T();", null)]
    public void MemberKindsFollowTheTypeKind(string body, MemberSpecKind[]? kinds)
    {
        Assert.Equal(kinds, Build(body).Boxes.Single(b => b.Id == "S.T").MemberKinds);
    }

    [Fact]
    public void TypeNamesAreDeclaredAndUsedTypesSortedWithoutVoid()
    {
        var model = Build("class Order { public List<Line> Lines { get; } public Guid Id; public void Add(Product p); } class Line { }");

        Assert.Equal(["Guid", "Line", "Order", "Product"], model.TypeNames);
    }
}
