using System.Text.Json;
using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;

namespace Csd.Core.Tests.Diagram;

public class EdgeDerivationTests
{
    private static DiagramResult Build(string body) =>
        DiagramBuilder.Build(CsdParser.Parse("using Csd;\nnamespace S;\n" + body), TextMetrics.Default);

    private static IReadOnlyList<Edge> Edges(string body) => Build(body).Model.Edges;

    private static Edge Single(string body) => Assert.Single(Edges(body));

    // --- 5.1 table -------------------------------------------------------------------------

    [Fact]
    public void Generalization()
    {
        var edge = Single("class A : B {} class B {}");

        Assert.Equal(("generalization:S.A->B", EdgeKind.Generalization, "S.A", "S.B"), (edge.Id, edge.Kind, edge.Source, edge.Target));
    }

    [Fact]
    public void Realization()
    {
        Assert.Equal("realization:S.A->IFoo", Single("class A : IFoo {} interface IFoo {}").Id);
        Assert.Equal(EdgeKind.Realization, Single("struct A : IFoo {} interface IFoo {}").Kind);
    }

    [Fact]
    public void InterfaceExtendingInterfaceIsGeneralization()
    {
        Assert.Equal(EdgeKind.Generalization, Single("interface IA : IB {} interface IB {}").Kind);
    }

    [Fact]
    public void GenericBaseKeepsWrittenTarget()
    {
        Assert.Equal("realization:S.Repo->IRepository<Order>", Edges("class Repo : IRepository<Order> {} interface IRepository<T> {} class Order {}")[0].Id);
    }

    [Fact]
    public void UndeclaredBaseGivesNoEdge()
    {
        Assert.Empty(Edges("class A : Exception, IDisposable {}"));
    }

    [Fact]
    public void Nesting()
    {
        var edge = Single("class Order { enum State { A } }");

        Assert.Equal(("nesting:S.Order.State", EdgeKind.Nesting, "S.Order", "S.Order.State"), (edge.Id, edge.Kind, edge.Source, edge.Target));
    }

    [Theory]
    [InlineData("Line", null, null)] // D-186: a derived 1 is not drawn
    [InlineData("Line?", "0..1", null)]
    [InlineData("Line[]", "*", null)]
    [InlineData("IEnumerable<Line>", "*", null)]
    [InlineData("List<Line?>", "*", null)]
    [InlineData("System.Collections.Generic.IReadOnlyList<Line>", "*", null)]
    [InlineData("HashSet<Line>", "*", null)]
    [InlineData("Dictionary<string, Line>", "0..1", "key : string")]
    [InlineData("IReadOnlyDictionary<Guid, List<Line>>", "*", "key : Guid")]
    [InlineData("SortedList<int, Line>", "0..1", "key : int")]
    [InlineData("ImmutableDictionary<int, Line>", "0..1", "key : int")]
    [InlineData("FrozenDictionary<string, Line>", "0..1", "key : string")]
    [InlineData("ILookup<string, Line>", "*", "key : string")]
    [InlineData("System.Linq.ILookup<string, Line>", "*", "key : string")]
    [InlineData("Dictionary<(string idA, int idB), Line>", "0..1", "idA : string|idB : int")]
    [InlineData("Dictionary<(string, int), List<Line>>", "*", "Item1 : string|Item2 : int")]
    [InlineData("ILookup<(string idA, int, List<int> ids), Line>", "*", "idA : string|Item2 : int|ids : List<int>")]
    public void Associations(string type, string? multiplicity, string? qualifier)
    {
        var result = Build($"class Order {{ public {type} Lines {{ get; }} }} class Line {{}}");

        var (edge, origin) = (Assert.Single(result.Model.Edges), Assert.Single(result.Origins));
        Assert.Equal(("association:S.Order::Lines", EdgeKind.Association, "S.Order", "S.Line", "S.Order::Lines"), (edge.Id, edge.Kind, edge.Source, edge.Target, edge.Member));
        Assert.Equal(new EdgeOrigin(edge.Id, "S.Order::Lines", null), origin);
        var model = CsdParser.Parse($"namespace S; class Order {{ public {type} Lines {{ get; }} }} class Line {{}}");
        var derived = Assert.Single(new Csd.Core.Diagram.Internal.EdgeDeriver(model, new Csd.Core.Model.TypeResolver(model), new Csd.Core.Diagram.Internal.VisibilityResolver(model, []), []).Derive());
        Assert.Equal((multiplicity, qualifier, "- Lines".Replace("-", "+", StringComparison.Ordinal)), (derived.Multiplicity, derived.Qualifiers.Count == 0 ? null : string.Join("|", derived.QualifierLines), derived.RoleName));
    }

