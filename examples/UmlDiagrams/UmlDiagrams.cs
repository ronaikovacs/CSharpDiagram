// The 14 diagram types of UML 2.5 and how they are classified, written as a C# class hierarchy.
// Source for the UmlDiagrams.csd example: abstract base classes, a three-level generalization tree and leaf classes.

using System.Collections.Generic;

namespace Examples.UmlDiagrams;

/// <summary>Any UML diagram: a view of part of a model.</summary>
public abstract class Diagram
{
    protected Diagram(string name)
    {
        Name = name;
    }

    public string Name { get; set; }

    /// <summary>The question the diagram answers.</summary>
    public abstract string Purpose { get; }
}

// ── Structure diagrams: the static structure of the system ───────────────

/// <summary>Shows what the system is made of, independent of time.</summary>
public abstract class StructureDiagram : Diagram
{
    protected StructureDiagram(string name) : base(name)
    {
    }
}

public class ClassDiagram : StructureDiagram
{
    public ClassDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Classes { get; } = new List<string>();
    public IReadOnlyList<string> Associations { get; } = new List<string>();
    public override string Purpose => "Which classes are there and how are they related?";
}

public class ObjectDiagram : StructureDiagram
{
    public ObjectDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Instances { get; } = new List<string>();
    public IReadOnlyList<string> Links { get; } = new List<string>();
    public override string Purpose => "What does the system look like at one moment?";
}

public class PackageDiagram : StructureDiagram
{
    public PackageDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Packages { get; } = new List<string>();
    public override string Purpose => "How is the model organized and what depends on what?";
}

public class ComponentDiagram : StructureDiagram
{
    public ComponentDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Components { get; } = new List<string>();
    public IReadOnlyList<string> Interfaces { get; } = new List<string>();
    public override string Purpose => "Which replaceable parts make up the system?";
}

public class CompositeStructureDiagram : StructureDiagram
{
    public CompositeStructureDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Parts { get; } = new List<string>();
    public IReadOnlyList<string> Ports { get; } = new List<string>();
    public override string Purpose => "What is inside a class and how do its parts connect?";
}

public class DeploymentDiagram : StructureDiagram
{
    public DeploymentDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Nodes { get; } = new List<string>();
    public IReadOnlyList<string> Artifacts { get; } = new List<string>();
    public override string Purpose => "Where does the software run?";
}

public class ProfileDiagram : StructureDiagram
{
    public ProfileDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Stereotypes { get; } = new List<string>();
    public override string Purpose => "How is UML extended for a domain?";
}

// ── Behavior diagrams: what happens over time ───────────────────────────

/// <summary>Shows how the system behaves: what happens, in which order, in response to what.</summary>
public abstract class BehaviorDiagram : Diagram
{
    protected BehaviorDiagram(string name) : base(name)
    {
    }
}

public class UseCaseDiagram : BehaviorDiagram
{
    public UseCaseDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Actors { get; } = new List<string>();
    public IReadOnlyList<string> UseCases { get; } = new List<string>();
    public override string Purpose => "Who uses the system, and for what?";
}

public class ActivityDiagram : BehaviorDiagram
{
    public ActivityDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Actions { get; } = new List<string>();
    public IReadOnlyList<string> Swimlanes { get; } = new List<string>();
    public override string Purpose => "Which steps does a process take, and which run in parallel?";
}

public class StateMachineDiagram : BehaviorDiagram
{
    public StateMachineDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> States { get; } = new List<string>();
    public IReadOnlyList<string> Transitions { get; } = new List<string>();
    public override string Purpose => "Which states does an object go through, and on which events?";
}

// ── Interaction diagrams: behavior as messages between participants ─────

/// <summary>A behavior diagram that shows how participants work together by exchanging messages.</summary>
public abstract class InteractionDiagram : BehaviorDiagram
{
    protected InteractionDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Lifelines { get; } = new List<string>();
}

public class SequenceDiagram : InteractionDiagram
{
    public SequenceDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Messages { get; } = new List<string>();
    public override string Purpose => "In which order are messages sent?";
}

public class CommunicationDiagram : InteractionDiagram
{
    public CommunicationDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Links { get; } = new List<string>();
    public override string Purpose => "Who talks to whom?";
}

public class TimingDiagram : InteractionDiagram
{
    public TimingDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> TimeConstraints { get; } = new List<string>();
    public override string Purpose => "When do states change, and within which time limits?";
}

public class InteractionOverviewDiagram : InteractionDiagram
{
    public InteractionOverviewDiagram(string name) : base(name)
    {
    }

    public IReadOnlyList<string> Interactions { get; } = new List<string>();
    public override string Purpose => "How do several interactions fit together into one flow?";
}
