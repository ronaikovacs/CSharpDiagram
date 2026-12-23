using Csd.Core.Contracts;
using Csd.Core.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using TypeKind = Csd.Core.Contracts.TypeKind;

namespace Csd.Core.Editing.Internal;

/// <summary>Checks a <see cref="MemberSpec"/> and writes it as a C# declaration (diagram-contract 5.2 <c>addMember</c>, <c>editMember</c>).</summary>
internal static class MemberWriter
{
    /// <summary>The member kinds a type accepts (diagram-contract 4.1 <c>memberKinds</c>).</summary>
    public static bool Accepts(TypeDecl type, MemberSpecKind kind) => type.Kind switch
    {
        TypeKind.Enum => kind == MemberSpecKind.Literal,
        TypeKind.Delegate => false,
        TypeKind.Interface => kind is MemberSpecKind.Property or MemberSpecKind.Method or MemberSpecKind.Event,
        // D-184: constructors in classes (not static), structs and records.
        _ => kind != MemberSpecKind.Literal && !(kind == MemberSpecKind.Constructor && type.IsStatic),
    };

    /// <summary>Rejects a spec the type cannot take; <paramref name="self"/> is the edited member, whose own name does not clash.</summary>
    public static void Check(MemberSpec spec, TypeDecl type, MemberDecl? self, CsdModel model)
    {
        if (!Accepts(type, spec.Kind))
        {
            throw EditFailure.Invalid($"'{type.Name}' cannot have a {Describe(spec.Kind)}.");
        }

        if (spec.Kind == MemberSpecKind.Constructor)
        {
            CheckConstructor(spec, type);
        }
        else
        {
            CheckName(spec, type, self, model);
        }

        if (spec.Kind is not (MemberSpecKind.Literal or MemberSpecKind.Constructor))
        {
            CheckType(spec.Type ?? (spec.Kind == MemberSpecKind.Method ? "void" : throw EditFailure.Invalid($"A {Describe(spec.Kind)} needs a type.")), spec.Kind == MemberSpecKind.Method);
        }

        var parameters = spec.Kind is MemberSpecKind.Method or MemberSpecKind.Constructor ? spec.Parameters ?? [] : [];
        foreach (var parameter in parameters)
        {
            CheckIdentifier(parameter.Name);
            CheckType(parameter.Type, false);
        }

        if (parameters.Select(p => p.Name).Distinct(StringComparer.Ordinal).Count() != parameters.Count)
        {
            throw EditFailure.Invalid("Two parameters have the same name.");
        }

        var modifier = spec.Modifier ?? MemberModifier.None;
        if (type.Kind != TypeKind.Interface && modifier != MemberModifier.None)
        {
            if (spec.Kind is MemberSpecKind.Field)
            {
                throw EditFailure.Invalid("A field cannot be abstract, virtual or override.");
            }

            if (spec.IsStatic == true || type.IsStatic)
            {
                throw EditFailure.Invalid("A static member cannot be abstract, virtual or override.");
            }

            if (modifier == MemberModifier.Abstract && !type.IsAbstract)
            {
                throw EditFailure.Invalid($"Only an abstract class can have abstract members; '{type.Name}' is not abstract.");
            }
        }
    }

    /// <summary>D-184: a constructor has the type's name and only access and parameters; a clash (same parameter types) is found once the text is written.</summary>
    private static void CheckConstructor(MemberSpec spec, TypeDecl type)
    {
        if (spec.Name != type.Name)
        {
            throw EditFailure.Invalid($"A constructor of '{type.Name}' must be called '{type.Name}'.");
        }

        if (spec.Type is not null || spec.Multiplicity is not null || spec.IsStatic == true || (spec.Modifier ?? MemberModifier.None) != MemberModifier.None
            || spec.IsReadonly == true || spec.Accessors is not null)
        {
            throw EditFailure.Invalid("A constructor has only an access and parameters.");
        }
    }

    private static void CheckName(MemberSpec spec, TypeDecl type, MemberDecl? self, CsdModel model)
    {
        CheckIdentifier(spec.Name);
        if (spec.Name == type.Name || type.TypeParameters.Contains(spec.Name))
        {
            throw EditFailure.Invalid($"'{spec.Name}' is the name of the type or one of its type parameters.");
        }

        // Methods may overload: a method with the same parameter types is found once the text is written (see Duplicate).
        // Record positional properties are synthesized but written by the user, so they clash too.
        var others = type.Members.Where(m => m != self && m.Name == spec.Name && (!m.IsSynthesized || m.Kind == MemberKind.Property));
        if (others.Any(m => spec.Kind != MemberSpecKind.Method || m.Kind != MemberKind.Method)
            || model.Types.Any(t => t.ContainingTypeId == type.Id && t.Name == spec.Name))
        {
            throw EditFailure.Invalid($"'{type.Name}' already has a member called '{spec.Name}'.");
        }
    }