    [Fact]
    public void FieldsAreAssociationsToo()
    {
        Assert.Equal("association:S.Order::_line", Single("class Order { private Line _line; } class Line {}").Id);
    }

    [Fact]
    public void EventsMethodsAndUndeclaredTypesAreNoAssociations()
    {
        Assert.Empty(Edges("class Order { public event Handler Changed; public Line Get(); public Guid Id { get; } } class Line {} delegate void Handler();"));
    }

    [Fact]
    public void DictionaryKeyCreatesNoEdge()
    {
        Assert.Equal("S.Line", Single("class Order { Dictionary<Key, Line> Lines; } class Line {} class Key {}").Target);
    }

    // --- 5.2 overrides ---------------------------------------------------------------------

    [Theory]
    [InlineData("[Aggregation]", "aggregation", EdgeKind.Aggregation)]
    [InlineData("[Composition(\"1..*\")]", "composition", EdgeKind.Composition)]
    [InlineData("[Association(ownerMultiplicity: \"1\")]", "association", EdgeKind.Association)]
    public void EdgeKindAttributes(string attribute, string prefix, EdgeKind kind)
    {
        var edge = Single($"class Order {{ {attribute} public List<Line> Lines {{ get; }} }} class Line {{}}");

        Assert.Equal(($"{prefix}:S.Order::Lines", kind), (edge.Id, edge.Kind));
    }

    [Fact]
    public void NoEdgeSuppressesTheEdge()
    {
        Assert.Empty(Edges("class Order { [NoEdge] public Line Line { get; } } class Line {}"));
    }

    [Fact]
    public void LastEdgeKindWins()
    {
        Assert.Equal(EdgeKind.Aggregation, Single("class Order { [Composition, Aggregation] Line a; } class Line {}").Kind);
    }

    // --- 5.4 nesting ------------------------------------------------------------------------

    [Fact]
    public void NestingWithDeepChainsIgnoresNoEdgeWithAWarning()
    {
        var result = Build("class A { class B { class C {} } [NoEdge] class D {} }");
        var edges = result.Model.Edges;

        Assert.Equal(["nesting:S.A.B", "nesting:S.A.B.C", "nesting:S.A.D"], edges.Select(e => e.Id));
        Assert.Equal("S.A.B", edges[1].Source);
        Assert.Equal("CSD0105", Assert.Single(result.Diagnostics).Code);
    }

    [Fact]
    public void GeneralizationAndRealizationHideOnlyWithAnEndType()
    {
        Assert.Equal(["generalization:S.A->B", "realization:S.A->I"], Edges("class A : B, I { } class B { } interface I { }").Select(e => e.Id).Order());
        Assert.Equal(["realization:S.A->I"], Edges("class A : B, I { } [Hide] class B { } interface I { }").Select(e => e.Id));
        Assert.Empty(Edges("[Hide] class A : B, I { } class B { } interface I { }"));
    }

    [Fact]
    public void NestingKeepsOtherEdgesButSuppressesDependencies()
    {
        var edges = Edges("[ShowDependencies] class Order { public State State { get; } public void Set(State s); enum State { A } }");

        Assert.Equal(["association:S.Order::State", "nesting:S.Order.State"], edges.Select(e => e.Id).Order());
    }

