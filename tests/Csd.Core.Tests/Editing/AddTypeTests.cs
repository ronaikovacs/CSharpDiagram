using Csd.Core.Contracts;
using Csd.Core.Editing;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>addType</c> (diagram-contract 5.2, D-179, D-180, T-0092).</summary>
public class AddTypeTests
{
    private const string FileScoped = "using Csd;\n\nnamespace S;\n\npublic class A { }";

    [Theory]
    [InlineData(NewTypeShape.Class, "public class N { }")]
    [InlineData(NewTypeShape.AbstractClass, "public abstract class N { }")]
    [InlineData(NewTypeShape.StaticClass, "public static class N { }")]
    [InlineData(NewTypeShape.Interface, "public interface N { }")]
    [InlineData(NewTypeShape.Struct, "public struct N { }")]
    [InlineData(NewTypeShape.Record, "public record N { }")]
    [InlineData(NewTypeShape.RecordStruct, "public record struct N { }")]
    [InlineData(NewTypeShape.Enum, "public enum N { }")]
    public void EveryShapeWritesItsKeywords(NewTypeShape shape, string declaration)
    {
        Assert.Equal(FileScoped + $"\n\n[Position(10, 20)]\n{declaration}", Apply(FileScoped, new AddTypeEdit(shape, "N", 10.4, 19.6)));
    }

    [Fact]
    public void AFileScopedNamespaceGetsTheTypeAfterTheLastOne()
    {
        const string text = "using Csd;\n\nnamespace S;\n\npublic class A { }\n\npublic class B { } // last\n";
        Assert.Equal(text + "\n[Position(0, 0)]\npublic class N { }\n", Apply(text, new AddTypeEdit(NewTypeShape.Class, "N", 0, 0)));
    }

    [Fact]
    public void ABlockNamespaceGetsTheTypeIndentedAfterItsLastType()
    {
        const string text = "using Csd;\n\nnamespace S\n{\n    public class A\n    {\n    }\n}\n";
        Assert.Equal(
            "using Csd;\n\nnamespace S\n{\n    public class A\n    {\n    }\n\n    [Position(5, 5)]\n    public interface IN { }\n}\n",
            Apply(text, new AddTypeEdit(NewTypeShape.Interface, "IN", 5, 5)));
    }

