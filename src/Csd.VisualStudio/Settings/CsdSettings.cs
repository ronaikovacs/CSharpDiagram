using Csd.Core.Contracts;

namespace Csd.VisualStudio.Settings;

/// <summary>
/// The four <c>csd.*</c> settings of VS Code, mapped to <see cref="EditSettings"/> as <c>packages/vscode/src/settings.ts</c> does (T-0137).
/// The route jog threshold follows the grid while it is at its default (D-211: an options page cannot tell "unchanged").
/// </summary>
public static class CsdSettings
{
    public const double DefaultJogThreshold = 4;
    public const double DefaultMinStub = 10;

    public static EditSettings ToEditSettings(TypeLevelEdgeForm form, double jogThreshold, double minStub, double grid)
    {
        double? snap = IsNonNegative(grid) && grid > 0 ? grid : null;
        var jog = snap is { } g && jogThreshold == DefaultJogThreshold ? g : IsNonNegative(jogThreshold) ? jogThreshold : DefaultJogThreshold;
        return new EditSettings(form, jog, IsNonNegative(minStub) ? minStub : DefaultMinStub, snap);
    }

    private static bool IsNonNegative(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0;
}
