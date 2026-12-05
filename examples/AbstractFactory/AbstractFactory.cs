// Abstract Factory pattern example.
// Source for CSD conversion tests: interfaces, realizations, associations
// (one of them nullable), a constructor parameter and factory return types.

using System;

namespace Examples.AbstractFactory;

/// <summary>
/// The abstract factory interface declares a set of methods that return
/// different abstract products. These products are called a family and are
/// related by a high-level theme or concept. Products of one family are
/// usually able to collaborate among themselves. A family of products may
/// have several variants, but the products of one variant are incompatible
/// with the products of another variant.
/// </summary>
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
public class WinFactory : IGuiFactory
{
    public IButton CreateButton() => new WinButton();
    public ICheckbox CreateCheckbox() => new WinCheckbox();
}

/// <summary>
/// Each concrete factory has a corresponding product variant.
/// </summary>
public class MacFactory : IGuiFactory
{
    public IButton CreateButton() => new MacButton();
    public ICheckbox CreateCheckbox() => new MacCheckbox();
}

/// <summary>
/// Each distinct product of a product family should have a base interface.
/// All variants of the product must implement this interface.
/// </summary>
public interface IButton
{
    void Paint();
}

/// <summary>
/// Concrete products are created by corresponding concrete factories.
/// </summary>
public class WinButton : IButton
{
    /// <summary>Renders a button in Windows style.</summary>
    public void Paint() => Console.WriteLine("[Windows button]");
}

public class MacButton : IButton
{
    /// <summary>Renders a button in macOS style.</summary>
    public void Paint() => Console.WriteLine("(macOS button)");
}

/// <summary>
/// The base interface of another product. All products can interact with
/// each other, but proper interaction is possible only between products of
/// the same concrete variant.
/// </summary>
public interface ICheckbox
{
    void Paint();
}

public class WinCheckbox : ICheckbox
{
    /// <summary>Renders a checkbox in Windows style.</summary>
    public void Paint() => Console.WriteLine("[x] Windows checkbox");
}

public class MacCheckbox : ICheckbox
{
    /// <summary>Renders a checkbox in macOS style.</summary>
    public void Paint() => Console.WriteLine("(✓) macOS checkbox");
}

/// <summary>
/// The client code works with factories and products only through abstract
/// types: <see cref="IGuiFactory"/>, <see cref="IButton"/> and
/// <see cref="ICheckbox"/>. This lets you pass any factory or product
/// subclass to the client code without breaking it.
/// </summary>
public class Application
{
    private readonly IGuiFactory _factory;
    private IButton? _button;

    public Application(IGuiFactory factory)
    {
        _factory = factory;
    }

    public void CreateUI()
    {
        _button = _factory.CreateButton();
    }

    public void Paint()
    {
        _button?.Paint();
    }
}

/// <summary>Application settings read at startup.</summary>
public record AppConfig(string OS);

/// <summary>
/// The application picks the factory type depending on the current
/// configuration or environment settings and creates it at runtime
/// (usually at the initialization stage).
/// </summary>
public class ApplicationConfigurator
{
    public Application Main()
    {
        AppConfig config = ReadApplicationConfigFile();

        IGuiFactory factory = config.OS switch
        {
            "Windows" => new WinFactory(),
            "Mac" => new MacFactory(),
            _ => throw new Exception("Error! Unknown operating system."),
        };

        return new Application(factory);
    }

    private static AppConfig ReadApplicationConfigFile()
    {
        string os = OperatingSystem.IsMacOS() ? "Mac"
                  : OperatingSystem.IsWindows() ? "Windows"
                  : Environment.OSVersion.Platform.ToString();
        return new AppConfig(os);
    }
}
