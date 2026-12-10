using Csd.Core.Contracts;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>removeBaseType</c> and <c>deleteType</c> (diagram-contract 5.2, D-177, D-178, T-0093).</summary>
public class DeleteTypeTests
{
    private const string Head = "using Csd;\n\nnamespace S;\n\n";

    private static string Remove(string body, string edge) => Apply(Head + body, new RemoveBaseTypeEdit(edge))[Head.Length..];

    private static string Delete(string body, string box) => Apply(Head + body, new DeleteTypeEdit(box))[Head.Length..];

    // --- removeBaseType ----------------------------------------------------------------------

    [Theory]
    [InlineData("public class B { }\npublic class A : B { }\n", "generalization:S.A->B", "public class B { }\npublic class A { }\n")]
    [InlineData("public interface I { }\npublic interface J { }\npublic class A : I, J { }\n", "realization:S.A->I", "public interface I { }\npublic interface J { }\npublic class A : J { }\n")]
    [InlineData("public interface I { }\npublic interface J { }\npublic class A : I, J { }\n", "realization:S.A->J", "public interface I { }\npublic interface J { }\npublic class A : I { }\n")]
    [InlineData("public interface I { }\npublic interface J { }\npublic interface K { }\npublic class A : I, J, K { }\n", "realization:S.A->J", "public interface I { }\npublic interface J { }\npublic interface K { }\npublic class A : I, K { }\n")]
    [InlineData("public interface I { }\npublic class A<T> : I where T : class { }\n", "realization:S.A`1->I", "public interface I { }\npublic class A<T> where T : class { }\n")]
    [InlineData("public record B(int X);\npublic record A(int X) : B(X);\n", "generalization:S.A->B", "public record B(int X);\npublic record A(int X);\n")]
    [InlineData("public interface I { }\npublic class A :\n    I,\n    System.IDisposable { }\n", "realization:S.A->I", "public interface I { }\npublic class A :\n    System.IDisposable { }\n")]
    [InlineData("public interface I { }\npublic class A : global::S.I { }\n", "realization:S.A->global::S.I", "public interface I { }\npublic class A { }\n")]
    public void TheEntryIsRemoved(string body, string edge, string expected)
    {
        Assert.Equal(expected, Remove(body, edge));
    }

    [Fact]
    public void EveryPartialPartLosesTheEntry()
    {
        const string body = "public interface I { }\npublic partial class A : I { }\npublic partial class A : S.I, System.IDisposable { }\n";
        Assert.Equal("public interface I { }\npublic partial class A { }\npublic partial class A : System.IDisposable { }\n", Remove(body, "realization:S.A->I"));
    }

    [Fact]
    public void AnAliasedEntryIsRemoved()
    {
        const string text = "using Csd;\nusing J = S.I;\n\nnamespace S;\n\npublic interface I { }\npublic class A : J { }\n";
        Assert.EndsWith("public class A { }\n", Apply(text, new RemoveBaseTypeEdit("realization:S.A->J")), StringComparison.Ordinal);
    }

    [Fact]
    public void TwoEntriesOfOneGenericBoxAreRemovedOneAtATime()
    {
        const string body = "public interface IRepo<T> { }\npublic class O { }\npublic class P { }\npublic class A : IRepo<O>, IRepo<P> { }\n";
        Assert.EndsWith("public class A : IRepo<P> { }\n", Remove(body, "realization:S.A->IRepo<O>"), StringComparison.Ordinal);
        Assert.EndsWith("public class A : IRepo<O> { }\n", Remove(body, "realization:S.A->IRepo<P>"), StringComparison.Ordinal);
    }

    [Fact]
    public void TypeLevelRoutingForTheTargetGoesToo()
    {
        const string body = "public interface I { }\npublic interface J { }\n[Position(0, 0), From<I>(Side.Top), To<I>(Side.Bottom), Draw<I>(20, -20), From<J>(Side.Left)]\npublic class A : I, J { }\n";
        Assert.Equal(
            "public interface I { }\npublic interface J { }\n[Position(0, 0), From<J>(Side.Left)]\npublic class A : J { }\n",
            Remove(body, "realization:S.A->I"));
    }

    [Fact]
    public void StringFormRoutingGoesToo()
    {
        const string body = "public interface I { }\n[From(\"I\", Side.Top)]\npublic class A : I { }\n";
        Assert.Equal("public interface I { }\npublic class A { }\n", Remove(body, "realization:S.A->I"));
    }