    [Fact]
    public void TheLastBlockNamespaceWins()
    {
        const string text = "using Csd;\n\nnamespace S\n{\n    public class A { }\n}\n\nnamespace T\n{\n    public class B { }\n}\n";
        var result = Apply(text, new AddTypeEdit(NewTypeShape.Class, "A", 0, 0));
        Assert.Contains("namespace T\n{\n    public class B { }\n\n    [Position(0, 0)]\n    public class A { }\n}\n", result, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("namespace S { public class A { } }\n", "namespace S { public class A { }\n\n[Position(0, 0)]\npublic class N { }\n }\n")]
    [InlineData("namespace R { namespace S { public class A { } } }\n", "namespace S { public class A { }\n\n[Position(0, 0)]\npublic class N { }\n } }\n")]
    [InlineData("namespace S;\n\npublic class A { } /* x\n y */\n", "public class A { }\n\n[Position(0, 0)]\npublic class N { }\n /* x\n y */\n")]
    public void MoreCodeAfterTheLastTypeOnItsLineIsKept(string text, string expected)
    {
        Assert.EndsWith(expected, Apply("using Csd;\n\n" + text, new AddTypeEdit(NewTypeShape.Class, "N", 0, 0)), StringComparison.Ordinal);
    }

    [Fact]
    public void ATypeLeftOpenIsUnreadable()
    {
        Assert.Equal(ErrorCodes.UnreadableText, Fail("using Csd;\n\nnamespace S;\n\npublic class B {\n", new AddTypeEdit(NewTypeShape.Class, "N", 0, 0)).Code);
    }

    [Fact]
    public void TheGlobalNamespaceGetsTheTypeAfterTheLastOne()
    {
        const string text = "using Csd;\n\npublic class A { }\n";
        Assert.Equal(text + "\n[Position(1, 2)]\npublic struct P { }\n", Apply(text, new AddTypeEdit(NewTypeShape.Struct, "P", 1, 2)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("// A diagram\n")]
    [InlineData("using Csd;\n\nnamespace S;\n")]
    [InlineData("using Csd;\n\n\n\n")]
    public void AFileWithoutTypesGetsTheTypeAtItsEnd(string text)
    {
        var result = Apply(text, new AddTypeEdit(NewTypeShape.Class, "Class1", 0, 0)).ReplaceLineEndings("\n");
        Assert.EndsWith("\n[Position(0, 0)]\npublic class Class1 { }\n", result, StringComparison.Ordinal);
        Assert.Contains("using Csd;", result, StringComparison.Ordinal);
        Assert.DoesNotContain("\n\n\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptyFileGetsTheUsingAndTheType()
    {
        Assert.Equal("using Csd;\n\n[Position(0, 0)]\npublic class Class1 { }\n", Apply("", new AddTypeEdit(NewTypeShape.Class, "Class1", 0, 0)).ReplaceLineEndings("\n"));
    }

    [Fact]
    public void CrLfTextKeepsItsLineEndings()
    {
        const string text = "using Csd;\r\n\r\nnamespace S;\r\n\r\npublic class A { }\r\n";
        Assert.Equal(text + "\r\n[Position(0, 0)]\r\npublic class N { }\r\n", Apply(text, new AddTypeEdit(NewTypeShape.Class, "N", 0, 0)));
    }

    [Theory]
    [InlineData("Position", "Csd.Position")]
    [InlineData("Note", "Position")]
    public void ATypeNamedPositionGetsTheQualifiedAttribute(string name, string attribute)
    {
        Assert.EndsWith($"\n[{attribute}(3, 4)]\npublic class {name} {{ }}", Apply(FileScoped, new AddTypeEdit(NewTypeShape.Class, name, 3, 4)), StringComparison.Ordinal);
    }

    [Fact]
    public void TheGridSnapsThePosition()
    {
        var outcome = EditApplier.Apply(FileScoped, new AddTypeEdit(NewTypeShape.Class, "N", 14, 26), Settings with { Grid = 10 }, TextMetrics.Default);
        Assert.Contains("[Position(10, 30)]", ApplyEdits(FileScoped, outcome.Edits), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1A")]
    [InlineData("A B")]
    [InlineData("A<T>")]
    [InlineData("class")]
    [InlineData("@class")]
    [InlineData("@A")]
    [InlineData("A.B")]
    [InlineData("record")]
    [InlineData("var")]
    public void BadNamesAreRejected(string name)
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(FileScoped, new AddTypeEdit(NewTypeShape.Class, name, 0, 0)).Code);
    }

    [Fact]
    public void ANameTakenInTheNamespaceIsRejected()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(FileScoped, new AddTypeEdit(NewTypeShape.Interface, "A", 0, 0)).Code);
    }

    [Fact]
    public void AGenericTypeOrANestedTypeOfTheSameNameIsNoClash()
    {
        const string text = "using Csd;\n\nnamespace S;\n\npublic class G<T> { public class N { } }\n";
        var result = Apply(text, new AddTypeEdit(NewTypeShape.Class, "G", 0, 0));
        result = Apply(result, new AddTypeEdit(NewTypeShape.Class, "N", 0, 0));
        Assert.Contains("public class G { }", result, StringComparison.Ordinal);
        Assert.Contains("public class N { }\n", result, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSameNameInAnotherNamespaceIsNoClash()
    {
        const string text = "using Csd;\n\nnamespace S\n{\n    public class A { }\n}\n\nnamespace T\n{\n    public class B { }\n}\n";
        Assert.Contains("    public class A { }\n}\n", Apply(text, new AddTypeEdit(NewTypeShape.Class, "A", 0, 0)), StringComparison.Ordinal);
    }

    [Fact]
    public void AddedHasTheNewBoxAndTheEditIsOneChange()
    {
        var outcome = EditApplier.Apply(FileScoped, new AddTypeEdit(NewTypeShape.Class, "N", 0, 0), Settings, TextMetrics.Default);
        Assert.Equal(["S.N"], outcome.Added);
        Assert.Single(outcome.Edits);
    }

    [Fact]
    public void ABatchOfTwoAddsReportsBothBoxes()
    {
        var outcome = EditApplier.Apply(FileScoped, new BatchEdit([new AddTypeEdit(NewTypeShape.Class, "M", 0, 0), new AddTypeEdit(NewTypeShape.Enum, "N", 0, 100)]), Settings, TextMetrics.Default);
        Assert.Null(outcome.Error);
        Assert.Equal(["S.M", "S.N"], outcome.Added);
    }
}
