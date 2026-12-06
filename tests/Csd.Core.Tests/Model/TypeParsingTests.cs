using Csd.Core.Contracts;
using Csd.Core.Model;
using Range = Csd.Core.Contracts.Range;

namespace Csd.Core.Tests.Model;

public class TypeParsingTests
{
    private static CsdModel Parse(string text) => CsdParser.Parse(text);

    private static TypeDecl Single(string text) => Assert.Single(Parse(text).Types);

    [Theory]
    [InlineData("class A {}", TypeKind.Class)]
    [InlineData("interface A {}", TypeKind.Interface)]
    [InlineData("struct A {}", TypeKind.Struct)]
    [InlineData("record A;", TypeKind.Record)]
    [InlineData("record class A(int X);", TypeKind.Record)]
    [InlineData("record struct A(int X);", TypeKind.RecordStruct)]
    [InlineData("enum A { X, Y }", TypeKind.Enum)]
    [InlineData("delegate void A(int x);", TypeKind.Delegate)]
    public void EveryTypeKindIsRead(string text, TypeKind kind)
    {
        var type = Single(text);

        Assert.Equal(kind, type.Kind);
        Assert.Equal("A", type.Id);
        Assert.Equal("A", type.Name);
        Assert.Empty(Parse(text).Diagnostics);
    }

    [Theory]
    [InlineData("class A {}", Visibility.Internal)]
    [InlineData("public class A {}", Visibility.Public)]
    [InlineData("internal class A {}", Visibility.Internal)]
    [InlineData("file class A {}", Visibility.Internal)]
    public void TopLevelVisibilityDefaultsToInternal(string text, Visibility visibility)
    {
        Assert.Equal(visibility, Single(text).Visibility);
    }

    [Theory]
    [InlineData("", Visibility.Private)]
    [InlineData("public", Visibility.Public)]
    [InlineData("protected", Visibility.Protected)]
    [InlineData("protected internal", Visibility.ProtectedInternal)]
    [InlineData("internal protected", Visibility.ProtectedInternal)]
    [InlineData("private protected", Visibility.PrivateProtected)]
    public void NestedVisibilityDefaultsToPrivate(string modifiers, Visibility visibility)
    {
        var model = Parse($"class Outer {{ {modifiers} class Inner {{}} }}");

        Assert.Equal(visibility, model.FindType("Outer.Inner")!.Visibility);
    }

    [Fact]
    public void NestedTypeInInterfaceDefaultsToPublic()
    {
        var model = Parse("interface IShop { class Cart {} }");

        Assert.Equal(Visibility.Public, model.FindType("IShop.Cart")!.Visibility);
    }

    [Fact]
    public void NestedTypeInPartialTypeIsFound()
    {
        var model = Parse("partial class A {} partial class A { enum State { X } }");

        Assert.Equal(["A", "A.State"], model.Types.Select(t => t.Id));
    }

    [Fact]
    public void DelegateTypeParametersAndConstraintsAreRead()
    {
        var type = Single("delegate T Factory<T>(int id) where T : IEntity;");

        Assert.Equal("Factory`1", type.Id);
        Assert.Equal(["T"], type.TypeParameters);
        Assert.Equal("IEntity", Assert.Single(Assert.Single(type.Constraints).Types).Text);
    }

    [Fact]
    public void ConstraintsMergeAcrossParts()
    {
        var type = Single("partial class R<T> where T : IEntity {} partial class R<T> where T : IEntity, IAudited {}");

        var constraint = Assert.Single(type.Constraints);
        Assert.Equal(["IEntity", "IAudited"], constraint.Types.Select(t => t.Text));
    }

    [Fact]
    public void ModifiersAreRead()
    {
        var model = Parse("""
            public abstract class A {}
            public static class B {}
            public sealed class C {}
            public partial class D {}
            """);

        Assert.True(model.FindType("A")!.IsAbstract);
        Assert.True(model.FindType("B")!.IsStatic);
        Assert.True(model.FindType("C")!.IsSealed);
        Assert.True(model.FindType("D")!.IsPartial);
        Assert.False(model.FindType("A")!.IsStatic || model.FindType("A")!.IsSealed || model.FindType("A")!.IsPartial);
    }

    [Fact]
    public void IdsFollowSection3Point2()
    {
        var model = Parse("""
            class Global {}
            namespace Shop.Orders
            {
                public class Order { public enum OrderState { New } }
                public class Repository<T> where T : class {}
                namespace Inner { class Deep {} }
            }
            """);

        Assert.Equal(
            ["Global", "Shop.Orders.Order", "Shop.Orders.Order.OrderState", "Shop.Orders.Repository`1", "Shop.Orders.Inner.Deep"],
            model.Types.Select(t => t.Id));
        var state = model.FindType("Shop.Orders.Order.OrderState")!;
        Assert.Equal("Shop.Orders.Order", state.ContainingTypeId);
        Assert.Equal("Shop.Orders", state.Namespace);
        Assert.Equal("Shop.Orders.Inner", model.FindType("Shop.Orders.Inner.Deep")!.Namespace);
        Assert.Equal("", model.FindType("Global")!.Namespace);
        Assert.Null(model.FindType("Global")!.ContainingTypeId);
    }

