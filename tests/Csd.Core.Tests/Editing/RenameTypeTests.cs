using Csd.Core.Contracts;
using Csd.Core.Editing;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>renameType</c> (diagram-contract 5.2, D-183, T-0099).</summary>
public class RenameTypeTests
{
    private const string Head = "using Csd;\n\nnamespace S;\n\n";

    private static string Rename(string body, string box, string name) => Apply(Head + body, new RenameTypeEdit(box, name))[Head.Length..];

    private static string Refused(string body, string box, string name)
    {
        var error = Fail(Head + body, new RenameTypeEdit(box, name));
        Assert.Equal(ErrorCodes.InvalidEdit, error.Code);
        return error.Message;
    }

    [Fact]
    public void TheDeclarationConstructorsAndDestructorAreRenamed()
    {
        const string body = "public class A\n{\n    public A();\n    public A(int x);\n    ~A();\n    public A Self { get; }\n}\n";
        Assert.Equal("public class B\n{\n    public B();\n    public B(int x);\n    ~B();\n    public B Self { get; }\n}\n", Rename(body, "S.A", "B"));
    }

    [Theory]
    [InlineData("public class A { }\npublic class C : A { }\n", "public class B { }\npublic class C : B { }\n")]
    [InlineData("public interface A { }\npublic class C : A, System.IDisposable { }\n", "public interface B { }\npublic class C : B, System.IDisposable { }\n")]
    [InlineData("public class A { }\npublic class C { public A? X; public List<A> Y; public A[] Z; }\n", "public class B { }\npublic class C { public B? X; public List<B> Y; public B[] Z; }\n")]
    [InlineData("public class A { }\npublic class C { public A M(A a, Dictionary<string, A> d); }\n", "public class B { }\npublic class C { public B M(B a, Dictionary<string, B> d); }\n")]
    [InlineData("public class A { }\npublic class C<T> where T : A { }\n", "public class B { }\npublic class C<T> where T : B { }\n")]
    [InlineData("public class A { }\npublic class C { public S.A X; public global::S.A Y; }\n", "public class B { }\npublic class C { public S.B X; public global::S.B Y; }\n")]
    [InlineData("public class A { public class N { } }\npublic class C { public A.N X; }\n", "public class B { public class N { } }\npublic class C { public B.N X; }\n")]
    [InlineData("public class A { public static int Count; }\npublic class C { public int M() => A.Count + typeof(A).Name.Length + nameof(A).Length; }\n",
        "public class B { public static int Count; }\npublic class C { public int M() => B.Count + typeof(B).Name.Length + nameof(B).Length; }\n")]
    public void ReferencesAreRenamed(string body, string expected)
    {
        Assert.Equal(expected, Rename(body, "S.A", "B"));
    }

    [Fact]
    public void EveryPartialPartIsRenamed()
    {
        const string body = "public partial class A { }\npublic partial class A : System.IDisposable { }\n";
        Assert.Equal("public partial class B { }\npublic partial class B : System.IDisposable { }\n", Rename(body, "S.A", "B"));
    }

    [Fact]
    public void GenericTypesKeepTheirTypeParameters()
    {
        const string body = "public class A<T> { public A<T> Next; }\npublic class C { public A<int> X; public A Y; }\n";
        // `A` without arguments is another type (not declared here), so it stays.
        Assert.Equal("public class B<T> { public B<T> Next; }\npublic class C { public B<int> X; public A Y; }\n", Rename(body, "S.A`1", "B"));
    }

    [Fact]
    public void NestedTypesAreRenamedInTheirScope()
    {
        const string body = "public class O\n{\n    public class A { }\n    public A X;\n}\npublic class C { public O.A Y; public A Z; }\npublic class A { }\n";
        Assert.Equal("public class O\n{\n    public class B { }\n    public B X;\n}\npublic class C { public O.B Y; public A Z; }\npublic class A { }\n", Rename(body, "S.O.A", "B"));
    }

    [Fact]
    public void OtherSymbolsWithTheSameNameStay()
    {
        const string text = "using Csd;\n\nnamespace S\n{\n    public class A { public int A2; }\n    public class C { public A X; public int M(int A) => A; public string P => \"A\"; }\n}\n\nnamespace T\n{\n    public class A { }\n    public class D { public A Y; public S.A Z; }\n}\n";
        Assert.Equal(
            "using Csd;\n\nnamespace S\n{\n    public class B { public int A2; }\n    public class C { public B X; public int M(int A) => A; public string P => \"A\"; }\n}\n\nnamespace T\n{\n    public class A { }\n    public class D { public A Y; public S.B Z; }\n}\n",
            Apply(text, new RenameTypeEdit("S.A", "B")));
    }

    [Fact]
    public void AMemberWithTheNameWinsInExpressions()
    {
        const string body = "public class A { public static int N; }\npublic class C { public int A => 1; public int M() => A; }\n";
        Assert.Equal("public class B { public static int N; }\npublic class C { public int A => 1; public int M() => A; }\n", Rename(body, "S.A", "B"));
    }

