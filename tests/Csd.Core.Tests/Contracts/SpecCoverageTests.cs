using System.Text.RegularExpressions;
using Csd.Core.Contracts;

namespace Csd.Core.Tests.Contracts;

/// <summary>Every type of diagram-contract 3–9 exists in C# and in the generated TypeScript (phase 02 acceptance).</summary>
/// <remarks>The expected list is kept by hand from the spec and the module contract; update it when the spec adds a type.</remarks>
public partial class SpecCoverageTests
{
    /// <summary>The contract types by spec section, as named in docs/plan/02-module-contracts.md.</summary>
    private static readonly string[] Expected =
    [
        // 3.1
        "Point", "Rect", "Side", "Position", "Range", "TextEdit",
        // 4
        "DiagramModel", "CanvasSize", "Box", "BoxHeader", "TypeKind", "TypeParameter", "Compartment", "CompartmentKind", "MemberLine",
        "Edge", "EdgeKind", "Anchor", "EdgeLabel", "LabelRole", "TemplateBox", "TextAnchor", "Qualifier", "QualifierPart", "Note", "HiddenElement",
        "DiagramSettings", "MemberStyle", "DependencySourceKind", "TypeShape", "Access",
        "MemberSpec", "ParameterSpec", "MemberSpecKind", "MemberModifier", "PropertyAccessors",
        // 5.1
        "CanvasEdit", "MoveBoxEdit", "ResizeBoxEdit", "ResetSizeEdit", "SetCollapsedEdit", "SetColorEdit", "RerouteEdgeEdit",
        "ResetRouteEdit", "SetAnchorEdit", "ResetAnchorEdit", "MoveLabelEdit", "SetEdgeKindEdit", "AddNoteEdit", "MoveNoteEdit",
        "SetNoteTextEdit", "DeleteNoteEdit", "HideEdit", "ShowEdit", "BatchEdit", "AnchorEnd", "MemberEdgeKind",
        "SetTitleEdit", "SetMemberStyleEdit", "SetTemplateBoxesEdit", "SetDependenciesEdit", "SetScopeEdit", "RenameMemberEdit", "SetMultiplicityEdit", "SetQualifierEdit",
        "SetAccessEdit", "SetTypeKindEdit", "Multiplicity",
        "AddMemberEdit", "EditMemberEdit", "DeleteMemberEdit", "AddBaseTypeEdit",
        "AddTypeEdit", "DeleteTypeEdit", "RemoveBaseTypeEdit", "NewTypeShape", "RenameTypeEdit", "SetTypeParametersEdit", "TypeParameterChange",
        "ArrangeEdit",
        // 6.2, 6.3
        "InitializeParams", "InitializeResult", "RenderParams", "RenderResult", "EditParams", "EditSettings", "TypeLevelEdgeForm",
        "EditResult", "RenamedId", "ExportParams", "ExportFormat", "ExportResult", "Diagnostic", "DiagnosticSeverity",
        "SourceFile", "CreateParams", "CreateResult", "ConvertParams", "ConvertResult", "SkeletonParams", "SkeletonResult", "GeneratedFile",
        // 7
        "HostMessage", "ModelMessage", "EditRejectedMessage", "SelectMessage", "ThemeMessage", "RenamedMessage", "RejectReason", "ThemeKind",
        "CanvasMessage", "ReadyMessage", "MetricsChangedMessage", "EditMessage", "OpenAsCodeMessage", "ExportMessage", "PullInMessage",
        // 8, 9
        "TextMetrics", "ProtocolVersion", "FormatVersion", "ErrorCodes",
    ];

    [GeneratedRegex(@"^export (?:interface|type|const) (\w+)", RegexOptions.Multiline)]
    private static partial Regex ExportPattern();

    [Fact]
    public void EveryContractTypeExistsInCSharp()
    {
        var actual = typeof(ProtocolVersion).Assembly.GetExportedTypes()
            .Where(t => t.Namespace == typeof(ProtocolVersion).Namespace)
            .Select(t => t.Name);

        Assert.Equal(Expected.Order(StringComparer.Ordinal), actual.Except(["ContractJson"]).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void EveryContractTypeIsExportedFromTypeScript()
    {
        var generated = File.ReadAllText(Path.Combine(Fixtures.RepositoryRoot, "packages", "contract", "src", "generated.ts"));
        var exported = ExportPattern().Matches(generated).Select(m => m.Groups[1].Value);

        Assert.Equal(Expected.Order(StringComparer.Ordinal), exported.Order(StringComparer.Ordinal));
    }
}
