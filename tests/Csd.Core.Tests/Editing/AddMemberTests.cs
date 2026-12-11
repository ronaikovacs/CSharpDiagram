using Csd.Core.Contracts;
using Csd.Core.Editing;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>addMember</c> (diagram-contract 5.2, T-0084).</summary>
public class AddMemberTests
{
    private const string Text = """
        using Csd;
        using System.Collections.Generic;
        namespace S;

        public class Order
        {
            private int _count;

            public string Name { get; set; }

            public void Submit();
        }

        public class Line { }
        """;

    private static MemberSpec Property(string name, string type, Multiplicity? multiplicity = null) =>
        new(MemberSpecKind.Property, name, Access.Public, type, multiplicity, Accessors: PropertyAccessors.GetSet);

    [Fact]
    public void ThePropertyGoesAfterTheLastProperty()
    {
        var expected = Text.Replace("    public string Name { get; set; }\n", "    public string Name { get; set; }\n    public List<Line> Lines { get; set; }\n", StringComparison.Ordinal);

        Assert.Equal(expected, Apply(Text, new AddMemberEdit("S.Order", Property("Lines", "Line", Multiplicity.Many))));
    }

    [Theory]
    [InlineData(MemberSpecKind.Field, "    private int _count;\n", "    private int _count;\n    private readonly Line? _last;\n")]
    [InlineData(MemberSpecKind.Method, "    public void Submit();\n", "    public void Submit();\n    private readonly Line? _last;\n")]
    public void EachKindGoesAfterItsKind(MemberSpecKind anchorKind, string anchor, string expected)
    {
        var spec = new MemberSpec(MemberSpecKind.Field, "_last", Access.Private, "Line", Multiplicity.ZeroOrOne, IsReadonly: true);
        if (anchorKind == MemberSpecKind.Method)
        {
            // A type without fields: the field goes to the end of the body.
            var text = Text.Replace("    private int _count;\n\n", "", StringComparison.Ordinal);
            Assert.Equal(text.Replace(anchor, expected, StringComparison.Ordinal), Apply(text, new AddMemberEdit("S.Order", spec)));
            return;
        }

        Assert.Equal(Text.Replace(anchor, expected, StringComparison.Ordinal), Apply(Text, new AddMemberEdit("S.Order", spec)));
    }

