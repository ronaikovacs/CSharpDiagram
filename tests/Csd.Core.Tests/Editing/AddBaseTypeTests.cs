using Csd.Core.Contracts;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>addBaseType</c> (diagram-contract 5.2, D-152, T-0086).</summary>
public class AddBaseTypeTests
{
    private const string Text = """
        namespace S;
        public class Shape { }
        public class Circle : IDraw { }
        public interface IDraw { }
        public interface IMove : IDraw { }
        public struct Point { }
        public record R(int X);
        public static class Util { }
        public enum E { A }
        public class Repo<T> { }
        public class Derived : Exception { }
        public sealed class Box<T> where T : class { }
        """;

    private static string Add(string box, string @base) => Apply(Text, new AddBaseTypeEdit(box, @base));

    [Theory]
    [InlineData("S.Shape", "S.IDraw", "public class Shape : IDraw { }")]
    [InlineData("S.Circle", "S.Shape", "public class Circle : Shape, IDraw { }")]
    [InlineData("S.Circle", "S.IMove", "public class Circle : IDraw, IMove { }")]
    [InlineData("S.Point", "S.IDraw", "public struct Point : IDraw { }")]
    [InlineData("S.R", "S.Shape", "public record R(int X) : Shape;")]
    [InlineData("S.Shape", "S.Repo`1", "public class Shape : Repo<T> { }")]
    [InlineData("S.Box`1", "S.IDraw", "public sealed class Box<T> : IDraw where T : class { }")]
    [InlineData("S.IDraw", "S.IMove", null)]
    public void TheBaseIsWritten(string box, string @base, string? expected)
    {
        if (expected is null)
        {
            Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new AddBaseTypeEdit(box, @base)).Code);
            return;
        }

        Assert.Contains(expected, Add(box, @base), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("S.Shape", "S.Shape")]
    [InlineData("S.Circle", "S.IDraw")]
    [InlineData("S.Point", "S.Shape")]
    [InlineData("S.IDraw", "S.Shape")]
    [InlineData("S.Shape", "S.Point")]
    [InlineData("S.Shape", "S.Util")]
    [InlineData("S.Util", "S.IDraw")]
    [InlineData("S.E", "S.IDraw")]
    [InlineData("S.Derived", "S.Shape")]
    public void InvalidBasesAreRejected(string box, string @base)
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new AddBaseTypeEdit(box, @base)).Code);
    }

    [Fact]
    public void ASecondClassBaseIsRejected()
    {
        var text = Add("S.Circle", "S.Shape");

        Assert.Equal(ErrorCodes.InvalidEdit, Fail(text, new AddBaseTypeEdit("S.Circle", "S.Repo`1")).Code);
    }

    [Fact]
    public void AnInterfaceAfterAnExternalInterfaceIsFine()
    {
        Assert.Contains("class A : IDisposable, IDraw", Apply("namespace S;\nclass A : IDisposable { }\ninterface IDraw { }\n", new AddBaseTypeEdit("S.A", "S.IDraw")), StringComparison.Ordinal);
    }

    [Fact]
    public void ATypeInAnotherNamespaceIsQualified()
    {
        const string text = "namespace A { class X { } }\nnamespace B { class Y { } }\n";

        Assert.Contains("class Y : A.X { }", Apply(text, new AddBaseTypeEdit("B.Y", "A.X")), StringComparison.Ordinal);
    }

    [Fact]
    public void AnOuterNamespaceNeedsNoQualifier()
    {
        const string text = "namespace A { class X { } }\nnamespace A.B { class Y { } }\n";

        Assert.Contains("class Y : X { }", Apply(text, new AddBaseTypeEdit("A.B.Y", "A.X")), StringComparison.Ordinal);
    }

    [Fact]
    public void AShadowedNameIsWrittenInFull()
    {
        const string text = "namespace S { class X { } class Y { class X { } } }\n";

        Assert.Contains("class Y : global::S.X {", Apply(text, new AddBaseTypeEdit("S.Y", "S.X")), StringComparison.Ordinal);
    }

    [Fact]
    public void ANestedBaseIsWrittenWithItsContainer()
    {
        const string text = "namespace S { class O { public class N { } } class Y { } }\n";

        Assert.Contains("class Y : O.N { }", Apply(text, new AddBaseTypeEdit("S.Y", "S.O.N")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("partial class A : IX { }\npartial class A : B { }")]
    [InlineData("partial class A : IX { }\npartial class A : Exception { }")]
    public void AClassBaseInAnotherPartCounts(string parts)
    {
        var text = $"namespace S;\n{parts}\ninterface IX {{ }}\nclass B {{ }}\nclass C {{ }}\n";

        Assert.Equal(ErrorCodes.InvalidEdit, Fail(text, new AddBaseTypeEdit("S.A", "S.C")).Code);
    }

    [Theory]
    [InlineData("S.O", "S.O.N")]
    [InlineData("S.O::M()", "S.X")]
    public void NestedBasesAndMemberIdsAreRejected(string box, string @base)
    {
        const string text = "namespace S;\nclass O { class N { } void M(); }\nclass X { }\n";

        Assert.Equal(ErrorCodes.InvalidEdit, Fail(text, new AddBaseTypeEdit(box, @base)).Code);
    }

    [Theory]
    [InlineData("record struct P(int X);", "S.P", "record struct P(int X) : IX;")]
    [InlineData("class P(int x) { }", "S.P", "class P(int x) : IX { }")]
    [InlineData("class P // note\r\n{\r\n}", "S.P", "class P : IX // note\r\n{")]
    public void MoreDeclarationShapes(string declaration, string box, string expected)
    {
        var text = $"namespace S;\n{declaration}\ninterface IX {{ }}\n";

        Assert.Contains(expected, Apply(text, new AddBaseTypeEdit(box, "S.IX")), StringComparison.Ordinal);
    }

    [Fact]
    public void CyclesAreRejected()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Text, new AddBaseTypeEdit("S.IDraw", "S.IMove")).Code);

        var chain = "namespace S;\nclass A { }\nclass B : A { }\nclass C : B { }\n";
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(chain, new AddBaseTypeEdit("S.A", "S.C")).Code);
    }
}
