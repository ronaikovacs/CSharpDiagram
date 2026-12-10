using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using TypeKind = Csd.Core.Contracts.TypeKind;

namespace Csd.Core.Editing.Internal;

/// <summary><c>addBaseType</c> (diagram-contract 5.2, D-152).</summary>
internal static class AddBaseTypeHandler
{
    public static string Add(AddBaseTypeEdit edit, EditContext c)
    {
        var (_, type, _) = Elements.Find(c, edit.Box);
        var (_, @base, _) = Elements.Find(c, edit.Base);
        var resolver = new TypeResolver(c.Model);
        Check(type, @base, resolver);

        var isClassBase = @base.Kind is TypeKind.Class or TypeKind.Record;
        var parts = type.Parts.OfType<TypeDeclarationSyntax>().ToList();
        var part = parts.FirstOrDefault(p => p.BaseList is not null) ?? parts[0];
        var source = c.Model.Tree.GetText();

        var text = Insert(source, part, Name(@base, type, resolver, qualified: false), isClassBase);
        if (!Resolves(text, type.Id, @base.Id))
        {
            // The short name means another type from here (a nested type, a using): write it in full.
            text = Insert(source, part, Name(@base, type, resolver, qualified: true), isClassBase);
        }

        return text;
    }

    private static void Check(TypeDecl type, TypeDecl @base, TypeResolver resolver)
    {
        if (type.Id == @base.Id)
        {
            throw EditFailure.Invalid($"'{type.Name}' cannot derive from itself.");
        }

        foreach (var end in new[] { type, @base })
        {
            if (end.Kind is TypeKind.Enum or TypeKind.Delegate || end.IsStatic)
            {
                throw EditFailure.Invalid($"'{end.Name}' cannot take part in inheritance: it is {(end.IsStatic ? "a static class" : end.Kind == TypeKind.Enum ? "an enum" : "a delegate")}.");
            }
        }

        if (@base.Kind is TypeKind.Struct or TypeKind.RecordStruct)
        {
            throw EditFailure.Invalid($"'{@base.Name}' is a struct; nothing can derive from it.");
        }

        var bases = type.BaseTypes.Select(b => resolver.Resolve(b, type)).ToList();
        if (bases.Contains(@base.Id))
        {
            throw EditFailure.Invalid($"'{type.Name}' already derives from '{@base.Name}'.");
        }

        if (@base.Kind is TypeKind.Class or TypeKind.Record)
        {
            if (type.Kind is not (TypeKind.Class or TypeKind.Record))
            {
                throw EditFailure.Invalid($"'{type.Name}' is {(type.Kind == TypeKind.Interface ? "an interface" : "a struct")}; it cannot have a base class.");
            }

            if (HasClassBase(type, bases, resolver))
            {
                throw EditFailure.Invalid($"'{type.Name}' already has a base class.");
            }
        }

        if (Reaches(@base, type.Id, resolver, []))
        {
            throw EditFailure.Invalid($"'{@base.Name}' already derives from '{type.Name}'; this would make a cycle.");
        }
    }

    /// <summary>
    /// True if the first base is a class: a declared class or record, or, for a type not declared in the file, a name that does not
    /// look like an interface (<c>I</c> and a capital letter, D-166).
    /// </summary>
    private static bool HasClassBase(TypeDecl type, IReadOnlyList<string?> bases, TypeResolver resolver)
    {
        if (type.BaseTypes.Count == 0)
        {
            return false;
        }

        if (bases[0] is { } id)
        {
            return resolver.Find(id)?.Kind is TypeKind.Class or TypeKind.Record;
        }

        var name = type.BaseTypes[0].Name;
        var simple = name[(name.LastIndexOf('.') + 1)..];
        return !(simple.Length > 1 && simple[0] == 'I' && char.IsUpper(simple[1]));
    }

    private static bool Reaches(TypeDecl from, string target, TypeResolver resolver, HashSet<string> seen)
    {
        if (!seen.Add(from.Id))
        {
            return false;
        }

        return from.BaseTypes.Select(b => resolver.Resolve(b, from)).OfType<string>()
            .Any(id => id == target || (resolver.Find(id) is { } next && Reaches(next, target, resolver, seen)));
    }

    /// <summary>The base's name as written in <paramref name="type"/>: containers and type parameters as the header shows them.</summary>
    private static string Name(TypeDecl @base, TypeDecl type, TypeResolver resolver, bool qualified)
    {
        var chain = new List<TypeDecl>();
        for (var t = @base; t is not null; t = t.ContainingTypeId is null ? null : resolver.Find(t.ContainingTypeId))
        {
            chain.Insert(0, t);
        }

        var name = string.Join(".", chain.Select(t => t.TypeParameters.Count == 0 ? t.Name : $"{t.Name}<{string.Join(", ", t.TypeParameters)}>"));
        var ns = @base.Namespace;
        var visible = ns.Length == 0 || type.Namespace == ns || type.Namespace.StartsWith(ns + ".", StringComparison.Ordinal);
        return qualified ? $"global::{(ns.Length == 0 ? "" : ns + ".")}{name}" : visible ? name : $"{ns}.{name}";
    }

    private static string Insert(SourceText source, TypeDeclarationSyntax part, string name, bool first)
    {
        if (part.BaseList is { } list)
        {
            return first
                ? source.WithChanges(new TextChange(new TextSpan(list.Types[0].SpanStart, 0), name + ", ")).ToString()
                : source.WithChanges(new TextChange(new TextSpan(list.Types[^1].Span.End, 0), ", " + name)).ToString();
        }

        var end = part.ParameterList?.Span.End ?? part.TypeParameterList?.Span.End ?? part.Identifier.Span.End;
        return source.WithChanges(new TextChange(new TextSpan(end, 0), " : " + name)).ToString();
    }

    private static bool Resolves(string text, string typeId, string baseId)
    {
        var model = CsdParser.Parse(text);
        return model.FindType(typeId) is { } type && type.BaseTypes.Any(b => new TypeResolver(model).Resolve(b, type) == baseId);
    }
}
