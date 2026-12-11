// A small model of UML class diagrams, as a .csd (format version 0.2).
// Model generated from UmlModel.cs (Create .csd, 6.1); layout and diagram attributes added by hand.

using Csd;
using System;
using System.Collections.Generic;

[diagram: Version("0.2"), Title("UML class diagrams"), Include("Examples.UmlModel.*")]
[diagram: Note("Read it as a class diagram of class diagrams:\nevery box here is itself a Classifier, every line a Relationship.", 460, 60)]

namespace Examples.UmlModel;

/// <summary>How far an element can be seen from outside its owner.</summary>
[Position(1760, 760)]
public enum Visibility
{
    Public,
    Protected,
    Package,
    Private
}

/// <summary>Whether the owner of an association end holds the other end as a part.</summary>
[Position(300, 1000)]
public enum AggregationKind
{
    None,
    Shared,
    Composite
}

/// <summary>How many instances an end or a typed element may have: <c>1</c>, <c>0..1</c>, <c>*</c>, <c>1..*</c>.</summary>
[Position(1440, 760)]
public readonly record struct Multiplicity
{
    public int Lower { get; init; }
    public int? Upper { get; init; }

    public Multiplicity(int Lower, int? Upper);

    [NoEdge]
    public static readonly Multiplicity One;
    [NoEdge]
    public static readonly Multiplicity Many;

    public override string ToString();
}

/// <summary>Visits every kind of element (double dispatch, so new operations need no change to the elements).</summary>
[Position(1560, 40)]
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
[ShowDependencies(DependencySource.Parameter)]       // Accept(IElementVisitor) → the visitor
[Position(760, 240)]
public abstract class Element
{
    [Composition]
    private readonly List<Comment> _comments;

    protected Element(string name);

    public string Name { get; set; }
    [NoEdge]
    public IReadOnlyList<Comment> Comments { get; }

    public void Annotate(string text);
    public abstract void Accept(IElementVisitor visitor);

    /// <summary>A note attached to an element.</summary>
    [Position(1160, 260)]
    public sealed record Comment
    {
        public string Text { get; init; }

        public Comment(string Text);
    }
}

/// <summary>An element with a type and a multiplicity.</summary>
[Position(700, 1000)]
public interface ITypedElement
{
    Classifier? Type { get; }
    [NoEdge]
    Multiplicity Multiplicity { get; }
}

/// <summary>A class, interface or enumeration: a box on the diagram.</summary>
[Position(420, 480)]
public abstract class Classifier : Element
{
    [Composition]
    private readonly List<Property> _attributes;
    [Composition]
    private readonly List<Operation> _operations;

    protected Classifier(string name);

    [NoEdge]
    public Visibility Visibility { get; set; }
    public bool IsAbstract { get; set; }
    [NoEdge]
    public IReadOnlyList<Property> Attributes { get; }
    [NoEdge]
    public IReadOnlyList<Operation> Operations { get; }

    public Property AddAttribute(string name, Classifier type);
    public Operation AddOperation(string name, Classifier? returnType);
}

[Position(40, 380)]
public class UmlClass : Classifier
{
    public UmlClass(string name);

    public bool IsStatic { get; set; }

    public override void Accept(IElementVisitor visitor);
}

[Position(40, 500)]
public class UmlInterface : Classifier
{
    public UmlInterface(string name);
    public override void Accept(IElementVisitor visitor);
}

[Position(40, 600)]
public class Enumeration : Classifier
{
    private readonly List<string> _literals;

    public Enumeration(string name);

    public IReadOnlyList<string> Literals { get; }

    public void AddLiteral(string literal);
    public override void Accept(IElementVisitor visitor);
}

/// <summary>An attribute of a classifier, or the end of an association.</summary>
[Position(300, 760)]
public class Property : ITypedElement
{
    public Property(string name, Classifier? type);

    public string Name { get; set; }
    [NoEdge]                                         // drawn once, on ITypedElement
    public Classifier? Type { get; set; }
    [NoEdge]
    public Multiplicity Multiplicity { get; set; }
    [NoEdge]
    public Visibility Visibility { get; set; }
    public bool IsStatic { get; set; }
    public AggregationKind Aggregation { get; set; }
}

[Position(640, 760)]
public class Operation
{
    [Composition]
    private readonly List<Parameter> _parameters;

    public Operation(string name, Classifier? returnType);

    public string Name { get; set; }
    public Classifier? ReturnType { get; set; }
    [NoEdge]
    public Visibility Visibility { get; set; }
    public bool IsAbstract { get; set; }
    [NoEdge]
    public IReadOnlyList<Parameter> Parameters { get; }

    public Parameter AddParameter(string name, Classifier type);
}

[Position(1080, 760)]
public class Parameter : ITypedElement
{
    public Parameter(string name, Classifier type);

    public string Name { get; }
    [NoEdge]
    public Classifier? Type { get; }
    [NoEdge]
    public Multiplicity Multiplicity { get; set; }
}

/// <summary>A line between two classifiers.</summary>
[Position(1300, 420)]
public abstract class Relationship : Element
{
    protected Relationship(Classifier source, Classifier target);

    public Classifier Source { get; }
    public Classifier Target { get; }
}

/// <summary>A structural link; its two ends say how many instances take part and who owns whom.</summary>
[Position(900, 560)]
public class Association : Relationship
{
    public Association(Property sourceEnd, Property targetEnd, Classifier source, Classifier target);

    public Property SourceEnd { get; }
    public Property TargetEnd { get; }
    public bool IsNavigable { get; set; }

    public override void Accept(IElementVisitor visitor);
}

/// <summary>"Is a": the source inherits from the target.</summary>
[Position(1560, 560)]
public class Generalization : Relationship
{
    public Generalization(UmlClass specific, UmlClass general);
    public override void Accept(IElementVisitor visitor);
}

/// <summary>The source class implements the target interface.</summary>
[Position(1960, 560)]
public class Realization : Relationship
{
    public Realization(UmlClass implementation, UmlInterface contract);
    public override void Accept(IElementVisitor visitor);
}

/// <summary>A class diagram: owns its classifiers and the relationships between them.</summary>
[Position(40, 40)]
public class ClassDiagram
{
    [Composition]
    private readonly List<Classifier> _classifiers;
    [Composition]
    private readonly List<Relationship> _relationships;

    public ClassDiagram(string title);

    public string Title { get; set; }
    [NoEdge]
    public IReadOnlyList<Classifier> Classifiers { get; }
    [NoEdge]
    public IReadOnlyList<Relationship> Relationships { get; }

    public T Add<T>(T classifier)
        where T : Classifier;
    public void Connect(Relationship relationship);
    public void Accept(IElementVisitor visitor);
}
