// Abstract Factory pattern example, as a .csd (format version 0.1).
// Model generated from AbstractFactory.cs (6.1); layout and metadata added by hand.

using Csd;
using System;

[diagram: Version("0.1"), Title("Abstract Factory"), Include("Examples.AbstractFactory.*")]
[diagram: Note("Win* and Mac* classes form two product variants.\nOnly products of the same variant work together.", 900, 640)]

namespace Examples.AbstractFactory;

// ── Abstract factory and concrete factories ─────────────────────────────

/// <summary>
/// The abstract factory interface declares a set of methods that return
/// different abstract products. These products are called a family and are
/// related by a high-level theme or concept. Products of one family are
/// usually able to collaborate among themselves. A family of products may
/// have several variants, but the products of one variant are incompatible
/// with the products of another variant.
/// </summary>
[Position(520, 40)]
[Note("Abstract factory", 230, 0)]
[ShowDependencies(DependencySource.ReturnType)]      // IGuiFactory → IButton, ICheckbox
public interface IGuiFactory
{
    IButton CreateButton();
    ICheckbox CreateCheckbox();
}

/// <summary>
/// Concrete factories produce a family of products that belong to a single
/// variant. The factory guarantees that the resulting products are
/// compatible. Signatures of the concrete factory's methods return an
/// abstract product, while inside the method a concrete product is
/// instantiated.
/// </summary>
[Position(420, 240), Color("aliceblue")]
[From<IGuiFactory>(Side.Top), Draw<IGuiFactory>(30)]
public class WinFactory : IGuiFactory
{
    public IButton CreateButton();
    public ICheckbox CreateCheckbox();
}

/// <summary>
/// Each concrete factory has a corresponding product variant.
/// </summary>
[Position(660, 240), Color("honeydew")]
[From<IGuiFactory>(Side.Top), Draw<IGuiFactory>(30)]
public class MacFactory : IGuiFactory
{
    public IButton CreateButton();
    public ICheckbox CreateCheckbox();
}

// ── Products ────────────────────────────────────────────────────────────

/// <summary>
/// Each distinct product of a product family should have a base interface.
/// All variants of the product must implement this interface.
/// </summary>
[Position(1000, 40)]
public interface IButton
{
    void Paint();
}

/// <summary>
/// Concrete products are created by corresponding concrete factories.
/// </summary>
[Position(900, 200), Color("aliceblue")]
public class WinButton : IButton
{
    /// <summary>Renders a button in Windows style.</summary>
    public void Paint();
}

[Position(1100, 200), Color("honeydew")]
public class MacButton : IButton
{
    /// <summary>Renders a button in macOS style.</summary>
    public void Paint();
}

/// <summary>
/// The base interface of another product. All products can interact with
/// each other, but proper interaction is possible only between products of
/// the same concrete variant.
/// </summary>
[Position(1000, 380)]
public interface ICheckbox
{
    void Paint();
}

[Position(900, 540), Color("aliceblue")]
[From<ICheckbox>(Side.Top, 0.5), To<ICheckbox>(Side.Bottom, 0.3)]
public class WinCheckbox : ICheckbox
{
    /// <summary>Renders a checkbox in Windows style.</summary>
    public void Paint();
}

[Position(1100, 540), Color("honeydew")]
[From<ICheckbox>(Side.Top, 0.5), To<ICheckbox>(Side.Bottom, 0.7)]
public class MacCheckbox : ICheckbox
{
    /// <summary>Renders a checkbox in macOS style.</summary>
    public void Paint();
}

// ── Client ──────────────────────────────────────────────────────────────

/// <summary>
/// The client code works with factories and products only through abstract
/// types: <see cref="IGuiFactory"/>, <see cref="IButton"/> and
/// <see cref="ICheckbox"/>. This lets you pass any factory or product
/// subclass to the client code without breaking it.
/// </summary>
[Position(40, 40), Size(260, 160)]
[Note("Client: knows only the abstract types", 0, 180)]
public class Application
{
    [Label("factory", -20, -12)]
    private readonly IGuiFactory _factory;

    [Aggregation, From(Side.Top), Draw(20, 760)]       // passes above IGuiFactory to IButton
    private IButton? _button;

    public Application(IGuiFactory factory);
    public void CreateUI();
    public void Paint();
}

/// <summary>Application settings read at startup.</summary>
[Position(40, 520), Collapsed]
public record AppConfig
{
    public string OS { get; init; }

    public AppConfig(string OS);
}

/// <summary>
/// The application picks the factory type depending on the current
/// configuration or environment settings and creates it at runtime
/// (usually at the initialization stage).
/// </summary>
[Position(40, 300)]
[ShowDependencies(DependencySource.ReturnType)]      // → Application, AppConfig
[From<Application>(Side.Right), Draw<Application>(30, -140)]   // goes around the note below Application
public class ApplicationConfigurator
{
    public Application Main();
    private static AppConfig ReadApplicationConfigFile();
}