    [Theory]
    [InlineData(MemberSpecKind.Method, "protected virtual int Count(Line line, string name);")]
    [InlineData(MemberSpecKind.Event, "public event System.EventHandler Changed;")]
    public void MethodsAndEvents(MemberSpecKind kind, string expected)
    {
        var spec = kind == MemberSpecKind.Method
            ? new MemberSpec(kind, "Count", Access.Protected, "int", Modifier: MemberModifier.Virtual, Parameters: [new ParameterSpec("line", "Line"), new ParameterSpec("name", "string")])
            : new MemberSpec(kind, "Changed", Access.Public, "System.EventHandler");

        Assert.Contains("    " + expected + "\n", Apply(Text, new AddMemberEdit("S.Order", spec)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public class T { }", "public class T { public int A { get; set; } }")]
    [InlineData("public class T { public int B; }", "public class T { public int B; public int A { get; set; } }")]
    [InlineData("public class T\n{\n}", "public class T\n{\n    public int A { get; set; }\n}")]
    [InlineData("public record T(int X);", "public record T(int X)\n{\n    public int A { get; set; }\n}")]
    [InlineData("public interface T { }", "public interface T { int A { get; set; } }")]
    [InlineData("public static class T { }", "public static class T { public static int A { get; set; } }")]
    public void LayoutOfTheBody(string type, string expected)
    {
        Assert.Equal($"namespace S;\n{expected}\n", Apply($"namespace S;\n{type}\n", new AddMemberEdit("S.T", Property("A", "int"))));
    }

    [Theory]
    [InlineData("public enum E { A, B }", "public enum E { A, B, C }")]
    [InlineData("public enum E { }", "public enum E { C }")]
    [InlineData("public enum E\n{\n    A,\n    B\n}", "public enum E\n{\n    A,\n    B,\n    C\n}")]
    [InlineData("public enum E\n{\n    A,\n}", "public enum E\n{\n    A,\n    C,\n}")]
    public void EnumLiterals(string type, string expected)
    {
        Assert.Equal($"namespace S;\n{expected}\n", Apply($"namespace S;\n{type}\n", new AddMemberEdit("S.E", new MemberSpec(MemberSpecKind.Literal, "C", Access.Public))));
    }

    [Fact]
    public void AnEdgeKindWritesItsAttribute()
    {
        var result = Apply(Text, new AddMemberEdit("S.Order", Property("Lines", "Line", Multiplicity.Many), MemberEdgeKind.Composition));

        Assert.Contains("    [Composition]\n    public List<Line> Lines { get; set; }\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void TheResultNamesTheNewMemberAndItsEdge()
    {
        var outcome = EditApplier.Apply(Text, new AddMemberEdit("S.Order", Property("Lines", "Line", Multiplicity.Many)), Settings, TextMetrics.Default);

        Assert.Equal(["S.Order::Lines", "association:S.Order::Lines"], outcome.Added);
    }

    [Fact]
    public void AnOverloadWithOtherParameterTypesIsFine()
    {
        var spec = new MemberSpec(MemberSpecKind.Method, "Submit", Access.Public, Parameters: [new ParameterSpec("now", "bool")]);

        Assert.Contains("public void Submit(bool now);", Apply(Text, new AddMemberEdit("S.Order", spec)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(MemberSpecKind.Property, "Name", "int")]
    [InlineData(MemberSpecKind.Method, "Submit", "void")]
    [InlineData(MemberSpecKind.Property, "Order", "int")]
    [InlineData(MemberSpecKind.Property, "class", "int")]
    [InlineData(MemberSpecKind.Property, "1st", "int")]
    [InlineData(MemberSpecKind.Property, "Ok", "List<")]
    [InlineData(MemberSpecKind.Property, "Ok", "void")]
    [InlineData(MemberSpecKind.Literal, "Ok", null)]
    public void InvalidSpecsAreRejected(MemberSpecKind kind, string name, string? type)
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new AddMemberEdit("S.Order", new MemberSpec(kind, name, Access.Public, type))).Code);
    }

    [Theory]
    [InlineData("public interface T { }", MemberSpecKind.Field, null)]
    [InlineData("public enum T { A }", MemberSpecKind.Property, null)]
    [InlineData("public class T { }", MemberSpecKind.Method, MemberModifier.Abstract)]
    [InlineData("public delegate void T();", MemberSpecKind.Method, null)]
    public void KindsTheTypeCannotHaveAreRejected(string type, MemberSpecKind kind, MemberModifier? modifier)
    {
        var spec = new MemberSpec(kind, "M", Access.Public, "int", Modifier: modifier);

        Assert.Equal(ErrorCodes.InvalidEdit, Fail($"namespace S;\n{type}\n", new AddMemberEdit("S.T", spec)).Code);
    }

    [Fact]
    public void ConstructorsAreNotAcceptedYet()
    {
        // D-184: from T-0100 on; until then a constructor spec must not be written as another kind.
        var spec = new MemberSpec(MemberSpecKind.Constructor, "Order", Access.Public, Type: "int");

        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new AddMemberEdit("S.Order", spec)).Code);
    }

    [Fact]
    public void AnEdgeKindNeedsAFieldOrProperty()
    {
        var spec = new MemberSpec(MemberSpecKind.Method, "M", Access.Public);

        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new AddMemberEdit("S.Order", spec, MemberEdgeKind.Composition)).Code);
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new AddMemberEdit("S.Order", Property("P", "Line"), MemberEdgeKind.None)).Code);
    }

    [Fact]
    public void ExistingDuplicatesDoNotBlockAdding()
    {
        const string text = "namespace S;\npublic partial class T { partial void M(); partial void M() { } }\n";

        Assert.Contains("public int A { get; set; }", Apply(text, new AddMemberEdit("S.T", Property("A", "int"))), StringComparison.Ordinal);
    }

    [Fact]
    public void ARecordPositionalPropertyClashes()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail("namespace S;\npublic record R(Line X);\npublic class Line { }\n", new AddMemberEdit("S.R", Property("X", "Line"), MemberEdgeKind.Composition)).Code);
    }

    [Theory]
    [InlineData("ref int")]
    [InlineData("int*")]
    public void RefAndPointerTypesAreRejected(string type)
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new AddMemberEdit("S.Order", Property("P", type))).Code);
    }

    [Theory]
    [InlineData("public class T\n{\n    int _a; // first\n}", "public class T\n{\n    int _a; // first\n    private int _b;\n}")]
    [InlineData("public class T\n{\n\tint _a;\n}", "public class T\n{\n\tint _a;\n\tprivate int _b;\n}")]
    public void TrailingCommentsAndTabsStay(string type, string expected)
    {
        var spec = new MemberSpec(MemberSpecKind.Field, "_b", Access.Private, "int");

        Assert.Equal($"namespace S;\n{expected}\n", Apply($"namespace S;\n{type}\n", new AddMemberEdit("S.T", spec)));
    }

    [Fact]
    public void AnEnumLiteralAfterACommentedOne()
    {
        var result = Apply("namespace S;\npublic enum E\n{\n    A, // a\n    B // b\n}\n", new AddMemberEdit("S.E", new MemberSpec(MemberSpecKind.Literal, "C", Access.Public)));

        Assert.Equal("namespace S;\npublic enum E\n{\n    A, // a\n    B, // b\n    C\n}\n", result);
    }

    [Fact]
    public void ABatchReportsOnlyTheNewMember()
    {
        var batch = new BatchEdit([new RenameMemberEdit("S.Order::Name", "Title"), new AddMemberEdit("S.Order", Property("Age", "int"))]);

        Assert.Equal(["S.Order::Age"], EditApplier.Apply(Text, batch, Settings, TextMetrics.Default).Added);
    }

    [Fact]
    public void WindowsLineEndingsAreKept()
    {
        var text = Text.Replace("\n", "\r\n", StringComparison.Ordinal);

        Assert.Contains("    public string Name { get; set; }\r\n    public int Age { get; set; }\r\n", Apply(text, new AddMemberEdit("S.Order", Property("Age", "int"))), StringComparison.Ordinal);
    }
}
