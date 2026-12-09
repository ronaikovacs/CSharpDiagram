using Csd.Core.Contracts;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>setTypeKind</c> (diagram-contract 5.2, D-103, T-0074).</summary>
public class KindEditTests
{
    private const string Text = """
        using Csd;
        namespace S;

        /// <summary>Doc.</summary>
        [Position(1, 2)]
        public sealed class T : IBase // trailing
        {
            public int A { get; set; }
        }

        public interface IBase { }
        public enum E { A }
        public record R(int X);
        """;

    [Theory]
    [InlineData(TypeShape.AbstractClass, "public abstract class T : IBase")]
    [InlineData(TypeShape.StaticClass, "public static class T : IBase")]
    [InlineData(TypeShape.Interface, "public interface T : IBase")]
    [InlineData(TypeShape.Struct, "public struct T : IBase")]
    [InlineData(TypeShape.Record, "public sealed record T : IBase")]
    [InlineData(TypeShape.RecordStruct, "public record struct T : IBase")]
    [InlineData(TypeShape.Class, "public sealed class T : IBase")]
    public void ChangesTheKeywordAndModifiersAndKeepsTheRest(TypeShape shape, string header)
    {
        Assert.Equal(Text.Replace("public sealed class T : IBase", header, StringComparison.Ordinal), Apply(Text, new SetTypeKindEdit("S.T", shape)));
    }

    [Theory]
    [InlineData(TypeShape.Class, "public class R(int X);")]
    [InlineData(TypeShape.RecordStruct, "public record struct R(int X);")]
    [InlineData(TypeShape.AbstractClass, "public abstract class R(int X);")]
    public void RecordsKeepTheirPrimaryConstructor(TypeShape shape, string declaration)
    {
        Assert.Equal(Text.Replace("public record R(int X);", declaration, StringComparison.Ordinal), Apply(Text, new SetTypeKindEdit("S.R", shape)));
    }

    [Fact]
    public void EveryPartChangesAndPartialStaysBeforeTheKeyword()
    {
        const string text = """
            namespace S;
            public static partial class P { }
            partial class P { }
            """;

        Assert.Equal("""
            namespace S;
            public abstract partial class P { }
            abstract partial class P { }
            """, Apply(text, new SetTypeKindEdit("S.P", TypeShape.AbstractClass)));
        Assert.Equal("""
            namespace S;
            public partial record struct P { }
            partial record struct P { }
            """, Apply(text, new SetTypeKindEdit("S.P", TypeShape.RecordStruct)));
    }

    [Fact]
    public void StructModifiersGoWhenItBecomesAClass()
    {
        const string text = "namespace S;\npublic readonly ref struct V { }\n";

        Assert.Equal("namespace S;\npublic class V { }\n", Apply(text, new SetTypeKindEdit("S.V", TypeShape.Class)));
    }

    [Theory]
    [InlineData("S.E", TypeShape.Class)]
    [InlineData("S.R", TypeShape.Interface)]
    [InlineData("S.R", TypeShape.StaticClass)]
    [InlineData("S.T::A", TypeShape.Class)]
    public void InvalidTargetsAreRejected(string box, TypeShape shape)
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new SetTypeKindEdit(box, shape)).Code);
    }

    [Fact]
    public void TheModelReportsTheNewShape()
    {
        var text = Apply(Text, new SetTypeKindEdit("S.T", TypeShape.StaticClass));
        var box = Csd.Core.Diagram.DiagramBuilder.Build(Csd.Core.Model.CsdParser.Parse(text), TextMetrics.Default).Model!.Boxes.Single(b => b.Id == "S.T");

        Assert.Equal(TypeShape.StaticClass, box.Shape);
    }
}