    [Fact]
    public void ShownNestedTypeInHiddenContainerHasNoNestingEdge()
    {
        Assert.Empty(Edges("[Hide] class Order { [Show] enum State { A } }"));
    }

    // --- Visibility -------------------------------------------------------------------------

    [Fact]
    public void HiddenEndsGiveNoEdge()
    {
        Assert.Empty(Edges("class A : B { C c; [Hide] D d; } [Hide] class B {} [Hide] class C {} class D {}"));
    }

    // --- 5.3 dependencies -------------------------------------------------------------------

    [Fact]
    public void DependenciesAreHiddenByDefault()
    {
        Assert.Empty(Edges("class Order { void Add(Product p); } class Product {}"));
    }

    [Fact]
    public void SpecExample()
    {
        var text = """
            using Csd;

            [diagram: ShowDependencies(DependencySource.ConstructorParameter | DependencySource.EventType)]

            namespace S;

            [ShowDependencies(DependencySource.Parameter)]
            [From<Product>(Side.Bottom), Draw<Product>(60)]
            public class Order
            {
                public Order(IClock clock);
                public void AddLine(Product product, int qty);
                public Invoice CreateInvoice();

                [HideDependencies]
                public void Merge(Cart cart, [ShowDependencies] Discount discount);
            }
            class IClock {} class Product {} class Invoice {} class Cart {} class Discount {}
            """;
        var result = DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default);