    [Fact]
    public void DiagramAttributesAndTheirStringFormsAreRenamed()
    {
        const string body = "public interface A { }\n[From<A>(Side.Top, 0.5)]\n[To(\"A\", Side.Bottom, 0.5)]\n[Draw(nameof(A), 20)]\n[Note(\"A stays\")]\npublic class C : A { }\n";
        Assert.Equal("public interface B { }\n[From<B>(Side.Top, 0.5)]\n[To(\"B\", Side.Bottom, 0.5)]\n[Draw(nameof(B), 20)]\n[Note(\"A stays\")]\npublic class C : B { }\n", Rename(body, "S.A", "B"));
    }

    [Fact]
    public void AGenericStringFormIsRenamed()
    {
        const string body = "public interface A<T> { }\n[To(\"A<int>\", Side.Bottom, 0.5)]\n[From(\"A\", Side.Top, 0.5)]\npublic class C : A<int> { }\n";
        Assert.Equal("public interface B<T> { }\n[To(\"B<int>\", Side.Bottom, 0.5)]\n[From(\"A\", Side.Top, 0.5)]\npublic class C : B<int> { }\n", Rename(body, "S.A`1", "B"));
    }

    [Fact]
    public void AliasesUsingStaticAndCrefsAreRenamed()
    {
        const string text = "using Csd;\nusing X = S.A;\nusing static S.A;\n\nnamespace S;\n\n/// <summary>See <see cref=\"A\"/> and <see cref=\"A.N\"/>.</summary>\npublic class A { public static int N; }\npublic class C : X { }\n";
        Assert.Equal(
            "using Csd;\nusing X = S.B;\nusing static S.B;\n\nnamespace S;\n\n/// <summary>See <see cref=\"B\"/> and <see cref=\"B.N\"/>.</summary>\npublic class B { public static int N; }\npublic class C : X { }\n",
            Apply(text, new RenameTypeEdit("S.A", "B")));
    }

    [Fact]
    public void CommentsStay()
    {
        const string body = "// A is the root\npublic class A { } /* A */\n";
        Assert.Equal("// A is the root\npublic class B { } /* A */\n", Rename(body, "S.A", "B"));
    }

    [Fact]
    public void DelegatesEnumsAndStructsCanBeRenamed()
    {
        Assert.Equal("public delegate void B(int x);\npublic class C { public event B E; }\n", Rename("public delegate void A(int x);\npublic class C { public event A E; }\n", "S.A", "B"));
        Assert.Equal("public enum B { X }\npublic class C { public B K = B.X; }\n", Rename("public enum A { X }\npublic class C { public A K = A.X; }\n", "S.A", "B"));
        Assert.Equal("public record struct B(int X);\n", Rename("public record struct A(int X);\n", "S.A", "B"));
    }

    [Fact]
    public void CrlfIsKept()
    {
        Assert.Equal("public class B { }\r\npublic class C : B { }\r\n", Rename("public class A { }\r\npublic class C : A { }\r\n", "S.A", "B"));
    }

    [Theory]
    [InlineData("A", "already named")]
    [InlineData("1B", "not a valid type name")]
    [InlineData("class", "not a valid type name")]
    [InlineData("@B", "not a valid type name")]
    [InlineData("record", "not a valid type name")]
    [InlineData("C", "already exists")]
    [InlineData("P", "member, nested type or type parameter")]
    [InlineData("N", "member, nested type or type parameter")]
    public void BadNamesAreRefused(string name, string message)
    {
        const string body = "public class A { public int P; public class N { } }\npublic class C { }\n";
        Assert.Contains(message, Refused(body, "S.A", name), StringComparison.Ordinal);
    }

    [Fact]
    public void ATypeParameterNameIsRefused()
    {
        Assert.Contains("type parameter", Refused("public class A<T> { }\n", "S.A`1", "T"), StringComparison.Ordinal);
    }

    [Fact]
    public void AGenericTypeOfAnotherArityMayShareTheName()
    {
        Assert.Equal("public class C { }\npublic class C<T> { }\n", Rename("public class A { }\npublic class C<T> { }\n", "S.A", "C"));
    }

    [Fact]
    public void ANestedTypeMayNotTakeAMemberNameOfItsContainer()
    {
        Assert.Contains("already has a member", Refused("public class O { public int B; public class A { } }\n", "S.O.A", "B"), StringComparison.Ordinal);
    }