    [Theory]
    [InlineData("realization:S.A->Nope")]
    [InlineData("association:S.A::_b")]
    [InlineData("nesting:S.A->S.A.N")]
    public void OtherEdgesAreRejected(string edge)
    {
        const string body = "public interface I { }\npublic class B { }\npublic class A : I { private B _b; public class N { } }\n";
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Head + body, new RemoveBaseTypeEdit(edge)).Code);
    }

    // --- deleteType --------------------------------------------------------------------------

    [Fact]
    public void TheTypeGoesWithItsAttributesDocCommentAndOneBlankLine()
    {
        const string body = "public class A { }\n\n/// <summary>B.</summary>\n[Position(10, 10)]\n[Note(\"n\", 0, 0)]\npublic class B\n{\n    public int X;\n}\n\npublic class C { }\n";
        Assert.Equal("public class A { }\n\npublic class C { }\n", Delete(body, "S.B"));
    }

    [Theory]
    [InlineData("public class A { }\n\npublic class B { }\n", "S.B", "public class A { }\n")]
    [InlineData("public class A { } public class B { }\n", "S.A", "public class B { }\n")]
    [InlineData("public class A { } public class B { }\n", "S.B", "public class A { }\n")]
    [InlineData("public struct P : System.IEquatable<P> { }\npublic interface I : System.IDisposable { }\n", "S.P", "public interface I : System.IDisposable { }\n")]
    public void TheTextAroundItStaysTidy(string body, string box, string expected)
    {
        Assert.Equal(expected, Delete(body, box));
    }

    [Fact]
    public void CrLfTextKeepsItsLineEndings()
    {
        const string text = "using Csd;\r\n\r\nnamespace S;\r\n\r\npublic interface I { }\r\n\r\npublic class A : I, J { }\r\n\r\npublic interface J { }\r\n";
        Assert.Equal("using Csd;\r\n\r\nnamespace S;\r\n\r\npublic class A : J { }\r\n\r\npublic interface J { }\r\n", Apply(text, new DeleteTypeEdit("S.I")));
    }

    [Fact]
    public void RoutingSpelledDifferentlyGoesWithItsBase()
    {
        const string body = "public interface I<T> { }\npublic class O { }\n[From<I<S.O>>(Side.Top)]\npublic class A : I<O> /* the repo */ { }\n";
        Assert.Equal("public interface I<T> { }\npublic class O { }\npublic class A /* the repo */ { }\n", Remove(body, "realization:S.A->I<O>"));
    }

    [Fact]
    public void AnOrdinaryCommentAboveStays()
    {
        Assert.Equal("// about B\npublic class C { }\n", Delete("// about B\npublic class B { }\npublic class C { }\n", "S.B"));
    }

    [Fact]
    public void BaseEntriesNamingItGoAndMembersStay()
    {
        const string body = "public interface I { }\n[From<I>(Side.Top)]\npublic class A : I, System.IDisposable\n{\n    public I Field;\n    public void M(I i) { }\n}\n";
        Assert.Equal("public class A : System.IDisposable\n{\n    public I Field;\n    public void M(I i) { }\n}\n", Delete(body, "S.I"));
    }

    [Fact]
    public void QualifiedGlobalAndGenericEntriesGo()
    {
        const string body = "public interface IRepo<T> { }\npublic class A : IRepo<int> { }\npublic class B : S.IRepo<A> { }\npublic class C : global::S.IRepo<B> { }\n";
        Assert.Equal("public class A { }\npublic class B { }\npublic class C { }\n", Delete(body, "S.IRepo`1"));
    }

    [Fact]
    public void AGenericOfTheSameNameIsNotTouched()
    {
        const string body = "public interface I { }\npublic interface I<T> { }\npublic class A : I, I<int> { }\n";
        Assert.Equal("public interface I<T> { }\npublic class A : I<int> { }\n", Delete(body, "S.I"));
    }

    [Fact]
    public void EveryPartialPartGoes()
    {
        Assert.Equal("public class C { }\n", Delete("public partial class B { }\npublic class C { }\npublic partial class B { int x; }\n", "S.B"));
    }

    [Fact]
    public void NestedTypesGoWithTheirBaseMentions()
    {
        const string body = "public class O\n{\n    public interface IN { }\n}\n\npublic class A : O.IN { }\n";
        Assert.Equal("public class A { }\n", Delete(body, "S.O"));
    }

    [Fact]
    public void ANestedTypeCanBeDeleted()
    {
        const string body = "public class O\n{\n    public int X;\n\n    public class N { }\n}\n";
        Assert.Equal("public class O\n{\n    public int X;\n}\n", Delete(body, "S.O.N"));
    }

    [Fact]
    public void ADelegateCanBeDeleted()
    {
        Assert.Equal("public class C { }\n", Delete("public delegate void D(int x);\npublic class C { }\n", "S.D"));
    }

    [Fact]
    public void AnEmptiedBlockNamespaceStays()
    {
        const string text = "using Csd;\n\nnamespace S\n{\n    public class A { }\n}\n";
        Assert.Equal("using Csd;\n\nnamespace S\n{\n}\n", Apply(text, new DeleteTypeEdit("S.A")));
    }

    [Fact]
    public void IncludePatternsStay()
    {
        const string text = "using Csd;\n\n[diagram: Include(\"S.A\")]\n\nnamespace S;\n\npublic class A { }\n";
        Assert.Contains("Include(\"S.A\")", Apply(text, new DeleteTypeEdit("S.A")), StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownBoxIsRejected()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Head + "public class A { }\n", new DeleteTypeEdit("S.Nope")).Code);
    }
}
