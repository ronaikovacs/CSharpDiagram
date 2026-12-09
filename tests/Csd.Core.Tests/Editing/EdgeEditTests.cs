using Csd.Core.Contracts;
using Csd.Core.Diagram;
using Csd.Core.Model;
using static Csd.Core.Tests.Editing.EditTestKit;

namespace Csd.Core.Tests.Editing;

public class EdgeEditTests
{
    private const string Head = "using Csd;\nusing System.Collections.Generic;\nnamespace S;\n";

    private static Edge EdgeOf(string text, string id) =>
        DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default).Model.Edges.Single(e => e.Id == id);

    // --- Anchors -------------------------------------------------------------------------------

    [Fact]
    public void SetAnchorOnAMemberEdge()
    {
        var text = Head + "[Position(0, 0)] class T { public L L { get; } } [Position(400, 0)] class L { }";

        Assert.Equal(Head + "[Position(0, 0)] class T { [From(Side.Bottom, 0.25)] public L L { get; } } [Position(400, 0)] class L { }",
            Apply(text, new SetAnchorEdit("association:S.T::L", AnchorEnd.From, Side.Bottom, 0.25)));
        Assert.Equal(Head + "[Position(0, 0)] class T { [To(Side.Left)] public L L { get; } } [Position(400, 0)] class L { }",
            Apply(text, new SetAnchorEdit("association:S.T::L", AnchorEnd.To, Side.Left, 0.5)));
    }

    [Fact]
    public void MovingFromToAnotherSideDropsTheDrawnRoute()
    {
        var text = Head + "[Position(0, 0)] class T { [From(Side.Right), Draw(40, 200)] public L L { get; } } [Position(400, 0)] class L { }";

        Assert.Equal(Head + "[Position(0, 0)] class T { [From(Side.Top)] public L L { get; } } [Position(400, 0)] class L { }",
            Apply(text, new SetAnchorEdit("association:S.T::L", AnchorEnd.From, Side.Top, 0.5)));
        Assert.Equal(Head + "[Position(0, 0)] class T { [From(Side.Right, 0.25), Draw(40, 200)] public L L { get; } } [Position(400, 0)] class L { }",
            Apply(text, new SetAnchorEdit("association:S.T::L", AnchorEnd.From, Side.Right, 0.25)));
        Assert.Equal(Head + "[Position(0, 0)] class T { [From(Side.Right), Draw(40, 200), To(Side.Bottom)] public L L { get; } } [Position(400, 0)] class L { }",
            Apply(text, new SetAnchorEdit("association:S.T::L", AnchorEnd.To, Side.Bottom, 0.5)));
    }

    [Fact]
    public void MovingATypeLevelFromToAnotherSideDropsOnlyItsOwnDraw()
    {
        var text = Head + "interface IA { }\ninterface IB { }\n[From<IA>(Side.Top), Draw<IA>(30), From<IB>(Side.Top), Draw<IB>(30)]\nclass T : IA, IB { }";

        Assert.Equal(Head + "interface IA { }\ninterface IB { }\n[From<IA>(Side.Left), From<IB>(Side.Top), Draw<IB>(30)]\nclass T : IA, IB { }",
            Apply(text, new SetAnchorEdit("realization:S.T->IA", AnchorEnd.From, Side.Left, 0.5)));
    }

    [Fact]
    public void SetAnchorReplacesInPlaceAndClamps()
    {
        var text = Head + "class T { [Composition, From(Side.Top)] public List<L> L { get; } } class L { }";

        Assert.Equal(Head + "class T { [Composition, From(Side.Right, 1)] public List<L> L { get; } } class L { }",
            Apply(text, new SetAnchorEdit("composition:S.T::L", AnchorEnd.From, Side.Right, 1.7)));
    }

    [Fact]
    public void SetAnchorOnANestingEdgeWritesOnTheNestedType()
    {
        var text = Head + "class O { class N { } }";

        Assert.Equal(Head + "class O { [From(Side.Bottom)]\nclass N { } }".Replace("[From(Side.Bottom)]\n", "[From(Side.Bottom)] ", StringComparison.Ordinal),
            Apply(text, new SetAnchorEdit("nesting:S.O.N", AnchorEnd.From, Side.Bottom, 0.5)));
    }

    [Fact]
    public void TypeLevelAnchorsUseTheGenericOrStringForm()
    {
        var text = Head + "interface IBase { }\nclass T : IBase { }";

        Assert.Equal(Head + "interface IBase { }\n[From<IBase>(Side.Top)]\nclass T : IBase { }",
            Apply(text, new SetAnchorEdit("realization:S.T->IBase", AnchorEnd.From, Side.Top, 0.5)));
        Assert.Equal(Head + "interface IBase { }\n[From(\"IBase\", Side.Top)]\nclass T : IBase { }",
            Apply(text, new SetAnchorEdit("realization:S.T->IBase", AnchorEnd.From, Side.Top, 0.5), Settings with { TypeLevelEdgeForm = TypeLevelEdgeForm.String }));
    }

    [Fact]
    public void TypeLevelAnchorReplacesTheMatchingTargetOnly()
    {
        var text = Head + "interface IA { }\ninterface IB { }\n[From<IA>(Side.Top), From<IB>(Side.Left)]\nclass T : IA, IB { }";

        Assert.Equal(Head + "interface IA { }\ninterface IB { }\n[From<IA>(Side.Top), From<IB>(Side.Bottom)]\nclass T : IA, IB { }",
            Apply(text, new SetAnchorEdit("realization:S.T->IB", AnchorEnd.From, Side.Bottom, 0.5)));
    }

    [Fact]
    public void ChangingTheFormRewritesTheName()
    {
        var text = Head + "interface IA { }\n[From(\"IA\", Side.Top)]\nclass T : IA { }";

        Assert.Equal(Head + "interface IA { }\n[From<IA>(Side.Left)]\nclass T : IA { }",
            Apply(text, new SetAnchorEdit("realization:S.T->IA", AnchorEnd.From, Side.Left, 0.5)));
    }

    [Fact]
    public void ResetAnchorRemovesFromTogetherWithDraw()
    {
        var text = Head + "class T { [From(Side.Right), Draw(40), To(Side.Left)] public L L { get; } } class L { }";

        Assert.Equal(Head + "class T { [To(Side.Left)] public L L { get; } } class L { }", Apply(text, new ResetAnchorEdit("association:S.T::L", AnchorEnd.From)));
        Assert.Equal(Head + "class T { [From(Side.Right), Draw(40)] public L L { get; } } class L { }", Apply(text, new ResetAnchorEdit("association:S.T::L", AnchorEnd.To)));
    }

    [Fact]
    public void ResetRouteRemovesOnlyDraw()
    {
        var text = Head + "interface IA { }\n[From<IA>(Side.Top), Draw<IA>(20)]\nclass T : IA { }";

        Assert.Equal(Head + "interface IA { }\n[From<IA>(Side.Top)]\nclass T : IA { }", Apply(text, new ResetRouteEdit("realization:S.T->IA")));
    }

    // --- Labels and kinds ----------------------------------------------------------------------

    [Fact]
    public void MoveLabelWritesTheOffsetFromTheMidpoint()
    {
        var text = Head + "[Position(0, 0)] class T { [From(Side.Right), To(Side.Left)] public L L { get; } } [Position(400, 0)] class L { }";
        var edge = EdgeOf(text, "association:S.T::L");
        var mid = new Point((edge.Points[0].X + edge.Points[^1].X) / 2, edge.Points[0].Y);

        var result = Apply(text, new MoveLabelEdit("association:S.T::L", mid.X - 20, mid.Y - 12));

        Assert.Contains("Label(-20, -12)", result, StringComparison.Ordinal);
        var moved = EdgeOf(result, "association:S.T::L").Labels.Single(l => l.Role == LabelRole.RoleName);
        Assert.Equal((true, mid.X - 20, mid.Y - 12), (moved.Moved, moved.Position.X, moved.Position.Y));
    }

    [Fact]
    public void MoveLabelInFormat01KeepsTheText()
    {
        var text = "using Csd;\n[diagram: Version(\"0.1\")]\nnamespace S;\n[Position(0, 0)] class T { [From(Side.Right), To(Side.Left)] public L L { get; } } [Position(400, 0)] class L { }";
        var edge = EdgeOf(text, "association:S.T::L");
        var mid = new Point((edge.Points[0].X + edge.Points[^1].X) / 2, edge.Points[0].Y);

        Assert.Contains("Label(\"+ L\", -20, -12)", Apply(text, new MoveLabelEdit("association:S.T::L", mid.X - 20, mid.Y - 12)), StringComparison.Ordinal);
    }

    [Fact]
    public void MoveLabelOnAGeneralizationIsInvalid()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Head + "class B { } class T : B { }", new MoveLabelEdit("generalization:S.T->B", 1, 1)).Code);
    }

    [Theory]
    [InlineData("[Composition(\"1..*\")] public List<L> L { get; }", MemberEdgeKind.Aggregation, "[Aggregation(\"1..*\")] public List<L> L { get; }")]
    [InlineData("public L L { get; }", MemberEdgeKind.Composition, "[Composition] public L L { get; }")]
    [InlineData("[Aggregation, From(Side.Top)] public L L { get; }", MemberEdgeKind.Association, "[From(Side.Top)] public L L { get; }")]
    [InlineData("public L L { get; }", MemberEdgeKind.None, "[NoEdge] public L L { get; }")]
    [InlineData("[Composition(\"1..*\", \"1\")] public L L { get; }", MemberEdgeKind.None, "[NoEdge] public L L { get; }")]
    [InlineData("[Composition(\"1..*\", \"1\")] public L L { get; }", MemberEdgeKind.Association, "public L L { get; }")]
    public void SetEdgeKind(string member, MemberEdgeKind kind, string expected)
    {
        var text = $"{Head}class T {{ {member} }} class L {{ }}";
        var id = DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default).Model.Edges.Single().Id;

        Assert.Equal($"{Head}class T {{ {expected} }} class L {{ }}", Apply(text, new SetEdgeKindEdit(id, kind)));
    }

    [Fact]
    public void InFormat01AssociationKeepsTheMultiplicities()
    {
        var text = "using Csd;\n[diagram: Version(\"0.1\")]\nnamespace S;\nclass T { [Composition(\"1..*\", \"1\")] public L L { get; } } class L { }";

        Assert.Contains("[Association(\"1..*\", \"1\")] public L L", Apply(text, new SetEdgeKindEdit("composition:S.T::L", MemberEdgeKind.Association)), StringComparison.Ordinal);
    }

    [Fact]
    public void ANoEdgeMemberWithAnOlderKindKeepsOneKind()
    {
        var text = $"{Head}class T {{ [Composition, NoEdge] public L L {{ get; }} }} class L {{ }}";

        Assert.Equal($"{Head}class T {{ [Aggregation] public L L {{ get; }} }} class L {{ }}", Apply(text, new SetEdgeKindEdit("S.T::L", MemberEdgeKind.Aggregation)));
        Assert.Equal($"{Head}class T {{ public L L {{ get; }} }} class L {{ }}", Apply(text, new SetEdgeKindEdit("S.T::L", MemberEdgeKind.Association)));
    }

    [Theory]
    [InlineData(MemberEdgeKind.Association, "public L L { get; }")]
    [InlineData(MemberEdgeKind.Composition, "[Composition] public L L { get; }")]
    [InlineData(MemberEdgeKind.None, "[NoEdge] public L L { get; }")]
    public void ANoEdgeMemberBecomesAnEdgeAgain(MemberEdgeKind kind, string expected)
    {
        var text = $"{Head}class T {{ [NoEdge] public L L {{ get; }} }} class L {{ }}";

        Assert.Equal($"{Head}class T {{ {expected} }} class L {{ }}", Apply(text, new SetEdgeKindEdit("S.T::L", kind)));
    }

    [Fact]
    public void OnlyNoEdgeMembersThatWouldBeEdgesAreFlagged()
    {
        var text = $"{Head}class T {{ [NoEdge] public L L {{ get; }} [NoEdge] public int N {{ get; }} public string S {{ get; }} }} class L {{ }}";
        var lines = DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default).Model.Boxes.Single(b => b.Id == "S.T").Compartments.SelectMany(c => c.Lines).ToDictionary(l => l.Id, l => l.NoEdge);

        Assert.Equal(true, lines["S.T::L"]);
        Assert.Null(lines["S.T::N"]);
        Assert.Null(lines["S.T::S"]);
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(text, new SetEdgeKindEdit("S.T::N", MemberEdgeKind.Association)).Code);
    }

    [Fact]
    public void QualifiedKindsKeepTheirQualifier()
    {
        const string text = "namespace S;\nclass T { [Csd.Composition] public L L { get; } } class L { }";

        Assert.Equal("namespace S;\nclass T { [Csd.Aggregation] public L L { get; } } class L { }", Apply(text, new SetEdgeKindEdit("composition:S.T::L", MemberEdgeKind.Aggregation)));
    }

    [Fact]
    public void GenericTargetsWithDifferentArgumentsAreDifferentEdges()
    {
        var text = Head + "interface IRepo<T> { } class Order { } class Customer { }\n[From<IRepo<Customer>>(Side.Top)]\nclass R : IRepo<Order>, IRepo<Customer> { }";
        var id = DiagramBuilder.Build(CsdParser.Parse(text), TextMetrics.Default).Model.Edges.Single(e => e.Id.Contains("Order", StringComparison.Ordinal)).Id;

        var result = Apply(text, new SetAnchorEdit(id, AnchorEnd.From, Side.Left, 0.5));

        Assert.Contains("From<IRepo<Customer>>(Side.Top)", result, StringComparison.Ordinal);
        Assert.Contains("From<IRepo<Order>>(Side.Left)", result, StringComparison.Ordinal);
        Assert.Contains("From<IRepo<Customer>>(Side.Top)", Apply(text, new ResetAnchorEdit(id, AnchorEnd.From)), StringComparison.Ordinal);
    }

    [Fact]
    public void SetEdgeKindOnATypeLevelEdgeIsInvalid()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Head + "class B { } class T : B { }", new SetEdgeKindEdit("generalization:S.T->B", MemberEdgeKind.Composition)).Code);
    }

    [Fact]
    public void UnknownEdgeIsInvalid()
    {
        Assert.Equal(ErrorCodes.InvalidEdit, Fail(Head + "class T { }", new ResetRouteEdit("association:S.T::X")).Code);
    }
}
