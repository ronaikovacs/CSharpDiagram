using Csd.Core.Contracts;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

public class BoxEditTests
{
    [Fact]
    public void MoveReplacesThePositionArguments()
    {
        const string text = """
            using Csd;
            namespace S;

            /// <summary>Doc.</summary>
            [Position(10, 20), Color("Moccasin")]   // keep me
            public class T { }
            """;

        Assert.Equal(text.Replace("Position(10, 20)", "Position(300, 41)", StringComparison.Ordinal), Apply(text, new MoveBoxEdit("S.T", 299.6, 40.5)));
    }

    [Fact]
    public void TheCanvasHasNoEdgeBoxesAndNotesMayGoNegativeOrFarOut()
    {
        // D-106: the canvas feels infinite, with or without Canvas(…).
        const string text = """
            using Csd;
            [diagram: Canvas(400, 300)]
            namespace S;
            [Position(10, 20)]
            public class T { }
            """;

        Assert.Contains("Position(-250, -40)", Apply(text, new MoveBoxEdit("S.T", -250, -40)), StringComparison.Ordinal);
        Assert.Contains("Position(5000, 3000)", Apply(text, new MoveBoxEdit("S.T", 5000, 3000)), StringComparison.Ordinal);
        Assert.Contains("Note(\"n\", -30, -60)", Apply(text, new AddNoteEdit("file", "n", -30, -60)), StringComparison.Ordinal);
    }

    [Fact]
    public void MoveAddsToTheExistingDiagramList()
    {
        const string text = """
            using Csd;
            namespace S;

            [Serializable]
            [Color("Moccasin")]
            public class T { }
            """;

        Assert.Equal(text.Replace("[Color(\"Moccasin\")]", "[Color(\"Moccasin\"), Position(1, 2)]", StringComparison.Ordinal), Apply(text, new MoveBoxEdit("S.T", 1, 2)));
    }

    [Fact]
    public void MoveAddsANewListAfterTheDocComment()
    {
        const string text = """
            using Csd;
            namespace S;

            public class Outer
            {
                /// <summary>Doc.</summary>
                public class T { }
            }
            """;
        const string expected = """
            using Csd;
            namespace S;

            public class Outer
            {
                /// <summary>Doc.</summary>
                [Position(1, 2)]
                public class T { }
            }
            """;

        Assert.Equal(expected, Apply(text, new MoveBoxEdit("S.Outer.T", 1, 2)));
    }

    [Fact]
    public void GridSnapsCoordinates()
    {
        const string text = "using Csd;\nnamespace S;\nclass T { }\n";

        Assert.Contains("[Position(40, 60)]", Apply(text, new MoveBoxEdit("S.T", 47, 52), Settings with { Grid = 20 }), StringComparison.Ordinal);
    }

    [Fact]
    public void CrlfFilesKeepCrlf()
    {
        const string text = "using Csd;\r\nnamespace S;\r\n\r\nclass T { }\r\n";

        Assert.Equal("using Csd;\r\nnamespace S;\r\n\r\n[Position(1, 2)]\r\nclass T { }\r\n", Apply(text, new MoveBoxEdit("S.T", 1, 2)));
    }

    [Fact]
    public void UsingCsdIsAddedWhenMissing()
    {
        const string text = "using System;\nnamespace S;\nclass T { }\n";

        Assert.Equal("using Csd;\nusing System;\nnamespace S;\n[Position(1, 2)]\nclass T { }\n", Apply(text, new MoveBoxEdit("S.T", 1, 2)));
    }

    [Fact]
    public void NameClashesAreQualified()
    {
        const string text = "using Csd;\nnamespace S;\nclass Size { }\n";

        Assert.Contains("[Csd.Size(100, 50)]", Apply(text, new ResizeBoxEdit("S.Size", 100, 50)), StringComparison.Ordinal);
    }