    [Fact]
    public void NameCaptureIsRefused()
    {
        // `B` in C means the nested type O.B; renaming the outer A to B would not change that, but renaming O's nested A to B
        // would make `B` in O mean the renamed type instead of S.B.
        const string body = "public class B { }\npublic class O\n{\n    public class A { }\n    public B X;\n}\n";
        Assert.Contains("would change what 'B' refers to", Refused(body, "S.O.A", "B"), StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownBoxesAreRefused()
    {
        Assert.Contains("Unknown box", Refused("public class A { }\n", "S.Nope", "B"), StringComparison.Ordinal);
    }

    [Fact]
    public void RenamedListsEveryChangedId()
    {
        const string text = "using Csd;\n\nnamespace S;\n\n[Note(\"root\", 10, 10)]\npublic class A\n{\n    public A(int x);\n    public int P { get; }\n    public class N { }\n}\npublic class C : A\n{\n    public A Owner { get; }\n    public void M(A a);\n}\n";
        var renamed = EditApplier.Apply(text, new RenameTypeEdit("S.A", "B"), Settings, TextMetrics.Default).Renamed!;

        Assert.Contains(new RenamedId("S.A", "S.B"), renamed);
        Assert.Contains(new RenamedId("S.A.N", "S.B.N"), renamed);
        Assert.Contains(new RenamedId("S.A::A(int)", "S.B::B(int)"), renamed);
        Assert.Contains(new RenamedId("S.A::P", "S.B::P"), renamed);
        Assert.Contains(new RenamedId("S.C::M(A)", "S.C::M(B)"), renamed);
        Assert.Contains(new RenamedId("generalization:S.C->A", "generalization:S.C->B"), renamed);
        Assert.Contains(new RenamedId("note:S.A#0", "note:S.B#0"), renamed);
        Assert.DoesNotContain(renamed, r => r.From == "S.C");
        Assert.DoesNotContain(renamed, r => r.From == "S.C::Owner" || r.From == "association:S.C::Owner");
    }

    // --- review cases (T-0099) -----------------------------------------------------------

    [Fact]
    public void ANestedTypeOfAGenericTypeIsRenamedThroughItsQualifier()
    {
        const string body = "public class O<T> { public class I { } }\npublic class C { public O<int>.I X; }\n";
        Assert.Equal("public class O<T> { public class J { } }\npublic class C { public O<int>.J X; }\n", Rename(body, "S.O`1.I", "J"));
    }

    [Fact]
    public void ANamespaceWithTheTypesNameIsNotARename()
    {
        const string text = "using Csd;\nusing A;\n\nnamespace A;\n\npublic class A { }\npublic class C : A { }\n";
        Assert.Equal("using Csd;\nusing A;\n\nnamespace A;\n\npublic class B { }\npublic class C : B { }\n", Apply(text, new RenameTypeEdit("A.A", "B")));
    }

    [Fact]
    public void ANestedTypeMayNotTakeItsContainersName()
    {
        Assert.Contains("containing type", Refused("public class O { public class A { } }\n", "S.O.A", "O"), StringComparison.Ordinal);
    }

    [Fact]
    public void ATypeParameterWithTheNewNameIsNotCaptured()
    {
        const string body = "public class A { }\npublic class C<B> { public B Y; public A Z; }\n";
        // `A` in C<B> would become the type parameter B: refused. Without it, the type parameter B is left alone.
        Assert.Contains("would change what a reference", Refused(body, "S.A", "B"), StringComparison.Ordinal);
        Assert.Equal("public class B { }\npublic class C<B> { public B Y; }\n", Rename("public class A { }\npublic class C<B> { public B Y; }\n", "S.A", "B"));
    }

    [Fact]
    public void CaptureInAStringFormIsRefused()
    {
        const string body = "public interface A { }\n[To(\"A\", Side.Bottom, 0.5)]\npublic class C : A { public class B { } }\n";
        Assert.Contains("would change what", Refused(body, "S.A", "B"), StringComparison.Ordinal);
    }

    [Fact]
    public void AttributeShortNamesAreRenamed()
    {
        const string body = "public class FooAttribute : System.Attribute { }\n[Foo]\npublic class C { [Foo, FooAttribute] public int X; }\n";
        Assert.Equal("public class BarAttribute : System.Attribute { }\n[Bar]\npublic class C { [Bar, BarAttribute] public int X; }\n", Rename(body, "S.FooAttribute", "BarAttribute"));
        Assert.Equal("public class Baz : System.Attribute { }\n[Baz]\npublic class C { [Baz, Baz] public int X; }\n", Rename(body, "S.FooAttribute", "Baz"));
    }

    [Fact]
    public void RenamedPairsIdsByStructure()
    {
        const string text = "using Csd;\n\nnamespace S;\n\npublic class A { public class N { public int A; } }\npublic class C { public void M(A a, T.A b); }\n";
        var renamed = EditApplier.Apply(text, new RenameTypeEdit("S.A", "B"), Settings, TextMetrics.Default).Renamed!;

        Assert.Contains(new RenamedId("S.A.N::A", "S.B.N::A"), renamed);
        Assert.Contains(new RenamedId("S.C::M(A,T.A)", "S.C::M(B,T.A)"), renamed);
    }

    [Fact]
    public void RenamedFollowsABatchOfRenames()
    {
        const string text = "using Csd;\n\nnamespace S;\n\npublic class A { }\npublic class C : A { }\n";
        var batch = new BatchEdit([new RenameTypeEdit("S.A", "B"), new RenameTypeEdit("S.B", "D")]);
        var renamed = EditApplier.Apply(text, batch, Settings, TextMetrics.Default).Renamed!;

        Assert.Contains(new RenamedId("S.A", "S.D"), renamed);
        Assert.Contains(new RenamedId("generalization:S.C->A", "generalization:S.C->D"), renamed);
    }
}