    [Fact]
    public void FileScopedNamespaceAppliesToAllTypes()
    {
        var model = Parse("""
            namespace Shop;
            class A {}
            class Map<TKey, TValue> {}
            """);

        Assert.Equal(["Shop.A", "Shop.Map`2"], model.Types.Select(t => t.Id));
        Assert.Equal(["TKey", "TValue"], model.FindType("Shop.Map`2")!.TypeParameters);
    }

    [Fact]
    public void GenericArityDistinguishesTypes()
    {
        var model = Parse("class A {} class A<T> {} class A<T, U> {}");

        Assert.Equal(["A", "A`1", "A`2"], model.Types.Select(t => t.Id));
    }

    [Fact]
    public void ConstraintsKeepTypeConstraintsOnly()
    {
        var type = Single("class Repo<T, U> where T : class, IEntity, new() where U : struct {}");

        var constraint = Assert.Single(type.Constraints);
        Assert.Equal("T", constraint.TypeParameter);
        Assert.Equal(["IEntity"], constraint.Types.Select(t => t.Name));
    }

    [Fact]
    public void BaseTypesAreReadInOrder()
    {
        var type = Single("class Order : Entity<Guid>, IComparable<Order>, Shop.IAudited {}");

        Assert.Equal(["Entity<Guid>", "IComparable<Order>", "Shop.IAudited"], type.BaseTypes.Select(t => t.Text));
        Assert.Equal("Entity", type.BaseTypes[0].Name);
        Assert.Equal("Guid", Assert.Single(type.BaseTypes[0].Arguments).Name);
    }

    [Fact]
    public void EnumUnderlyingTypeIsNotABaseType()
    {
        Assert.Empty(Single("enum Flags : byte { A }").BaseTypes);
    }

    [Fact]
    public void PartialPartsMerge()
    {
        var model = Parse("""
            public partial class Order : IEntity {}
            class Other {}
            /// <summary>Second part.</summary>
            sealed partial class Order : IEntity, IComparable<Order> {}
            """);

        Assert.Equal(["Order", "Other"], model.Types.Select(t => t.Id));
        var order = model.FindType("Order")!;
        Assert.Equal(2, order.Parts.Count);
        Assert.True(order.Parts[0].SpanStart < order.Parts[1].SpanStart);
        Assert.Equal(["IEntity", "IComparable<Order>"], order.BaseTypes.Select(t => t.Text));
        Assert.Equal(Visibility.Public, order.Visibility);
        Assert.True(order.IsSealed);
        Assert.Equal("Second part.", order.Doc);
        Assert.Equal(0, order.Source.Start.Line);
    }

    [Fact]
    public void UsingsAreRead()
    {
        var model = Parse("""
            global using System;
            using static System.Math;
            using Json = System.Text.Json;
            namespace Shop { using Shop.Data; class A {} }
            """);

        Assert.Equal(
            [
                new UsingDirective("System", null, false, true, ""),
                new UsingDirective("System.Math", null, true, false, ""),
                new UsingDirective("System.Text.Json", "Json", false, false, ""),
                new UsingDirective("Shop.Data", null, false, false, "Shop"),
            ],
            model.Usings);
    }

    [Fact]
    public void DocSummaryIsPlainText()
    {
        var type = Single("""
            /// <summary>
            ///   An order of <see cref="Shop.Customer"/>,
            ///   never <see langword="null"/>; see <paramref name="x"/>.
            /// </summary>
            /// <remarks>Ignored.</remarks>
            class A {}
            """);

        Assert.Equal("An order of Customer, never null; see x.", type.Doc);
    }

    [Fact]
    public void NoDocGivesNull()
    {
        Assert.Null(Single("// plain comment\nclass A {}").Doc);
        Assert.Null(Single("/// <summary> </summary>\nclass A {}").Doc);
    }

    [Fact]
    public void SourceCoversAttributesButNotDocComments()
    {
        var type = Single("""
            /// <summary>Doc.</summary>
            [Position(10, 20)]
            class A
            {
            }
            """);

        Assert.Equal(new Range(new Position(1, 0), new Position(4, 1)), type.Source);
    }

    [Fact]
    public void SyntaxErrorsAreReportedWithRoslynCodes()
    {
        var model = Parse("class A {\n  int x\n}");

        var diagnostic = Assert.Single(model.Diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal("CS1002", diagnostic.Code);
        Assert.Equal("; expected", diagnostic.Message);
        Assert.Equal(new Range(new Position(1, 7), new Position(1, 7)), diagnostic.Range);
    }

    [Fact]
    public void SemanticProblemsAreNotReported()
    {
        var model = Parse("""
            [diagram: Version("0.1")]
            [diagram: Title("Shop")]
            class Order
            {
                [Draw<Customer>(10, 20)]
                public Customer Buyer { get; }
                public void Pay();
                public decimal Total();
                public Order(Guid id);
            }
            """);

        Assert.Empty(model.Diagnostics);
    }

    [Fact]
    public void CancellationIsHonoured()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => CsdParser.Parse("class A {}", source.Token));
    }

    [Fact]
    public void NullTextIsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => CsdParser.Parse(null!));
    }
}
