using Csd.Core.Contracts;
using Csd.Core.Conversion;
using Csd.Core.Model;
using Microsoft.CodeAnalysis.Text;

namespace Csd.Core.Tests.Conversion;

/// <summary><c>CsdUpdater</c> (csd-syntax 6.2, D-71, D-72, D-74, T-0051).</summary>
public class UpdateTests
{
    private static readonly string ExampleCode = File.ReadAllText(Path.Combine(Fixtures.RepositoryRoot, "examples", "AbstractFactory", "AbstractFactory.cs"));
    private static readonly string ExampleCsd = File.ReadAllText(Path.Combine(Fixtures.RepositoryRoot, "examples", "AbstractFactory", "AbstractFactory.csd")).ReplaceLineEndings("\n");

    private static string Apply(string text, ConversionOutcome outcome)
    {
        Assert.False(outcome.Unreadable);
        var edit = Assert.Single(outcome.Edits);
        var source = SourceText.From(text);
        var start = source.Lines.GetPosition(new LinePosition(edit.Range.Start.Line, edit.Range.Start.Character));
        var end = source.Lines.GetPosition(new LinePosition(edit.Range.End.Line, edit.Range.End.Character));
        return text[..start] + edit.NewText + text[end..];
    }

    private static ConversionOutcome Update(string csd, params string[] code) =>
        CsdUpdater.Update(csd, [.. code.Select((c, i) => new SourceFile($"F{i}.cs", c))]);

    [Fact]
    public void TheQualifierAttributeIsKept()
    {
        const string Csd = "using Csd;\nnamespace S;\n\n[Position(1, 2)]\npublic class Shop\n{\n    [Qualifier(\"sku\")]\n    public Dictionary<string, Product> BySku { get; }\n}\n\n[Position(3, 4)]\npublic class Product { }\n";

        var text = Updated(Csd, "namespace S; public class Shop { public Dictionary<int, Product> BySku { get; } public int Count { get; } } public class Product { }");

        Assert.Contains("[Qualifier(\"sku\")]\n    public Dictionary<int, Product> BySku", text, StringComparison.Ordinal);
        Assert.Contains("Count", text, StringComparison.Ordinal);
    }

    private static ConversionOutcome Add(string csd, params string[] code) =>
        CsdUpdater.AddTypes(csd, [.. code.Select((c, i) => new SourceFile($"F{i}.cs", c))]);

