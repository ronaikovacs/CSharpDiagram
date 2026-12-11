// The 14 diagram types of UML 2.5 and how they are classified, as a .csd (format version 0.2).
// Model generated from UmlDiagrams.cs (Create .csd, 6.1); layout and diagram attributes added by hand.

using Csd;
using System.Collections.Generic;

[diagram: Version("0.2"), Title("UML 2.5 diagram types"), Include("Examples.UmlDiagrams.*")]
[diagram: Note("UML 2.5 has 14 diagram types in two families.\nAbstract classes (italic) are categories;\nthe others are the diagrams you draw.", 700, 40)]

namespace Examples.UmlDiagrams;

/// <summary>Any UML diagram: a view of part of a model.</summary>
[Position(380, 40)]
public abstract class Diagram
{
    protected Diagram(string name);

    public string Name { get; set; }

    /// <summary>The question the diagram answers.</summary>
    public abstract string Purpose { get; }
}

// ── Structure diagrams: the static structure of the system ───────────────

/// <summary>Shows what the system is made of, independent of time.</summary>
[Position(80, 220)]
public abstract class StructureDiagram : Diagram
{
    protected StructureDiagram(string name);
}

[Position(160, 320)]
[From<StructureDiagram>(Side.Left), Draw<StructureDiagram>(40), To<StructureDiagram>(Side.Bottom, 0.1855)]
public class ClassDiagram : StructureDiagram
{
    public ClassDiagram(string name);

    public IReadOnlyList<string> Classes { get; }
    public IReadOnlyList<string> Associations { get; }
    public override string Purpose { get; }
}

[Position(160, 450)]
[From<StructureDiagram>(Side.Left), Draw<StructureDiagram>(40), To<StructureDiagram>(Side.Bottom, 0.1855)]
public class ObjectDiagram : StructureDiagram
{
    public ObjectDiagram(string name);

    public IReadOnlyList<string> Instances { get; }
    public IReadOnlyList<string> Links { get; }
    public override string Purpose { get; }
}

[Position(160, 580)]
[From<StructureDiagram>(Side.Left), Draw<StructureDiagram>(40), To<StructureDiagram>(Side.Bottom, 0.1855)]
public class PackageDiagram : StructureDiagram
{
    public PackageDiagram(string name);

    public IReadOnlyList<string> Packages { get; }
    public override string Purpose { get; }
}

[Position(160, 710)]
[From<StructureDiagram>(Side.Left), Draw<StructureDiagram>(40), To<StructureDiagram>(Side.Bottom, 0.1855)]
public class ComponentDiagram : StructureDiagram
{
    public ComponentDiagram(string name);

    public IReadOnlyList<string> Components { get; }
    public IReadOnlyList<string> Interfaces { get; }
    public override string Purpose { get; }
}

[Position(160, 840)]
[From<StructureDiagram>(Side.Left), Draw<StructureDiagram>(40), To<StructureDiagram>(Side.Bottom, 0.1855)]
public class CompositeStructureDiagram : StructureDiagram
{
    public CompositeStructureDiagram(string name);

    public IReadOnlyList<string> Parts { get; }
    public IReadOnlyList<string> Ports { get; }
    public override string Purpose { get; }
}

[Position(160, 970)]
[From<StructureDiagram>(Side.Left), Draw<StructureDiagram>(40), To<StructureDiagram>(Side.Bottom, 0.1855)]
public class DeploymentDiagram : StructureDiagram
{
    public DeploymentDiagram(string name);

    public IReadOnlyList<string> Nodes { get; }
    public IReadOnlyList<string> Artifacts { get; }
    public override string Purpose { get; }
}

[Position(160, 1100)]
[From<StructureDiagram>(Side.Left), Draw<StructureDiagram>(40), To<StructureDiagram>(Side.Bottom, 0.1855)]
public class ProfileDiagram : StructureDiagram
{
    public ProfileDiagram(string name);

    public IReadOnlyList<string> Stereotypes { get; }
    public override string Purpose { get; }
}

// ── Behavior diagrams: what happens over time ───────────────────────────

/// <summary>Shows how the system behaves: what happens, in which order, in response to what.</summary>
[Position(720, 220)]
public abstract class BehaviorDiagram : Diagram
{
    protected BehaviorDiagram(string name);
}

[Position(800, 320)]
[From<BehaviorDiagram>(Side.Left), Draw<BehaviorDiagram>(40), To<BehaviorDiagram>(Side.Bottom, 0.1908)]
public class UseCaseDiagram : BehaviorDiagram
{
    public UseCaseDiagram(string name);

    public IReadOnlyList<string> Actors { get; }
    public IReadOnlyList<string> UseCases { get; }
    public override string Purpose { get; }
}

[Position(800, 450)]
[From<BehaviorDiagram>(Side.Left), Draw<BehaviorDiagram>(40), To<BehaviorDiagram>(Side.Bottom, 0.1908)]
public class ActivityDiagram : BehaviorDiagram
{
    public ActivityDiagram(string name);

    public IReadOnlyList<string> Actions { get; }
    public IReadOnlyList<string> Swimlanes { get; }
    public override string Purpose { get; }
}

[Position(800, 580)]
[From<BehaviorDiagram>(Side.Left), Draw<BehaviorDiagram>(40), To<BehaviorDiagram>(Side.Bottom, 0.1908)]
public class StateMachineDiagram : BehaviorDiagram
{
    public StateMachineDiagram(string name);

    public IReadOnlyList<string> States { get; }
    public IReadOnlyList<string> Transitions { get; }
    public override string Purpose { get; }
}

// ── Interaction diagrams: behavior as messages between participants ─────

/// <summary>A behavior diagram that shows how participants work together by exchanging messages.</summary>
[Position(800, 710)]
[From<BehaviorDiagram>(Side.Left), Draw<BehaviorDiagram>(40), To<BehaviorDiagram>(Side.Bottom, 0.1908)]
public abstract class InteractionDiagram : BehaviorDiagram
{
    protected InteractionDiagram(string name);

    public IReadOnlyList<string> Lifelines { get; }
}

[Position(920, 840)]
[From<InteractionDiagram>(Side.Left), Draw<InteractionDiagram>(40), To<InteractionDiagram>(Side.Bottom, 0.2718)]
public class SequenceDiagram : InteractionDiagram
{
    public SequenceDiagram(string name);

    public IReadOnlyList<string> Messages { get; }
    public override string Purpose { get; }
}

[Position(920, 970)]
[From<InteractionDiagram>(Side.Left), Draw<InteractionDiagram>(40), To<InteractionDiagram>(Side.Bottom, 0.2718)]
public class CommunicationDiagram : InteractionDiagram
{
    public CommunicationDiagram(string name);

    public IReadOnlyList<string> Links { get; }
    public override string Purpose { get; }
}

[Position(920, 1100)]
[From<InteractionDiagram>(Side.Left), Draw<InteractionDiagram>(40), To<InteractionDiagram>(Side.Bottom, 0.2718)]
public class TimingDiagram : InteractionDiagram
{
    public TimingDiagram(string name);

    public IReadOnlyList<string> TimeConstraints { get; }
    public override string Purpose { get; }
}

[Position(920, 1230)]
[From<InteractionDiagram>(Side.Left), Draw<InteractionDiagram>(40), To<InteractionDiagram>(Side.Bottom, 0.2718)]
public class InteractionOverviewDiagram : InteractionDiagram
{
    public InteractionOverviewDiagram(string name);

    public IReadOnlyList<string> Interactions { get; }
    public override string Purpose { get; }
}