    [Fact]
    public void ResetSizeRemovesTheWholeLineWhenTheListIsEmpty()
    {
        const string text = """
            using Csd;
            namespace S;

            [Size(10, 10)]
            class T { }
            """;

        Assert.Equal("using Csd;\nnamespace S;\n\nclass T { }", Apply(text, new ResetSizeEdit("S.T")).Replace("\r\n", "\n", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("[Size(10, 10)]   // why sized\nclass T { }", "// why sized\nclass T { }")]
    [InlineData("[Position(1, 2), /* keep */ Size(1, 1)] class T { }", "[Position(1, 2) /* keep */] class T { }")]
    [InlineData("[/* keep */ Size(1, 1), Position(1, 2)] class T { }", "[/* keep */ Position(1, 2)] class T { }")]
    public void RemovingKeepsComments(string body, string expected)
    {
        Assert.Equal($"using Csd;\nnamespace S;\n{expected}", Apply($"using Csd;\nnamespace S;\n{body}", new ResetSizeEdit("S.T")));
    }

    [Fact]
    public void UsingCsdGoesAfterGlobalUsings()
    {
        Assert.Equal("global using System;\nusing Csd;\nnamespace S;\n[Position(1, 2)]\nclass T { }", Apply("global using System;\nnamespace S;\nclass T { }", new MoveBoxEdit("S.T", 1, 2)));
    }

    [Fact]
    public void ForeignAttributesWithDiagramNamesAreNotDiagramLists()
    {
        Assert.Equal("using Csd;\nnamespace S;\n[MyLib.Color(\"x\")]\n[Position(1, 2)]\nclass T { }", Apply("using Csd;\nnamespace S;\n[MyLib.Color(\"x\")]\nclass T { }", new MoveBoxEdit("S.T", 1, 2)));
    }

    [Fact]
    public void NonFiniteCoordinatesAreInvalid()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail("using Csd;\nnamespace S;\nclass T { }", new MoveBoxEdit("S.T", double.NaN, 2)).Code);
        Assert.Equal(ErrorCodes.InvalidEdit, Fail("using Csd;\nnamespace S;\nclass T { }", new MoveBoxEdit("S.T", 1e308, 2)).Code);
    }

    [Theory]
    [InlineData("[Size(1, 1), Position(1, 2)] class T { }", "[Position(1, 2)] class T { }")]
    [InlineData("[Position(1, 2), Size(1, 1)] class T { }", "[Position(1, 2)] class T { }")]
    [InlineData("[Position(1, 2),\n Size(1, 1),\n Color(\"Red\")] class T { }", "[Position(1, 2),\n Color(\"Red\")] class T { }")]
    [InlineData("[Size(1, 1)] class T { }", "class T { }")]
    [InlineData("[Size(1, 1)] [Size(2, 2)] class T { }", "class T { }")]
    public void ResetSizeRemovesOnlySize(string body, string expected)
    {
        Assert.Equal($"using Csd;\nnamespace S;\n{expected}", Apply($"using Csd;\nnamespace S;\n{body}", new ResetSizeEdit("S.T")));
    }

    [Fact]
    public void CollapsedIsAddedOnceAndRemoved()
    {
        const string text = "using Csd;\nnamespace S;\n[Position(1, 2)] class T { }";

        var collapsed = Apply(text, new SetCollapsedEdit("S.T", true));
        Assert.Equal("using Csd;\nnamespace S;\n[Position(1, 2), Collapsed] class T { }", collapsed);
        Assert.Equal(collapsed, Apply(collapsed, new SetCollapsedEdit("S.T", true)));
        Assert.Equal(text, Apply(collapsed, new SetCollapsedEdit("S.T", false)));
    }

    [Fact]
    public void ColorIsSetEscapedAndRemoved()
    {
        const string text = "using Csd;\nnamespace S;\nclass T { }";

        var colored = Apply(text, new SetColorEdit("S.T", "#FFE4B5"));
        Assert.Contains("[Color(\"#FFE4B5\")]", colored, StringComparison.Ordinal);
        Assert.Contains("[Color(\"#000000\")]", Apply(colored, new SetColorEdit("S.T", "#000000")), StringComparison.Ordinal);
        Assert.Equal(text, Apply(colored, new SetColorEdit("S.T")).TrimEnd('\n'));
    }

    [Fact]
    public void PartialTypesWriteOnThePartWithDiagramAttributes()
    {
        const string text = "using Csd;\nnamespace S;\npartial class T { }\n[Color(\"Red\")] partial class T { }";

        Assert.Equal("using Csd;\nnamespace S;\npartial class T { }\n[Color(\"Red\"), Position(1, 2)] partial class T { }", Apply(text, new MoveBoxEdit("S.T", 1, 2)));
    }

    [Fact]
    public void UnknownBoxIsInvalid()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail("using Csd;\nnamespace S;\nclass T { }", new MoveBoxEdit("S.Nope", 1, 2)).Code);
        Assert.Equal(ErrorCodes.InvalidEdit, Fail("using Csd;\nnamespace S;\n[Hide] class T { }", new MoveBoxEdit("S.T", 1, 2)).Code);
    }

    [Fact]
    public void TextWithoutAModelIsUnreadable()
    {
        Assert.Equal(ErrorCodes.UnreadableText, Fail("using Csd; namespace S; )))", new MoveBoxEdit("S.T", 1, 2)).Code);
    }
}
