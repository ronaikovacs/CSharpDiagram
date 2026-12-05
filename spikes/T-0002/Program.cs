using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using T0002;

var opts = new CSharpParseOptions(LanguageVersion.Latest);
var example = File.ReadAllText(args.Length > 0 ? args[0] : "../../examples/AbstractFactory/AbstractFactory.csd");
var failures = 0;

SyntaxNode Parse(string s) => CSharpSyntaxTree.ParseText(s, opts).GetRoot();
MemberDeclarationSyntax Decl(SyntaxNode root, string name) =>
    root.DescendantNodes().OfType<MemberDeclarationSyntax>().First(m => m switch
    {
        BaseTypeDeclarationSyntax t => t.Identifier.Text == name,
        FieldDeclarationSyntax f => f.Declaration.Variables.Any(v => v.Identifier.Text == name),
        MethodDeclarationSyntax md => md.Identifier.Text == name,
        _ => false,
    });

void Check(string title, string source, Func<SyntaxNode, IEnumerable<TextChange>> edit, string? expectedChangedLines = null)
{
    var root = Parse(source);
    var changes = edit(root).ToList();
    var result = SourceText.From(source).WithChanges(changes).ToString();
    var errors = CSharpSyntaxTree.ParseText(result, opts).GetDiagnostics().Count(d => d.Severity == DiagnosticSeverity.Error);
    var (oldLines, newLines) = DiffLines(source, result);
    var ok = errors == 0 && (expectedChangedLines is null || string.Join("\n", newLines) == expectedChangedLines);
    if (!ok) failures++;
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {title}  ({changes.Count} change(s), {changes.Sum(c => c.Span.Length)} chars replaced, syntax errors: {errors})");
    foreach (var l in oldLines) Console.WriteLine("    - " + Show(l));
    foreach (var l in newLines) Console.WriteLine("    + " + Show(l));
    if (!ok && expectedChangedLines is not null) Console.WriteLine("    expected + " + Show(expectedChangedLines));
}

static string Show(string l) => l.Replace("\r", "\\r");

static (List<string> Old, List<string> New) DiffLines(string a, string b)
{
    var x = a.Split('\n'); var y = b.Split('\n');
    int p = 0; while (p < x.Length && p < y.Length && x[p] == y[p]) p++;
    int s = 0; while (s < x.Length - p && s < y.Length - p && x[^(s + 1)] == y[^(s + 1)]) s++;
    return (x[p..(x.Length - s)].ToList(), y[p..(y.Length - s)].ToList());
}

Console.WriteLine("=== (b) span-based edits on AbstractFactory.csd ===");
Check("replace args: IGuiFactory Position", example,
    r => [SpanEdits.Set(r, Decl(r, "IGuiFactory"), "Position", "600, 80")], "[Position(600, 80)]");
Check("replace args in a multi-attribute list: WinFactory Color", example,
    r => [SpanEdits.Set(r, Decl(r, "WinFactory"), "Color", "\"lavender\"")], "[Position(420, 240), Color(\"lavender\")]");
Check("replace Draw path (params int[])", example,
    r => [SpanEdits.Set(r, Decl(r, "_button"), "Draw", "20, 700, 40")],
    "    [Aggregation, From(Side.Top), Draw(20, 700, 40)]       // passes above IGuiFactory to IButton");
Check("add to existing diagram list: WinFactory Collapsed", example,
    r => [SpanEdits.Set(r, Decl(r, "WinFactory"), "Collapsed", null)], "[Position(420, 240), Color(\"aliceblue\"), Collapsed]");
Check("add new line to member without attributes (after nothing): Paint()", example,
    r => [SpanEdits.Set(r, Decl(r, "CreateUI"), "Note", "\"entry point\", 0, 40")], "    [Note(\"entry point\", 0, 40)]");
Check("remove from list (not first): WinFactory Color", example,
    r => [SpanEdits.Remove(r, Decl(r, "WinFactory"), "Color")], "[Position(420, 240)]");
Check("remove from list (first): _button Aggregation", example,
    r => [SpanEdits.Remove(r, Decl(r, "_button"), "Aggregation")],
    "    [From(Side.Top), Draw(20, 760)]       // passes above IGuiFactory to IButton");
Check("remove whole list + trailing comment: IGuiFactory ShowDependencies", example,
    r => [SpanEdits.Remove(r, Decl(r, "IGuiFactory"), "ShowDependencies")], "");
Check("file level: add Canvas to first [diagram:] list", example,
    r => [SpanEdits.AddFileLevel(r, "Canvas(1260, 700)")],
    "[diagram: Version(\"0.1\"), Title(\"Abstract Factory\"), Include(\"Examples.AbstractFactory.*\"), Canvas(1260, 700)]");
