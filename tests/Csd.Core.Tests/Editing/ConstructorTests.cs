using Csd.Core.Contracts;
using Csd.Core.Editing;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

/// <summary><c>addMember</c>, <c>editMember</c> and <c>deleteMember</c> for constructors (diagram-contract 5.2, D-184, T-0100).</summary>
public class ConstructorTests
{
    private const string Head = "using Csd;\nusing System;\nnamespace S;\n\n";

    private static MemberSpec Ctor(string name, Access access, params (string Name, string Type)[] parameters) =>
        new(MemberSpecKind.Constructor, name, access, Parameters: [.. parameters.Select(p => new ParameterSpec(p.Name, p.Type))]);

    private static string Add(string body, string box, MemberSpec spec) => Apply(Head + body, new AddMemberEdit(box, spec))[Head.Length..];

    private static string Edit(string body, string member, MemberSpec spec) => Apply(Head + body, new EditMemberEdit(member, spec))[Head.Length..];

    private static string Refused(string body, CanvasEdit edit)
    {
        var error = Fail(Head + body, edit);
        Assert.Equal(ErrorCodes.InvalidEdit, error.Code);
        return error.Message;
    }

    [Fact]
    public void AConstructorGoesAfterTheLastConstructor()
    {
        const string body = "public class T\n{\n    private int _a;\n\n    public T() { }\n\n    public void M();\n}\n";
        Assert.Equal(
            "public class T\n{\n    private int _a;\n\n    public T() { }\n    protected T(int a, Guid id);\n\n    public void M();\n}\n",
            Add(body, "S.T", Ctor("T", Access.Protected, ("a", "int"), ("id", "Guid"))));
    }

    [Fact]
    public void WithoutConstructorsItGoesBeforeTheFirstMethodAndItsComments()
    {
        const string body = "public class T\n{\n    private int _a;\n\n    /// <summary>Does it.</summary>\n    public void M();\n}\n";
        Assert.Equal(
            "public class T\n{\n    private int _a;\n\n    public T(int a);\n    /// <summary>Does it.</summary>\n    public void M();\n}\n",
            Add(body, "S.T", Ctor("T", Access.Public, ("a", "int"))));
        Assert.Equal("public class T { int _a; public T(); void M(); }\n", Add("public class T { int _a; void M(); }\n", "S.T", Ctor("T", Access.Public)));
    }

    [Fact]
    public void WithoutMethodsItGoesAtTheEnd()
    {
        Assert.Equal("public struct T\n{\n    public int A;\n    public T(int a);\n}\n", Add("public struct T\n{\n    public int A;\n}\n", "S.T", Ctor("T", Access.Public, ("a", "int"))));
        Assert.Equal("public record T\n{\n    public T(int a);\n}\n", Add("public record T;\n", "S.T", Ctor("T", Access.Public, ("a", "int"))));
    }

    [Fact]
    public void AGenericTypesConstructorHasTheNameWithoutTypeParameters()
    {
        Assert.Equal("public class T<U> { public T(U u); }\n", Add("public class T<U> { }\n", "S.T`1", Ctor("T", Access.Public, ("u", "U"))));
    }

    [Fact]
    public void TheAddedIdIsReported()
    {
        var result = EditApplier.Apply(Head + "public class T { }\n", new AddMemberEdit("S.T", Ctor("T", Access.Public, ("a", "int"))), Settings, TextMetrics.Default);

        Assert.Contains("S.T::T(int)", result.Added!);
    }

    [Theory]
    [InlineData("public class T { public T(int b) { } }\n", "already has a constructor")]
    [InlineData("public class T(int b) { }\n", "already has a constructor")]
    [InlineData("public record T(int B);\n", "already has a constructor")]
    public void ASecondConstructorWithTheSameParameterTypesIsRefused(string body, string message)
    {
        Assert.Contains(message, Refused(body, new AddMemberEdit("S.T", Ctor("T", Access.Public, ("a", "int")))), StringComparison.Ordinal);
    }

    [Fact]
    public void OverloadsAreAccepted()
    {
        Assert.Equal("public class T(int b) { public T(string a); }\n", Add("public class T(int b) { }\n", "S.T", Ctor("T", Access.Public, ("a", "string"))));
    }

    [Theory]
    [InlineData("public interface T { }\n")]
    [InlineData("public static class T { }\n")]
    [InlineData("public enum T { A }\n")]
    public void TypesWithoutConstructorsRefuseThem(string body)
    {
        Assert.Contains("cannot have a constructor", Refused(body, new AddMemberEdit("S.T", Ctor("T", Access.Public))), StringComparison.Ordinal);
    }

