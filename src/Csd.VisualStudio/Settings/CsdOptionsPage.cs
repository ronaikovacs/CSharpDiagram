using System.ComponentModel;
using System.Runtime.InteropServices;
using Csd.Core.Contracts;
using Microsoft.VisualStudio.Shell;

namespace Csd.VisualStudio.Settings;

/// <summary>Tools → Options → CSD → General: the settings of VS Code's <c>csd.*</c> with the same defaults (T-0137).</summary>
[Guid("3d6f0b8e-2a71-4c5e-b9d4-6e0a8f1c2b53")]
[ComVisible(true)]
public sealed class CsdOptionsPage : DialogPage
{
    [Category("Edits")]
    [DisplayName("Type-level edge form")]
    [Description("Form of new type-level edge attributes: Generic writes Draw<T>(…) (C# 11+), String writes Draw(nameof(T), …).")]
    [DefaultValue(TypeLevelEdgeForm.Generic)]
    public TypeLevelEdgeForm TypeLevelEdgeForm { get; set; } = TypeLevelEdgeForm.Generic;

    [Category("Routes")]
    [DisplayName("Jog threshold")]
    [Description("Route segments shorter than this (diagram units) are removed when a route is written. While it is 4 and a grid is set, the grid size is used.")]
    [DefaultValue(CsdSettings.DefaultJogThreshold)]
    public double JogThreshold { get; set; } = CsdSettings.DefaultJogThreshold;

    [Category("Routes")]
    [DisplayName("Minimum stub")]
    [Description("Minimum length of a route's first segment (diagram units).")]
    [DefaultValue(CsdSettings.DefaultMinStub)]
    public double MinStub { get; set; } = CsdSettings.DefaultMinStub;

    [Category("Edits")]
    [DisplayName("Grid")]
    [Description("Snap positions and route bends to this grid (0 = off).")]
    [DefaultValue(0.0)]
    public double Grid { get; set; }

    public EditSettings ToEditSettings() => CsdSettings.ToEditSettings(TypeLevelEdgeForm, JogThreshold, MinStub, Grid);
}
