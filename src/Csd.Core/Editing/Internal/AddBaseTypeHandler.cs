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
        var (_, type, typeMember) = Elements.Find(c, edit.Box);
        var (_, @base, baseMember) = Elements.Find(c, edit.Base);
        if (typeMember is not null || baseMember is not null)
        {
            throw EditFailure.Invalid("addBaseType takes two box ids.");
        }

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

        // A type nested in the box cannot be its base either (C# reports a circular base).
        for (var outer = @base.ContainingTypeId; outer is not null; outer = resolver.Find(outer)?.ContainingTypeId)
        {
            if (outer == type.Id)
            {
                throw EditFailure.Invalid($"'{@base.Name}' is nested in '{type.Name}'; it cannot be its base.");
            }
        }

        if (Reaches(@base, type.Id, resolver, []))
        {
            throw EditFailure.Invalid($"'{@base.Name}' already derives from '{type.Name}'; this would make a cycle.");
        }
    }

    /// <summary>
    /// True if any part has a class base: a declared class or record anywhere in the list, or a first base (of any part) not declared in the
    /// file whose name does not look like an interface's (<c>I</c> and a capital letter, D-166).
    /// </summary>
    private static bool HasClassBase(TypeDecl type, IReadOnlyList<string?> bases, TypeResolver resolver)
    {
        if (bases.OfType<string>().Any(id => resolver.Find(id)?.Kind is TypeKind.Class or TypeKind.Record))
        {
            return true;
        }

        static string Plain(string text) => string.Concat(text.Where(ch => !char.IsWhiteSpace(ch)));
        var firsts = type.Parts.OfType<TypeDeclarationSyntax>().Select(p => p.BaseList?.Types.FirstOrDefault()?.Type.ToString()).OfType<string>().Select(Plain).ToHashSet(StringComparer.Ordinal);
        return type.BaseTypes.Where((b, i) => bases[i] is null && firsts.Contains(Plain(b.Text))).Any(b =>
        {
            var simple = b.Name[(b.Name.LastIndexOf('.') + 1)..];
            return !(simple.Length > 1 && simple[0] == 'I' && char.IsUpper(simple[1]));
        });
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