    private static string Updated(string csd, params string[] code)
    {
        var text = Apply(csd, Update(csd, code));
        Assert.DoesNotContain(CsdParser.Parse(text).Diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        return text;
    }

    [Fact]
    public void TheExampleIsUpToDateWithItsCode()
    {
        var outcome = Update(ExampleCsd, ExampleCode);

        Assert.Empty(outcome.Edits);
        Assert.Equal("CSD0204", Assert.Single(outcome.Diagnostics).Code);
    }

    [Fact]
    public void ChangedMembersTakeTheCodeAndKeepTheirAttributes()
    {
        var code = ExampleCode.Replace("private IButton? _button;", "protected IButton? _button;", StringComparison.Ordinal)
            .Replace("public void Paint()\n    {\n        _button?.Paint();", "internal void Paint()\n    {\n        _button?.Paint();", StringComparison.Ordinal);

        var text = Updated(ExampleCsd, code.ReplaceLineEndings("\n"));

        Assert.Contains("    [Aggregation, From(Side.Top), Draw(20, 760)]       // passes above IGuiFactory to IButton\n    protected IButton? _button;\n", text, StringComparison.Ordinal);
        Assert.Contains("    internal void Paint();\n}", text, StringComparison.Ordinal);
        Assert.Contains("[Position(40, 40), Size(260, 160)]", text, StringComparison.Ordinal);
    }

    [Fact]
    public void RemovedMembersGoAndNewOnesAreAddedAtTheEnd()
    {
        var csd = "using Csd;\nnamespace N;\n\n[Position(1, 2)]\npublic class A\n{\n    [Note(\"x\", 1, 2)]\n    public void Old();\n    public int Kept { get; }\n}\n";
        var text = Updated(csd, "namespace N; public class A { /// <summary>New.</summary>\npublic void New() { } public int Kept => 1; }");

        Assert.Equal("using Csd;\nnamespace N;\n\n[Position(1, 2)]\npublic class A\n{\n    public int Kept { get; }\n\n    /// <summary>New.</summary>\n    public void New();\n}\n", text);
    }

    [Fact]
    public void RemovedTypesTakeTheirEdgesWithThem()
    {
        var code = ExampleCode.ReplaceLineEndings("\n");
        code = code[..code.IndexOf("/// <summary>\n/// The base interface of another product.", StringComparison.Ordinal)]
            + code[code.IndexOf("public class WinCheckbox", StringComparison.Ordinal)..];

        var text = Updated(ExampleCsd, code);
        var model = CsdParser.Parse(text);

        Assert.Null(model.FindType("Examples.AbstractFactory.ICheckbox"));
        Assert.DoesNotContain("ICheckbox>", text, StringComparison.Ordinal);
        Assert.Contains("[Position(900, 540), Color(\"aliceblue\")]\npublic class WinCheckbox : ICheckbox", text, StringComparison.Ordinal);
    }

    [Fact]
    public void NewTypesOfAnotherNamespaceTurnAFileScopedNamespaceIntoABlock()
    {
        var csd = "using Csd;\n\n[diagram: Include(\"N.*\", \"M.*\")]\n\nnamespace N;\n\n[Position(1, 2)]\npublic class A\n{\n}\n";
        var text = Updated(csd, "namespace N { public class A { } }", "using System.Text;\nnamespace M { public class B { } }");

        Assert.Equal(
            "using Csd;\nusing System.Text;\n\n[diagram: Include(\"N.*\", \"M.*\")]\n\nnamespace N\n{\n\n    [Position(1, 2)]\n    public class A\n    {\n    }\n}\n\nnamespace M\n{\n    public class B\n    {\n    }\n}\n",
            text);
    }

    [Fact]
    public void WithoutIncludeOnlyTheDiagramsTypesAreUpdatedAndNoneRemoved()
    {
        var csd = "namespace N;\n\npublic class A\n{\n}\n\npublic class Drawn\n{\n}\n";
        var text = Updated(csd, "namespace N { public class A { public void M() { } } public class Other { } }");

        Assert.Equal("namespace N;\n\npublic class A\n{\n    public void M();\n}\n\npublic class Drawn\n{\n}\n", text);
    }

    [Fact]
    public void IncludeDecidesWhatIsInScope()
    {
        var csd = "using Csd;\n[diagram: Include(\"N.*\"), Exclude(\"N.Skip\")]\nnamespace N;\n\npublic class Gone\n{\n}\n";
        var text = Updated(csd, "namespace N { public class New { } public class Skip { } } namespace Other { public class O { } }");

        Assert.Equal("using Csd;\n[diagram: Include(\"N.*\"), Exclude(\"N.Skip\")]\nnamespace N;\n\npublic class New\n{\n}\n", text);
    }

    [Fact]
    public void PartialPartsKeepTheirMembersAndNewOnesGoToTheFirstPart()
    {
        var csd = "namespace N;\n\npublic partial class A\n{\n    public void One();\n}\n\npublic partial class A\n{\n    [Note(\"n\", 0, 0)]\n    public void Two();\n}\n";
        var text = Updated(csd, "namespace N; public class A : IA { public void One() { } public void Two() { } public void Three() { } }");

        Assert.Equal("namespace N;\n\npublic partial class A : IA\n{\n    public void One();\n\n    public void Three();\n}\n\npublic partial class A\n{\n    [Note(\"n\", 0, 0)]\n    public void Two();\n}\n", text);
    }

    [Fact]
    public void DocCommentsComeFromTheCode()
    {
        var csd = "namespace N;\n\n/// <summary>Old.</summary>\n[Position(1, 2)]\npublic class A\n{\n    /// <summary>Gone.</summary>\n    public void M();\n}\n";
        var text = Updated(csd, "namespace N; /// <summary>New.</summary>\npublic class A { public void M() { } }");

        Assert.Equal("namespace N;\n\n/// <summary>New.</summary>\n[Position(1, 2)]\npublic class A\n{\n    public void M();\n}\n", text);
    }

    [Fact]
    public void NestedTypesAndEnumsAreUpdated()
    {
        var csd = "namespace N;\n\npublic class A\n{\n    [Position(5, 5)]\n    public enum Kind\n    {\n        [Note(\"a\", 0, 0)]\n        One,\n        Two\n    }\n}\n";
        var text = Updated(csd, "namespace N; public class A { public enum Kind { One = 1, Three } public class Inner { } }");

        Assert.Equal("namespace N;\n\npublic class A\n{\n    [Position(5, 5)]\n    public enum Kind\n    {\n        [Note(\"a\", 0, 0)]\n        One = 1,\n        Three\n    }\n\n    public class Inner\n    {\n    }\n}\n", text);
    }

    [Fact]
    public void KeepsWindowsLineBreaks()
    {
        var csd = "namespace N;\r\n\r\npublic class A\r\n{\r\n}\r\n";
        var text = Updated(csd, "namespace N; public class A { public void M() { } }");

        Assert.Equal("namespace N;\r\n\r\npublic class A\r\n{\r\n    public void M();\r\n}\r\n", text);
    }

    [Fact]
    public void UnreadableTextIsReported()
    {
        Assert.True(Update("using (", "class A { }").Unreadable);
        Assert.True(Add("using (", "class A { }").Unreadable);
    }

    [Fact]
    public void AddTypesLeavesExistingTypesAndExtendsInclude()
    {
        var csd = "using Csd;\n\n[diagram: Include(\"N.*\")]\n\nnamespace N;\n\n[Position(1, 2)]\npublic class A\n{\n    public void Old();\n}\n";
        var text = Apply(csd, Add(csd, "namespace N { public class A { public void New() { } } public class B { } }", "namespace M { public class C { } }"));

        Assert.Contains("[diagram: Include(\"N.*\", \"M.C\")]", text, StringComparison.Ordinal);
        Assert.Contains("    [Position(1, 2)]\n    public class A\n    {\n        public void Old();\n    }\n\n    public class B\n    {\n    }\n}\n\nnamespace M\n{\n    public class C\n    {\n    }\n}\n", text, StringComparison.Ordinal);
        Assert.Empty(CsdParser.Parse(text).Diagnostics);
    }

    [Fact]
    public void AddTypesWithTypesAddsOnlyTheNamedOnes()
    {
        // T-0112: pulling in a referenced type: by simple name (generic arity ignored) or by id.
        var csd = "using Csd;\n\nnamespace N;\n\npublic class A\n{\n}\n";
        var code = "namespace N { public class B { } public class C<T> { } public class D { } }";
        var text = Apply(csd, CsdUpdater.AddTypes(csd, [new SourceFile("F.cs", code)], ["C", "N.D"]));

        Assert.Contains("class C<T>", text, StringComparison.Ordinal);
        Assert.Contains("class D", text, StringComparison.Ordinal);
        Assert.DoesNotContain("class B", text, StringComparison.Ordinal);
        Assert.Equal("CSD0203", Assert.Single(CsdUpdater.AddTypes(csd, [new SourceFile("F.cs", code)], ["Nope"]).Diagnostics).Code);
    }

    [Fact]
    public void AddTypesWithNothingNewSaysSo()
    {
        var outcome = Add("namespace N;\n\npublic class A\n{\n}\n", "namespace N; public class A { public void M() { } }");

        Assert.Empty(outcome.Edits);
        Assert.Equal("CSD0203", Assert.Single(outcome.Diagnostics).Code);
    }

    [Fact]
    public void AddTypesToAnEmptyFile()
    {
        var text = Apply("", Add("", "namespace N; public class A { }"));

        Assert.Equal("\nnamespace N\n{\n    public class A\n    {\n    }\n}\n", text);
    }

    [Fact]
    public void NewMembersInOneLineBodiesGetTheirOwnLines()
    {
        Assert.Equal(
            "namespace N;\n\npublic class A {\n    public int Y;\n}\n",
            Updated("namespace N;\n\npublic class A { }\n", "namespace N; public class A { public int Y; }"));
        Assert.Equal(
            "namespace N;\n\npublic class A { public int X;\n\n    public int Y;\n}\n",
            Updated("namespace N;\n\npublic class A { public int X; }\n", "namespace N; public class A { public int X; public int Y; }"));
    }

    [Fact]
    public void RemovingAMemberThatSharesALineKeepsTheRest()
    {
        Assert.Equal(
            "namespace N;\n\npublic class A { public int X; }\n",
            Updated("namespace N;\n\npublic class A { public int X; public int Y; }\n", "namespace N; public class A { public int X; }"));
    }

    [Fact]
    public void ADocCommentOnTheTypesLineMovesToItsOwnLine()
    {
        Assert.Equal(
            "namespace N;\n\n/// <summary>New.</summary>\npublic class A\n{\n}\n",
            Updated("namespace N;\n\n/** Old. */ public class A\n{\n}\n", "namespace N; /// <summary>New.</summary>\npublic class A { }"));
    }

    [Fact]
    public void ADocCommentAfterTheAttributesIsReplacedInPlace()
    {
        Assert.Equal(
            "namespace N;\n\npublic class A\n{\n    [Note(\"n\", 0, 0)]\n    /// <summary>New.</summary>\n    public int X;\n}\n",
            Updated("namespace N;\n\npublic class A\n{\n    [Note(\"n\", 0, 0)]\n    /// <summary>Old.</summary>\n    public int X;\n}\n", "namespace N; public class A { /// <summary>New.</summary>\npublic int X; }"));
    }

    [Fact]
    public void AOneLineEnumIsUpdated()
    {
        Assert.Equal(
            "namespace N;\n\npublic enum E {\n    A,\n    C\n}\n",
            Updated("namespace N;\n\npublic enum E { A, B }\n", "namespace N; public enum E { A, C }"));
    }

    [Fact]
    public void EdgesToAKeptTypeOfTheSameNameStay()
    {
        var csd = "using Csd;\n[diagram: Include(\"N.*\", \"M.*\")]\nnamespace N\n{\n    [Draw<B>(1, 2)]\n    public class A : B\n    {\n    }\n\n    public class B\n    {\n    }\n}\n\nnamespace M\n{\n    public class B\n    {\n    }\n}\n";
        var text = Updated(csd, "namespace N { public class A : B { } public class B { } }");

        Assert.Contains("[Draw<B>(1, 2)]", text, StringComparison.Ordinal);
        Assert.DoesNotContain("namespace M\n{\n    public class B", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ATypeCarryingTheFileAttributesIsKeptWhenNothingWouldFollowIt()
    {
        var csd = "using Csd;\n[diagram: Include(\"A\")]\n[Position(1, 1)]\npublic class A\n{\n}\n";
        var outcome = Update(csd, "class C { }");

        Assert.Empty(outcome.Edits);
        Assert.Contains(outcome.Diagnostics, d => d.Code == "CSD0205");
    }

    [Fact]
    public void ReplacingEveryMemberLeavesNoBlankLineAfterTheBrace()
    {
        Assert.Equal(
            "namespace N;\n\npublic class A\n{\n    public void M(int a);\n}\n",
            Updated("namespace N;\n\npublic class A\n{\n    public void M();\n}\n", "namespace N; public class A { public void M(int a) { } }"));
    }
}
