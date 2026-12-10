using Csd.Core.Contracts;
using Csd.Core.Editing;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary>An edit on a member of a field declaring several variables splits that declaration first (D-173, T-0090).</summary>
public class FieldSplitTests
{
    private const string Text = """
        using Csd;
        namespace S;

        public class Order
        {
            /// <summary>Ends.</summary>
            [Hide] private int _a = 1, _b;
            [Composition] public Line First, Last;
            public int X, Y;
        }

        public class Line { }
        """;

    [Fact]
    public void SetAccessChangesOnlyTheMember()
    {
        var result = Apply(Text, new SetAccessEdit("S.Order::_b", Access.Public));

        Assert.Contains("    /// <summary>Ends.</summary>\n    [Hide] private int _a = 1;\n    [Hide] public int _b;\n    [Composition] public Line First, Last;\n    public int X, Y;\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void SetMultiplicityChangesOnlyTheMember()
    {
        var result = Apply(Text, new SetMultiplicityEdit("S.Order::Last", Multiplicity.Many));

        Assert.Contains("    [Composition] public Line First;\n    [Composition] public List<Line> Last;\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void RenameChangesOnlyTheMember()
    {
        Assert.Contains("    public int X;\n    public int Z;\n", Apply(Text, new RenameMemberEdit("S.Order::Y", "Z")), StringComparison.Ordinal);
    }

    [Fact]
    public void AnEdgeEditSplitsTheDeclarationOfItsMember()
    {
        var result = Apply(Text, new MoveLabelEdit("composition:S.Order::First", 5, 6));

        Assert.Matches(@"\n    \[Composition, Label\(-?\d+, -?\d+\)\] public Line First;\n    \[Composition\] public Line Last;\n", result);
    }

    [Fact]
    public void EditAndDeleteWorkOnTheMembersOwnDeclaration()
    {
        Assert.Contains("    public int X;\n    public long Y;\n", Apply(Text, new EditMemberEdit("S.Order::Y", new MemberSpec(MemberSpecKind.Field, "Y", Access.Public, "long"))), StringComparison.Ordinal);
        Assert.Contains("    [Composition] public Line First, Last;\n    public int Y;\n}", Apply(Text, new DeleteMemberEdit("S.Order::X")), StringComparison.Ordinal);
    }

    [Fact]
    public void OtherEditsLeaveTheDeclarationsAlone()
    {
        var result = Apply(Text, new MoveBoxEdit("S.Line", 100, 200));

        Assert.Contains("    [Hide] private int _a = 1, _b;\n    [Composition] public Line First, Last;\n    public int X, Y;\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSplitKeepsTabsAndCrLf()
    {
        const string text = "namespace S;\r\nclass C\r\n{\r\n\tint a, b; // note\r\n}\r\n";

        Assert.Equal("namespace S;\r\nclass C\r\n{\r\n\tpublic int a;\r\n\tint b; // note\r\n}\r\n", Apply(text, new SetAccessEdit("S.C::a", Access.Public)));
    }

    [Fact]
    public void NoteEditsOnAMemberSplitItsDeclaration()
    {
        Assert.Matches(@"\n    \[Note\(""n"", -?\d+, -?\d+\)\]\n    public int X;\n    public int Y;\n", Apply(Text, new AddNoteEdit("S.Order::X", "n", 10, 10)));

        const string noted = "namespace S;\nclass C\n{\n    [Csd.Note(\"n\", 1, 1)] int a, b;\n}\n";
        var moved = Apply(noted, new MoveNoteEdit("note:S.C::b#0", 300, 300));
        Assert.Contains("    [Csd.Note(\"n\", 1, 1)] int a;\n", moved, StringComparison.Ordinal);
        Assert.DoesNotContain("int a, b", moved, StringComparison.Ordinal);
    }

    [Fact]
    public void CommentsNextToAVariableStayWithIt()
    {
        const string text = "namespace S;\nclass C\n{\n    int a, /* keep */ b, // first\n        c; // tail\n}\n";

        Assert.Equal("namespace S;\nclass C\n{\n    public int a; /* keep */\n    int b; // first\n    int c; // tail\n}\n", Apply(text, new SetAccessEdit("S.C::a", Access.Public)));
    }

    [Fact]
    public void ADeclarationAfterOtherCodeUsesTheLinesIndentation()
    {
        Assert.Equal("namespace S;\n  class C { public int a;\n  int b; }\n", Apply("namespace S;\n  class C { int a, b; }\n", new SetAccessEdit("S.C::a", Access.Public)));
    }

    [Fact]
    public void TheResultHasNoTextEditsOutsideTheDeclaration()
    {
        var outcome = EditApplier.Apply(Text, new SetAccessEdit("S.Order::X", Access.Private), Settings, TextMetrics.Default);

        Assert.Null(outcome.Error);
        var edit = Assert.Single(outcome.Edits);
        Assert.Equal(8, edit.Range.Start.Line);
    }
}