Check("using Csd already present → no change", example,
    r => SpanEdits.EnsureUsingCsd((CompilationUnitSyntax)r) is { } c ? [c] : [], "");

Console.WriteLine();
Console.WriteLine("=== (b) synthetic cases ===");
var docNoAttr = "using System;\n\nnamespace N;\n\n/// <summary>Doc.</summary>\npublic class A // trailing\n{\n    /// <summary>Field doc.</summary>\n    private int _x; // keep me\n}\n";
Check("new list after doc comment (type)", docNoAttr, r => [SpanEdits.Set(r, Decl(r, "A"), "Position", "10, 20")], "[Position(10, 20)]");
Check("new list after doc comment (indented field)", docNoAttr, r => [SpanEdits.Set(r, Decl(r, "_x"), "NoEdge", null)], "    [NoEdge]");
Check("using Csd inserted before first using", docNoAttr, r => SpanEdits.EnsureUsingCsd((CompilationUnitSyntax)r) is { } c ? [c] : [], "using Csd;");
var crlf = docNoAttr.Replace("\n", "\r\n");
Check("CRLF file keeps CRLF on inserted line", crlf, r => [SpanEdits.Set(r, Decl(r, "A"), "Position", "10, 20")], "[Position(10, 20)]\r");
var realAttr = "namespace N;\n\n[Serializable]\n[Obsolete(\"x\")]\npublic class A { }\n";
Check("non-diagram lists stay; new diagram list goes after them", realAttr, r => [SpanEdits.Set(r, Decl(r, "A"), "Position", "1, 2")], "[Position(1, 2)]");
var sameLine = "namespace N;\n\n[Position(1, 2)] public class A { }\n";
Check("list on the same line as the declaration: remove inline", sameLine, r => [SpanEdits.Remove(r, Decl(r, "A"), "Position")], "public class A { }");
var qualified = "namespace N;\n\n[Csd.Position(1, 2), Csd.ColorAttribute(\"red\")]\npublic class Note { }\n";
Check("qualified names and Attribute suffix are matched", qualified, r => [SpanEdits.Set(r, Decl(r, "Note"), "Color", "\"blue\"")], "[Csd.Position(1, 2), Csd.ColorAttribute(\"blue\")]");
var multiLine = "namespace N;\n\n[Position(1, 2),\n Color(\"red\")]\npublic class A { }\n";
Check("multi-line list: remove second attribute", multiLine, r => [SpanEdits.Remove(r, Decl(r, "A"), "Color")], "[Position(1, 2)]");

Console.WriteLine();
Console.WriteLine("=== (a) tree rewriting + GetChanges, same cases ===");
Check("(a) replace args: IGuiFactory Position", example,
    r => TreeEdits.ReplaceArgs(r, Decl(r, "IGuiFactory"), "Position", "600, 80"), "[Position(600, 80)]");
Check("(a) naive AddAttributeLists after doc comment", docNoAttr,
    r => TreeEdits.AddList(r, Decl(r, "A"), "Position(10, 20)"), "[Position(10, 20)]");
Check("(a) AddAttributeLists with manual trivia handling", docNoAttr,
    r => TreeEdits.AddListFormatted(r, Decl(r, "A"), "Position(10, 20)"), "[Position(10, 20)]");
Check("(a) RemoveNode(KeepNoTrivia) of a whole list", example,
    r => TreeEdits.RemoveList(r, Decl(r, "IGuiFactory").AttributeLists.First(l => l.ToString().Contains("ShowDependencies")), SyntaxRemoveOptions.KeepNoTrivia), "");
Check("(a) RemoveNode(KeepLeadingTrivia) of a whole list", example,
    r => TreeEdits.RemoveList(r, Decl(r, "IGuiFactory").AttributeLists.First(l => l.ToString().Contains("ShowDependencies")), SyntaxRemoveOptions.KeepLeadingTrivia), "");

Console.WriteLine();
Console.WriteLine(failures == 0 ? "ALL PASS" : $"{failures} FAILED");

Console.WriteLine();
Console.WriteLine("=== full output of the (a) insert variants ===");
{
    var r = Parse(docNoAttr);
    Console.WriteLine("--- naive AddAttributeLists:");
    Console.Write(SourceText.From(docNoAttr).WithChanges(TreeEdits.AddList(r, Decl(r, "A"), "Position(10, 20)")).ToString());
    Console.WriteLine("--- manual trivia:");
    Console.Write(SourceText.From(docNoAttr).WithChanges(TreeEdits.AddListFormatted(r, Decl(r, "A"), "Position(10, 20)")).ToString());
    var f = Parse(docNoAttr);
    Console.WriteLine("--- manual trivia, indented field:");
    Console.Write(SourceText.From(docNoAttr).WithChanges(TreeEdits.AddListFormatted(f, Decl(f, "_x"), "NoEdge")).ToString());
}
