using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

public class NoteAndVisibilityEditTests
{
    private const string Head = "using Csd;\nnamespace S;\n";

    // --- Notes ---------------------------------------------------------------------------------

    [Fact]
    public void AddFileNoteIsAbsolute()
    {
        var text = Head + "[Position(100, 100)] class T { }";

        Assert.Equal("using Csd;\n\n[diagram: Note(\"Free\", 500, 40)]\nnamespace S;\n[Position(100, 100)] class T { }", Apply(text, new AddNoteEdit("file", "Free", 500.4, 39.6)));
    }

    [Fact]
    public void AddFileNoteJoinsTheExistingFileList()
    {
        var text = "using Csd;\n[diagram: Title(\"X\")]\nnamespace S;\nclass T { }";

        Assert.Equal("using Csd;\n[diagram: Title(\"X\"), Note(\"a\", 1, 2)]\nnamespace S;\nclass T { }", Apply(text, new AddNoteEdit("file", "a", 1, 2)));
    }

    [Fact]
    public void AddTypeAndMemberNotesAreRelativeToTheBox()
    {
        var text = Head + "[Position(100, 100)] class T { int a; }";

        Assert.Contains("[Position(100, 100), Note(\"t\", 200, -50)] class T", Apply(text, new AddNoteEdit("S.T", "t", 300, 50)), StringComparison.Ordinal);
        Assert.Contains("[Note(\"m\", 10, 20)] int a;", Apply(text, new AddNoteEdit("S.T::a", "m", 110, 120)), StringComparison.Ordinal);
    }

    [Fact]
    public void NoteTextIsEscaped()
    {
        var text = Head + "[Position(0, 0)] class T { }";

        Assert.Contains("Note(\"say \\\"hi\\\"\\nC:\\\\temp\", 1, 2)", Apply(text, new AddNoteEdit("S.T", "say \"hi\"\nC:\\temp", 1, 2)), StringComparison.Ordinal);
    }

    [Fact]
    public void MoveSetTextAndDeleteTouchOnlyTheIndexedNote()
    {
        var text = Head + "[Position(100, 100), Note(\"a\", 0, 0), Note(\"b\", 10, 10)] class T { }";

        Assert.Equal(Head + "[Position(100, 100), Note(\"a\", 0, 0), Note(\"b\", 50, 60)] class T { }", Apply(text, new MoveNoteEdit("note:S.T#1", 150, 160)));
        Assert.Equal(Head + "[Position(100, 100), Note(\"A!\", 0, 0), Note(\"b\", 10, 10)] class T { }", Apply(text, new SetNoteTextEdit("note:S.T#0", "A!")));
        Assert.Equal(Head + "[Position(100, 100), Note(\"b\", 10, 10)] class T { }", Apply(text, new DeleteNoteEdit("note:S.T#0")));
    }

    [Fact]
    public void FileNotesMoveAbsolutely()
    {
        var text = "using Csd;\n[diagram: Note(\"f\", 1, 2)]\nnamespace S;\nclass T { }";

        Assert.Equal("using Csd;\n[diagram: Note(\"f\", 30, 40)]\nnamespace S;\nclass T { }", Apply(text, new MoveNoteEdit("note:file#0", 30, 40)));
    }

    [Fact]
    public void MoveKeepsTheTextAsWritten()
    {
        var text = "using Csd;\n[diagram: Note(@\"b\\c\", 1, 2)]\nnamespace S;\nclass T { }";

        Assert.Equal("using Csd;\n[diagram: Note(@\"b\\c\", 30, 40)]\nnamespace S;\nclass T { }", Apply(text, new MoveNoteEdit("note:file#0", 30, 40)));
    }

    [Theory]
    [InlineData("\u2028")]
    [InlineData("\u2029")]
    [InlineData("\u0085")]
    public void UnicodeLineBreaksAreEscaped(string lineBreak)
    {
        var result = Apply(Head + "class T { }", new AddNoteEdit("file", $"d{lineBreak}e", 1, 1));

        Assert.DoesNotContain(lineBreak, result, StringComparison.Ordinal);
        Assert.Equal($"d{lineBreak}e", DiagramBuilder.Build(CsdParser.Parse(result), TextMetrics.Default).Model.Notes.Single().Text);
    }

    [Fact]
    public void UnknownNoteOrHiddenOwnerIsInvalid()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Head + "class T { }", new MoveNoteEdit("note:S.T#0", 1, 1)).Code);
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Head + "[Hide] class T { }", new AddNoteEdit("S.T", "x", 1, 1)).Code);
    }

    // --- Hide and show -------------------------------------------------------------------------

    [Fact]
    public void HideAddsHide()
    {
        Assert.Equal(Head + "[Hide]\nclass T { }", Apply(Head + "class T { }", new HideEdit("S.T")));
        Assert.Equal(Head + "class T { [Hide] int a; }", Apply(Head + "class T { int a; }", new HideEdit("S.T::a")));
    }

    [Fact]
    public void HideOnAShownNestedTypeRemovesShowFirst()
    {
        var text = Head + "[Hide] class O { [Show] class N { } }";

        Assert.Equal(Head + "[Hide] class O { class N { } }", Apply(text, new HideEdit("S.O.N")));
    }

    [Fact]
    public void HideOnAHiddenElementDoesNothing()
    {
        var text = Head + "[Hide] class T { int a; }";

        Assert.Equal(text, Apply(text, new HideEdit("S.T")));
        Assert.Equal(text, Apply(text, new HideEdit("S.T::a")));
    }

    [Fact]
    public void ShowRemovesTheOwnHide()
    {
        Assert.Equal(Head + "class T { }", Apply(Head + "[Hide] class T { }", new ShowEdit("S.T")));
        Assert.Equal(Head + "class T { int a; }", Apply(Head + "class T { [Hide] int a; }", new ShowEdit("S.T::a")));
    }

    [Fact]
    public void ShowAddsShowUnderAHiddenContainer()
    {
        Assert.Equal(Head + "[Hide] class O { [Show] class N { } }", Apply(Head + "[Hide] class O { class N { } }", new ShowEdit("S.O.N")));
    }

    [Fact]
    public void ShowOnAVisibleElementDoesNothing()
    {
        var text = Head + "class T { }";

        Assert.Equal(text, Apply(text, new ShowEdit("S.T")));
    }

    [Fact]
    public void ShowOnAMemberOfAHiddenTypeIsInvalid()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Head + "[Hide] class T { int a; }", new ShowEdit("S.T::a")).Code);
    }

    [Fact]
    public void HidingAMemberEdgeMemberHidesTheEdge()
    {
        var text = Head + "class T { public L L { get; } } class L { }";

        Assert.Equal(Head + "class T { [Hide] public L L { get; } } class L { }", Apply(text, new HideEdit("S.T::L")));
    }
}