    [Fact]
    public void TheSpecHasOnlyNameAccessAndParameters()
    {
        const string body = "public class T { }\n";
        Assert.Contains("must be called 'T'", Refused(body, new AddMemberEdit("S.T", Ctor("U", Access.Public))), StringComparison.Ordinal);
        Assert.Contains("only an access and parameters", Refused(body, new AddMemberEdit("S.T", Ctor("T", Access.Public) with { Type = "int" })), StringComparison.Ordinal);
        Assert.Contains("only an access and parameters", Refused(body, new AddMemberEdit("S.T", Ctor("T", Access.Public) with { IsStatic = true })), StringComparison.Ordinal);
        Assert.Contains("only an access and parameters", Refused(body, new AddMemberEdit("S.T", Ctor("T", Access.Public) with { Modifier = MemberModifier.Virtual })), StringComparison.Ordinal);
        Assert.Contains("not a C# type", Refused(body, new AddMemberEdit("S.T", Ctor("T", Access.Public, ("a", "int[")))), StringComparison.Ordinal);
        Assert.Contains("same name", Refused(body, new AddMemberEdit("S.T", Ctor("T", Access.Public, ("a", "int"), ("a", "string")))), StringComparison.Ordinal);
    }

    [Fact]
    public void EditKeepsBodyInitializerAttributesAndParameterDetails()
    {
        const string body = "public class T : B\n{\n    /// <summary>Makes one.</summary>\n    [Obsolete] public T([In] ref int a, string s = \"x\") : base(a)\n    {\n        A = a;\n    }\n}\n";
        Assert.Equal(
            "public class T : B\n{\n    /// <summary>Makes one.</summary>\n    [Obsolete] protected T([In] ref int a, Guid id) : base(a)\n    {\n        A = a;\n    }\n}\n",
            Edit(body, "S.T::T(int,string)", Ctor("T", Access.Protected, ("a", "int"), ("id", "Guid"))));
    }

    [Fact]
    public void EditReportsTheNewId()
    {
        var result = EditApplier.Apply(Head + "public class T { public T(int a) { } }\n", new EditMemberEdit("S.T::T(int)", Ctor("T", Access.Public, ("a", "long"))), Settings, TextMetrics.Default);

        Assert.Equal([new RenamedId("S.T::T(int)", "S.T::T(long)")], result.Renamed!);
    }

    [Fact]
    public void TheKindCannotChangeToOrFromConstructor()
    {
        const string body = "public class T { public T(int a) { } public void M(); }\n";
        Assert.Contains("cannot become", Refused(body, new EditMemberEdit("S.T::T(int)", new MemberSpec(MemberSpecKind.Method, "M2", Access.Public, "void"))), StringComparison.Ordinal);
        Assert.Contains("cannot become", Refused(body, new EditMemberEdit("S.T::M()", Ctor("T", Access.Public))), StringComparison.Ordinal);
    }

    [Fact]
    public void EditRefusesAClashWithAnotherConstructor()
    {
        Assert.Contains("already has a constructor", Refused("public class T { public T(int a) { } public T(long a) { } }\n", new EditMemberEdit("S.T::T(long)", Ctor("T", Access.Public, ("a", "int")))), StringComparison.Ordinal);
    }

    [Fact]
    public void StaticAndPrimaryConstructorsCannotBeEditedOrDeleted()
    {
        Refused("public class T { static T() { } }\n", new EditMemberEdit("S.T::T()", Ctor("T", Access.Public)));
        Refused("public class T { static T() { } }\n", new DeleteMemberEdit("S.T::T()"));
        Refused("public class T(int a) { }\n", new DeleteMemberEdit("S.T::T(int)"));
    }

    [Fact]
    public void DeleteRemovesAConstructor()
    {
        Assert.Equal("public class T\n{\n    public int A;\n}\n", Apply(Head + "public class T\n{\n    public int A;\n    /// <summary>Makes one.</summary>\n    public T(int a) { A = a; }\n}\n", new DeleteMemberEdit("S.T::T(int)"))[Head.Length..]);
    }

    [Fact]
    public void AStaticConstructorDoesNotClashWithTheInstanceConstructor()
    {
        Assert.Equal("public class T { static T() { } public T(); }\n", Add("public class T { static T() { } }\n", "S.T", Ctor("T", Access.Public)));
        Assert.Equal("public class T { static T() { } protected T() { } }\n", Edit("public class T { static T() { } public T() { } }\n", "S.T::T()", Ctor("T", Access.Protected)));
    }

    [Fact]
    public void LineBreaksBeforeTheInitializerStay()
    {
        const string body = "public class T\n{\n    public T(int a)\n        : this()\n    {\n    }\n\n    public T() { }\n}\n";
        Assert.Equal("public class T\n{\n    protected T(long a)\n        : this()\n    {\n    }\n\n    public T() { }\n}\n", Edit(body, "S.T::T(int)", Ctor("T", Access.Protected, ("a", "long"))));
    }

    [Fact]
    public void ExpressionBodiesAndCrlfStay()
    {
        var text = (Head + "public class T\n{\n    public int A;\n    public T(int a) => A = a;\n}\n").Replace("\n", "\r\n", StringComparison.Ordinal);
        Assert.Equal(text.Replace("public T(int a)", "internal T(int a, int b)", StringComparison.Ordinal), Apply(text, new EditMemberEdit("S.T::T(int)", Ctor("T", Access.Internal, ("a", "int"), ("b", "int")))));
    }
}
