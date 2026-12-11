// A small model of UML class diagrams, written in C#.
// Source for the UmlModel.csd example: abstract classes, a generalization tree, interfaces with realizations,
// composition and aggregation, enums, a record struct value type, a nested type and a visitor.

using System;
using System.Collections.Generic;

namespace Examples.UmlModel;

/// <summary>How far an element can be seen from outside its owner.</summary>
public enum Visibility
{
    Public,
    Protected,
    Package,
    Private,
}

/// <summary>Whether the owner of an association end holds the other end as a part.</summary>
public enum AggregationKind
{
    None,
    Shared,
    Composite,
}

/// <summary>How many instances an end or a typed element may have: <c>1</c>, <c>0..1</c>, <c>*</c>, <c>1..*</c>.</summary>
public readonly record struct Multiplicity(int Lower, int? Upper)
{
    public static readonly Multiplicity One = new(1, 1);
    public static readonly Multiplicity Many = new(0, null);

    public override string ToString() => Upper switch
    {
        null => Lower == 0 ? "*" : $"{Lower}..*",
        var u when u == Lower => $"{Lower}",
        var u => $"{Lower}..{u}",
    };
}

/// <summary>Visits every kind of element (double dispatch, so new operations need no change to the elements).</summary>
public interface IElementVisitor
{
    void VisitClass(UmlClass element);
    void VisitInterface(UmlInterface element);
    void VisitEnumeration(Enumeration element);
    void VisitAssociation(Association element);
    void VisitGeneralization(Generalization element);
    void VisitRealization(Realization element);
}

/// <summary>Anything a diagram can show.</summary>
public abstract class Element
{
    private readonly List<Comment> _comments = new();

    protected Element(string name)
    {
        Name = name;
    }

    public string Name { get; set; }
    public IReadOnlyList<Comment> Comments => _comments;

    public void Annotate(string text) => _comments.Add(new Comment(text));
    public abstract void Accept(IElementVisitor visitor);

    /// <summary>A note attached to an element.</summary>
    public sealed record Comment(string Text);
}

/// <summary>An element with a type and a multiplicity.</summary>
public interface ITypedElement
{
    Classifier? Type { get; }
    Multiplicity Multiplicity { get; }
}

/// <summary>A class, interface or enumeration: a box on the diagram.</summary>
public abstract class Classifier : Element
{
    private readonly List<Property> _attributes = new();
    private readonly List<Operation> _operations = new();

    protected Classifier(string name) : base(name)
    {
    }

    public Visibility Visibility { get; set; }
    public bool IsAbstract { get; set; }
    public IReadOnlyList<Property> Attributes => _attributes;
    public IReadOnlyList<Operation> Operations => _operations;

    public Property AddAttribute(string name, Classifier type)
    {
        var property = new Property(name, type);
        _attributes.Add(property);
        return property;
    }

    public Operation AddOperation(string name, Classifier? returnType)
    {
        var operation = new Operation(name, returnType);
        _operations.Add(operation);
        return operation;
    }
}

public class UmlClass : Classifier
{
    public UmlClass(string name) : base(name)
    {
    }

    public bool IsStatic { get; set; }

    public override void Accept(IElementVisitor visitor) => visitor.VisitClass(this);
}

public class UmlInterface : Classifier
{
    public UmlInterface(string name) : base(name)
    {
    }

    public override void Accept(IElementVisitor visitor) => visitor.VisitInterface(this);
}

public class Enumeration : Classifier
{
    private readonly List<string> _literals = new();

    public Enumeration(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Literals => _literals;

    public void AddLiteral(string literal) => _literals.Add(literal);
    public override void Accept(IElementVisitor visitor) => visitor.VisitEnumeration(this);
}

/// <summary>An attribute of a classifier, or the end of an association.</summary>
public class Property : ITypedElement
{
    public Property(string name, Classifier? type)
    {
        Name = name;
        Type = type;
    }

    public string Name { get; set; }
    public Classifier? Type { get; set; }
    public Multiplicity Multiplicity { get; set; } = Multiplicity.One;
    public Visibility Visibility { get; set; } = Visibility.Private;
    public bool IsStatic { get; set; }
    public AggregationKind Aggregation { get; set; }
}

public class Operation
{
    private readonly List<Parameter> _parameters = new();

    public Operation(string name, Classifier? returnType)
    {
        Name = name;
        ReturnType = returnType;
    }

    public string Name { get; set; }
    public Classifier? ReturnType { get; set; }
    public Visibility Visibility { get; set; }
    public bool IsAbstract { get; set; }
    public IReadOnlyList<Parameter> Parameters => _parameters;

    public Parameter AddParameter(string name, Classifier type)
    {
        var parameter = new Parameter(name, type);
        _parameters.Add(parameter);
        return parameter;
    }
}

public class Parameter : ITypedElement
{
    public Parameter(string name, Classifier type)
    {
        Name = name;
        Type = type;
    }

    public string Name { get; }
    public Classifier? Type { get; }
    public Multiplicity Multiplicity { get; set; } = Multiplicity.One;
}

/// <summary>A line between two classifiers.</summary>
public abstract class Relationship : Element
{
    protected Relationship(Classifier source, Classifier target) : base(string.Empty)
    {
        Source = source;
        Target = target;
    }

    public Classifier Source { get; }
    public Classifier Target { get; }
}

/// <summary>A structural link; its two ends say how many instances take part and who owns whom.</summary>
public class Association : Relationship
{
    public Association(Property sourceEnd, Property targetEnd, Classifier source, Classifier target) : base(source, target)
    {
        SourceEnd = sourceEnd;
        TargetEnd = targetEnd;
    }

    public Property SourceEnd { get; }
    public Property TargetEnd { get; }
    public bool IsNavigable { get; set; } = true;

    public override void Accept(IElementVisitor visitor) => visitor.VisitAssociation(this);
}

/// <summary>"Is a": the source inherits from the target.</summary>
public class Generalization : Relationship
{
    public Generalization(UmlClass specific, UmlClass general) : base(specific, general)
    {
    }

    public override void Accept(IElementVisitor visitor) => visitor.VisitGeneralization(this);
}

/// <summary>The source class implements the target interface.</summary>
public class Realization : Relationship
{
    public Realization(UmlClass implementation, UmlInterface contract) : base(implementation, contract)
    {
    }

    public override void Accept(IElementVisitor visitor) => visitor.VisitRealization(this);
}

/// <summary>A class diagram: owns its classifiers and the relationships between them.</summary>
public class ClassDiagram
{
    private readonly List<Classifier> _classifiers = new();
    private readonly List<Relationship> _relationships = new();

    public ClassDiagram(string title)
    {
        Title = title;
    }

    public string Title { get; set; }
    public IReadOnlyList<Classifier> Classifiers => _classifiers;
    public IReadOnlyList<Relationship> Relationships => _relationships;

    public T Add<T>(T classifier) where T : Classifier
    {
        _classifiers.Add(classifier);
        return classifier;
    }

    public void Connect(Relationship relationship) => _relationships.Add(relationship);

    public void Accept(IElementVisitor visitor)
    {
        foreach (var classifier in _classifiers)
        {
            classifier.Accept(visitor);
        }

        foreach (var relationship in _relationships)
        {
            relationship.Accept(visitor);
        }
    }
}