        var edges = result.Model.Edges;
        Assert.Equal(["dependency:S.Order->Discount", "dependency:S.Order->IClock", "dependency:S.Order->Product"], edges.Select(e => e.Id).Order(StringComparer.Ordinal));
        var product = edges.Single(e => e.Target == "S.Product");
        Assert.Equal((Side.Bottom, true), (product.From.Side, product.From.Fixed));
        Assert.Equal([60], product.Route!);
        Assert.Empty(result.Diagnostics);
    }

    [Theory]
    [InlineData("DependencySource.ReturnType", "Task<Invoice> Bill();", "dependency:S.Order->Invoice")]
    [InlineData("DependencySource.GenericConstraint", "void M<T>() where T : IEntity;", "dependency:S.Order->IEntity")]
    [InlineData("DependencySource.EventType", "event Handler<Placed> Done;", "dependency:S.Order->Placed")]
    [InlineData("DependencySource.Parameter", "int this[Key k] { get; }", "dependency:S.Order->Key")]
    [InlineData("DependencySource.ReturnType", "Key this[int k] { get; }", "dependency:S.Order->Key")]
    public void SourcesAndUnwrapping(string source, string member, string id)
    {
        var edge = Single($"[ShowDependencies({source})] class Order {{ {member} }} class Invoice {{}} interface IEntity {{}} class Placed {{}} class Key {{}}");

        Assert.Equal((id, EdgeKind.Dependency), (edge.Id, edge.Kind));
    }

    [Fact]
    public void BaseTypeArgumentAndTypeConstraint()
    {
        var edges = Edges("[ShowDependencies(DependencySource.BaseTypeArgument | DependencySource.GenericConstraint)] class Repo<T> : IRepository<Order> where T : IEntity {} interface IRepository<T> {} class Order {} interface IEntity {}");

        Assert.Equal(["dependency:S.Repo`1->IEntity", "dependency:S.Repo`1->Order", "realization:S.Repo`1->IRepository<Order>"], edges.Select(e => e.Id).Order());
    }

    [Fact]
    public void OneDependencyPerPairAndNoneWhereAnotherEdgeIsDrawnOrToSelf()
    {
        var edges = Edges("[ShowDependencies] class Order : Base { Line line; void A(Line l); void B(Product p); Product C(); Order D(Base b); } class Line {} class Product {} class Base {}");

        Assert.Equal(["association:S.Order::line", "dependency:S.Order->Product", "generalization:S.Order->Base"], edges.Select(e => e.Id).Order());
    }

    [Fact]
    public void NearestSettingWinsPerSource()
    {
        var edges = Edges("""
            [ShowDependencies(DependencySource.Parameter | DependencySource.ReturnType)]
            class Order
            {
                [HideDependencies(DependencySource.ReturnType)]
                Invoice Bill(Cart cart);
                void Pay([HideDependencies] Card card);
            }
            class Invoice {} class Cart {} class Card {}
            """);

        Assert.Equal(["dependency:S.Order->Cart"], edges.Select(e => e.Id));
    }

    [Fact]
    public void ContainingTypeSettingAppliesToNestedTypes()
    {
        var edges = Edges("[ShowDependencies] class Outer { class Inner { void M(Line l); } } class Line {}");

        Assert.Equal(["dependency:S.Outer.Inner->Line", "nesting:S.Outer.Inner"], edges.Select(e => e.Id).Order());
    }

    [Fact]
    public void HiddenMembersDoNotCount()
    {
        Assert.Empty(Edges("[ShowDependencies] class Order { [Hide] void M(Line l); } class Line {}"));
    }

    [Fact]
    public void DelegateSignatureCountsAsMethod()
    {
        Assert.Equal("dependency:S.Handler->Order", Single("[ShowDependencies] delegate Order Handler(int id); class Order {}").Id);
    }

    // --- Route attributes and diagnostics -------------------------------------------------------

    [Fact]
    public void MemberRouteAttributesApply()
    {
        var edge = Single("class Order { [Composition, From(Side.Right), To(Side.Left, 0.3), Draw(40, -60, 30)] List<Line> Lines; } class Line {}");

        Assert.Equal((Side.Right, true, Side.Left, 0.3, true), (edge.From.Side, edge.From.Fixed, edge.To.Side, edge.To.Position, edge.To.Fixed));
        Assert.Equal([40, -60, 30], edge.Route!);
    }

    [Fact]
    public void TypeLevelRouteFormsMatchStructurally()
    {
        var text = """
            using Csd;
            using D = S.Data;
            using S.Data;
            namespace S
            {
                [From(nameof(Base), Side.Top), Draw(nameof(Base), 40)]
                [From<D.IRepository<Order>>(Side.Bottom), Draw("IRepository<Order>", 30, 80)]
                class Repo : Base, S.Data.IRepository<Order> {}
                class Base {} class Order {}
            }
            namespace S.Data { interface IRepository<T> {} }
            """;
        var result = DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default);

        Assert.Empty(result.Diagnostics);
        Assert.Equal([40], result.Model.Edges.Single(e => e.Target == "S.Base").Route!);
        var repository = result.Model.Edges.Single(e => e.Target == "S.Data.IRepository`1");
        Assert.Equal(Side.Bottom, repository.From.Side);
        Assert.Equal([30, 80], repository.Route!);
    }

    [Fact]
    public void GenericTargetsWithDifferentArgumentsAreDistinct()
    {
        var edges = Edges("[From<IRepository<Order>>(Side.Left), From<IRepository<Line>>(Side.Right)] class Repo : IRepository<Order>, IRepository<Line> {} interface IRepository<T> {} class Order {} class Line {}");

        Assert.Equal([Side.Left, Side.Right], edges.Select(e => e.From.Side));
    }

    [Fact]
    public void UnknownTypeLevelTargetWarns()
    {
        var result = Build("[From<IOther>(Side.Top)] class A : IFoo {} interface IFoo {} interface IOther {}");

        Assert.Equal("CSD0102", Assert.Single(result.Diagnostics).Code);
    }

    [Fact]
    public void HiddenDependencyTargetIsKnown()
    {
        var result = Build("[From<Line>(Side.Top), Draw<Line>(20)] class A { void M(Line l); } class Line {}");

        Assert.Empty(result.Diagnostics);
        Assert.Empty(result.Model.Edges);
    }

    [Theory]
    [InlineData("[Hide, From<Line>(Side.Top), Draw<Line>(20)] class A { void M(Line l); } class Line {}")]
    [InlineData("[From<Line>(Side.Top), Draw<Line>(20)] class A { [Hide] void M(Line l); } class Line {}")]
    public void RoutesForHiddenDependenciesAreKept(string body)
    {
        Assert.Empty(Build(body).Diagnostics);
    }

    [Fact]
    public void UndeclaredDependencyTargetIsUnknown()
    {
        Assert.Equal("CSD0102", Assert.Single(Build("[From<Guid>(Side.Top)] class A { void M(Guid g); }").Diagnostics).Code);
    }

    [Fact]
    public void DependencyRouteMatchesAnyReferenceToTheTarget()
    {
        var edge = Single("[ShowDependencies, From<IRepository<Customer>>(Side.Left), Draw<IRepository<Customer>>(20)] class A { void M(IRepository<Order> o); void N(IRepository<Customer> c); } interface IRepository<T> {}");

        Assert.Equal((Side.Left, true), (edge.From.Side, edge.From.Fixed));
        Assert.Equal([20], edge.Route!);
    }

    [Fact]
    public void UnresolvedOuterNameStillMatchesResolvedArguments()
    {
        var result = Build("[From<Task<Order>>(Side.Top)] class A : Task<S.Order> {} class Order {}");

        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void DuplicateTypeLevelTargetWarnsAndLastWins()
    {
        var result = Build("[From<IFoo>(Side.Top), Draw<IFoo>(20), Draw(\"IFoo\", 30)] class A : IFoo {} interface IFoo {}");

        Assert.Equal("CSD0103", Assert.Single(result.Diagnostics).Code);
        Assert.Equal([30], Assert.Single(result.Model.Edges).Route!);
    }

    [Theory]
    [InlineData("class Order { [NoEdge, From(Side.Top)] Line a; } class Line {}")]
    [InlineData("class Order { [Label(\"x\", 1, 2)] Guid a; }")]
    [InlineData("class Order { [Draw(20), From(Side.Top)] Line a; } [Hide] class Line {}")]
    public void RouteAttributesWithoutEdgeWarn(string body)
    {
        Assert.All(Build(body).Diagnostics, d => Assert.Equal("CSD0101", d.Code));
        Assert.NotEmpty(Build(body).Diagnostics);
    }

    [Fact]
    public void DrawWithoutFromIsIgnored()
    {
        var result = Build("class Order { [Draw(40)] Line a; } class Line {}");

        Assert.Equal("CSD0100", Assert.Single(result.Diagnostics).Code);
        Assert.Null(Assert.Single(result.Model.Edges).Route);
    }

    [Fact]
    public void OriginsFollowEdges()
    {
        var result = Build("class A : IFoo { class N {} Line l; } interface IFoo {} class Line {}");

        Assert.Equal(result.Model.Edges.Select(e => e.Id), result.Origins.Select(o => o.EdgeId));
        Assert.Equal(["S.A", "S.A.N", "S.A::l"], result.Origins.Select(o => o.OwnerId).Order(StringComparer.Ordinal));
        Assert.Equal("IFoo", result.Origins.Single(o => o.OwnerId == "S.A").Target!.Text);
    }

    // --- Qualifiers (T-0160) ----------------------------------------------------------------

    [Theory]
    [InlineData("[Qualifier(\"sku\")] Dictionary<string, Line> a;", "sku : string", null)]
    [InlineData("[Csd.Qualifier(\"sku\")] ILookup<string, Line> a;", "sku : string", null)]
    [InlineData("[Qualifier(\"idA\", \"idB\")] Dictionary<(string, int), Line> a;", "idA : string|idB : int", null)]
    [InlineData("[Qualifier(\"idA\", \"idB\")] Dictionary<(string idA, int), Line> a;", "idA : string|idB : int", null)]
    [InlineData("[Qualifier(\"x\", \"idB\")] Dictionary<(string idA, int), Line> a;", "idA : string|idB : int", "CSD0107")]
    [InlineData("[Qualifier(\"idB\", \"idB2\", \"c\")] Dictionary<(string, int idB2, int idB), Line> a;", "Item1 : string|idB2 : int|idB : int", "CSD0107,CSD0107")]
    [InlineData("[Qualifier(\"idA\")] Dictionary<(string, int), Line> a;", "Item1 : string|Item2 : int", "CSD0107")]
    [InlineData("[Qualifier(\"a\", \"b\")] Dictionary<string, Line> a;", "key : string", "CSD0107")]
    [InlineData("[Qualifier(\"sku\")] List<Line> a;", null, "CSD0106")]
    [InlineData("[Qualifier(\"\")] Dictionary<string, Line> a;", "key : string", "CSD0006")]
    [InlineData("[Qualifier(\"a b\")] Dictionary<string, Line> a;", "key : string", "CSD0006")]
    [InlineData("[Qualifier(\"a\", \"a\")] Dictionary<(int, int), Line> a;", "Item1 : int|Item2 : int", "CSD0006")]
    [InlineData("[Qualifier] Dictionary<string, Line> a;", "key : string", "CSD0006")]
    public void QualifierNames(string member, string? lines, string? code)
    {
        var model = CsdParser.Parse($"using Csd;\nnamespace S;\nclass Order {{ {member} }} class Line {{}}");
        var result = DiagramBuilder.Build(model, TextMetrics.Default);

        var qualifier = Assert.Single(result.Model.Edges).Qualifier;
        Assert.Equal(lines, qualifier is null ? null : string.Join("|", qualifier.Lines));
        Assert.Equal(code ?? "", string.Join(",", model.Diagnostics.Concat(result.Diagnostics).Select(d => d.Code)));
    }

    [Fact]
    public void QualifierPartsSayWhichNamesAreWritten()
    {
        var result = Build("class Order { [Qualifier(\"sku\")] Dictionary<string, Line> a; Dictionary<(string idA, int), Line> b; Dictionary<int, Line> c; } class Line {}");

        Assert.Equal(
            [new QualifierPart("string", "sku"), new QualifierPart("string", "idA"), new QualifierPart("int"), new QualifierPart("int")],
            result.Model.Edges.SelectMany(e => e.Qualifier!.Parts));
    }

    [Fact]
    public void AQualifierWithoutAnEdgeIsNoProblem()
    {
        var result = Build("class Order { [Qualifier(\"sku\")] Dictionary<string, Guid> a; }");

        Assert.Empty(result.Model.Edges);
        Assert.Empty(result.Diagnostics);
    }

    // --- Fixture --------------------------------------------------------------------------

    [Fact]
    public void AbstractFactoryEdgesMatchTheFixture()
    {
        var result = DiagramBuilder.Build(CsdParser.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.csd"))), TextMetrics.Default);
        using var json = JsonDocument.Parse(File.ReadAllText(Fixtures.PathOf("AbstractFactory.model.json")));

        var expected = json.RootElement.GetProperty("model").GetProperty("edges").EnumerateArray()
            .Select(e => $"{e.GetProperty("id").GetString()} {e.GetProperty("kind").GetString()} {e.GetProperty("source").GetString()} {e.GetProperty("target").GetString()}")
            .Order();
        var actual = result.Model.Edges
            .Select(e => $"{e.Id} {JsonNamingPolicy.CamelCase.ConvertName(e.Kind.ToString())} {e.Source} {e.Target}")
            .Order();
        Assert.Equal(expected, actual);
        Assert.Empty(result.Diagnostics);
    }
}