    /// <summary>The declaration text, without indentation or attributes.</summary>
    public static string Declaration(MemberSpec spec, TypeDecl type)
    {
        if (spec.Kind == MemberSpecKind.Literal)
        {
            return spec.Name;
        }

        if (spec.Kind == MemberSpecKind.Constructor)
        {
            return $"{AccessKeywords(spec.Access)} {spec.Name}({Parameters(spec)});";
        }

        var words = new List<string>();
        var inInterface = type.Kind == TypeKind.Interface;
        if (!inInterface)
        {
            words.Add(AccessKeywords(spec.Access));
        }

        if (spec.IsStatic == true || type.IsStatic)
        {
            words.Add("static");
        }

        // D-162: interface members are implicitly abstract or virtual.
        if (!inInterface && (spec.Modifier ?? MemberModifier.None) is var modifier && modifier != MemberModifier.None)
        {
            words.Add(modifier.ToString().ToLowerInvariant());
        }

        if (spec.Kind == MemberSpecKind.Field && spec.IsReadonly == true)
        {
            words.Add("readonly");
        }

        if (spec.Kind == MemberSpecKind.Event)
        {
            words.Add("event");
        }

        words.Add(TypeText(spec));
        var head = string.Join(" ", words) + " " + spec.Name;
        return spec.Kind switch
        {
            MemberSpecKind.Property => $"{head} {Accessors(spec.Accessors ?? PropertyAccessors.GetSet)}",
            MemberSpecKind.Method => $"{head}({Parameters(spec)});",
            _ => head + ";",
        };
    }

    private static string Parameters(MemberSpec spec) => string.Join(", ", (spec.Parameters ?? []).Select(p => $"{p.Type.Trim()} {p.Name}"));

    /// <summary>The C# access keywords.</summary>
    public static string AccessKeywords(Access access) => access switch
    {
        Access.Public => "public",
        Access.Private => "private",
        Access.Protected => "protected",
        Access.Internal => "internal",
        Access.ProtectedInternal => "protected internal",
        _ => "private protected",
    };

    /// <summary>The accessor list for a property.</summary>
    public static string Accessors(PropertyAccessors accessors) => accessors switch
    {
        PropertyAccessors.Get => "{ get; }",
        PropertyAccessors.GetInit => "{ get; init; }",
        _ => "{ get; set; }",
    };

    /// <summary>The spec's type with its multiplicity applied (D-155); methods: the return type, <c>void</c> when absent.</summary>
    public static string TypeText(MemberSpec spec)
    {
        var written = (spec.Type ?? "void").Trim();
        if (spec.Kind is not (MemberSpecKind.Field or MemberSpecKind.Property) || spec.Multiplicity is not { } multiplicity)
        {
            return written;
        }

        return MemberHandlers.NewType(SyntaxFactory.ParseTypeName(written), multiplicity);
    }

    /// <summary>True if the edit made two members of the type share an id (an overload with the same parameter types); duplicates already there do not count.</summary>
    public static bool HasNewDuplicate(TypeDecl before, string text)
    {
        // Record positional properties and primary constructors are synthesized but written by the user.
        // A static constructor may share its id with a parameterless instance constructor.
        static Dictionary<string, int> Counts(TypeDecl type) => type.Members.Where(m => (!m.IsSynthesized || m.Kind is MemberKind.Property or MemberKind.Constructor) && !(m.Kind == MemberKind.Constructor && m.IsStatic))
            .GroupBy(m => m.Id, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        var old = Counts(before);
        if (CsdParser.Parse(text).FindType(before.Id) is not { } after)
        {
            return false;
        }

        // A primary constructor is not listed once a declared constructor has its id.
        var primaryLost = before.Members.Any(p => p.IsSynthesized && p.Kind == MemberKind.Constructor && !after.Members.Any(m => m.IsSynthesized && m.Id == p.Id));
        return primaryLost || Counts(after).Any(kv => kv.Value > 1 && kv.Value > old.GetValueOrDefault(kv.Key));
    }

    private static void CheckIdentifier(string name)
    {
        if (!SyntaxFacts.IsValidIdentifier(name) || SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None)
        {
            throw EditFailure.Invalid($"'{name}' is not a C# identifier.");
        }
    }

    /// <summary>Fails if the text is no C# type.</summary>
    internal static void CheckType(string type, bool allowVoid)
    {
        var trimmed = type.Trim();
        if (trimmed == "void")
        {
            if (!allowVoid)
            {
                throw EditFailure.Invalid("'void' is only a method's return type.");
            }

            return;
        }

        var parsed = SyntaxFactory.ParseTypeName(trimmed);
        if (trimmed.Length == 0 || parsed.ContainsDiagnostics || parsed.FullSpan.Length != trimmed.Length || parsed is RefTypeSyntax or PointerTypeSyntax)
        {
            throw EditFailure.Invalid($"'{type}' is not a C# type.");
        }
    }

    private static string Describe(MemberSpecKind kind) => kind switch
    {
        MemberSpecKind.Literal => "enum literal",
        _ => kind.ToString().ToLowerInvariant(),
    };
}
