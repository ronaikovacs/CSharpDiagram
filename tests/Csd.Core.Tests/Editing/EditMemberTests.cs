using Csd.Core.Contracts;
using Csd.Core.Editing;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>editMember</c> and <c>deleteMember</c> (diagram-contract 5.2, D-161, T-0085).</summary>
public class EditMemberTests
{
    private const string Text = """
        using Csd;
        using System.Collections.Generic;
        namespace S;

        public class Order
        {
            public const int Max = 10;
            private int _a, _b;

            /// <summary>The lines.</summary>
            [Composition, From(Side.Right)]
            public List<Line> Lines { get; private set; } = new();

            public string Name => "x";

            public virtual T Find<T>(ref int index, string name = "") where T : Line;
        }

        public class Line { }

        public enum State { Open, Closed }
        """;

    private static string Edit(string member, MemberSpec spec) => Apply(Text, new EditMemberEdit(member, spec));

    [Fact]
    public void ConstStaysWhileStatic()
    {
        var result = Edit("S.Order::Max", new MemberSpec(MemberSpecKind.Field, "Limit", Access.Internal, "int", IsStatic: true));

        Assert.Contains("    internal const int Limit = 10;\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void APropertyKeepsAttributesDocAccessorsAndInitializer()
    {
        var result = Edit("S.Order::Lines", new MemberSpec(MemberSpecKind.Property, "Items", Access.Public, "Line", Multiplicity.Many, Accessors: PropertyAccessors.GetSet));

        Assert.Contains("    /// <summary>The lines.</summary>\n    [Composition, From(Side.Right)]\n    public List<Line> Items { get; private set; } = new();\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void NewAccessorsReplaceTheWrittenOnes()
    {
        var result = Edit("S.Order::Lines", new MemberSpec(MemberSpecKind.Property, "Lines", Access.Public, "List<Line>", Accessors: PropertyAccessors.Get));

        Assert.Contains("public List<Line> Lines { get; } = new();", result, StringComparison.Ordinal);
    }

    [Fact]
    public void AnExpressionBodyStays()
    {
        var result = Edit("S.Order::Name", new MemberSpec(MemberSpecKind.Property, "Title", Access.Public, "string", Accessors: PropertyAccessors.Get));

        Assert.Contains("public string Title => \"x\";", result, StringComparison.Ordinal);
    }

    [Fact]
    public void AMethodKeepsTypeParametersConstraintsAndParameterDetails()
    {
        var spec = new MemberSpec(MemberSpecKind.Method, "Find", Access.Protected, "T", Modifier: MemberModifier.Override,
            Parameters: [new ParameterSpec("index", "long"), new ParameterSpec("name", "string"), new ParameterSpec("extra", "bool")]);

        var result = Edit("S.Order::Find`1(int,string)", spec);

        Assert.Contains("    protected override T Find<T>(ref long index, string name = \"\", bool extra) where T : Line;\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void AChangedKindDropsWhatNoLongerApplies()
    {
        var result = Edit("S.Order::Lines", new MemberSpec(MemberSpecKind.Field, "_lines", Access.Private, "List<Line>", IsReadonly: true));

        Assert.Contains("    [Composition, From(Side.Right)]\n    private readonly List<Line> _lines;\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void OneVariableOfSeveralIsSplitOff()
    {
        var result = Edit("S.Order::_b", new MemberSpec(MemberSpecKind.Field, "_b", Access.Private, "long"));

        Assert.Contains("    private int _a;\n    private long _b;\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void ALiteralIsRenamed()
    {
        Assert.Contains("enum State { Open, Done }", Edit("S.State::Closed", new MemberSpec(MemberSpecKind.Literal, "Done", Access.Public)), StringComparison.Ordinal);
    }

    [Fact]
    public void TheResultNamesTheChangedIds()
    {
        var spec = new MemberSpec(MemberSpecKind.Property, "Items", Access.Public, "List<Line>", Accessors: PropertyAccessors.GetSet);

        var renamed = EditApplier.Apply(Text, new EditMemberEdit("S.Order::Lines", spec), Settings, TextMetrics.Default).Renamed;

        Assert.Equal([new RenamedId("S.Order::Lines", "S.Order::Items"), new RenamedId("composition:S.Order::Lines", "composition:S.Order::Items")], renamed);
    }

    [Theory]
    [InlineData("S.Order::_a", "Name")]
    [InlineData("S.Order::_a", "Order")]
    public void ClashesAreRejected(string member, string name)
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new EditMemberEdit(member, new MemberSpec(MemberSpecKind.Field, name, Access.Private, "int"))).Code);
    }

    [Theory]
    [InlineData("record R(int X);", "S.R::X")]
    [InlineData("class C { public C() { } }", "S.C::C()")]
    [InlineData("partial class C { public partial void M(); }", "S.C::M()")]
    public void MembersWithoutSpecAreRejected(string body, string member)
    {
        var text = $"namespace S;\n{body}\n";

        Assert.Equal(ErrorCodes.InvalidEdit, Fail(text, new EditMemberEdit(member, new MemberSpec(MemberSpecKind.Field, "Y", Access.Public, "int"))).Code);
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(text, new DeleteMemberEdit(member)).Code);
    }

    [Fact]
    public void DeleteRemovesTheDeclarationWithItsDocAndAttributes()
    {
        var expected = Text.Replace("    /// <summary>The lines.</summary>\n    [Composition, From(Side.Right)]\n    public List<Line> Lines { get; private set; } = new();\n", "", StringComparison.Ordinal);

        Assert.Equal(expected, Apply(Text, new DeleteMemberEdit("S.Order::Lines")));
    }

    [Theory]
    [InlineData("S.Order::_a", "    private int _b;\n")]
    [InlineData("S.Order::_b", "    private int _a;\n")]
    public void DeleteOneVariableOfSeveral(string member, string expected)
    {
        Assert.Contains(expected, Apply(Text, new DeleteMemberEdit(member)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("S.State::Open", "enum State { Closed }")]
    [InlineData("S.State::Closed", "enum State { Open }")]
    public void DeleteALiteral(string member, string expected)
    {
        Assert.Contains(expected, Apply(Text, new DeleteMemberEdit(member)), StringComparison.Ordinal);
    }

    [Fact]
    public void DeleteOnAOneLineBody()
    {
        Assert.Equal("namespace S;\nclass C { int A; }\n", Apply("namespace S;\nclass C { int A; int B; }\n", new DeleteMemberEdit("S.C::B")));
    }
}
