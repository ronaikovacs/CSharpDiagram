using Csd.Core.Contracts;
using Csd.VisualStudio.Settings;

namespace Csd.VisualStudio.Tests;

/// <summary>The same mapping as packages/vscode/src/settings.ts (T-0137).</summary>
public sealed class CsdSettingsTests
{
    [Fact]
    public void Defaults_equal_VS_Code()
    {
        Assert.Equal(new EditSettings(TypeLevelEdgeForm.Generic, 4, 10), CsdSettings.ToEditSettings(TypeLevelEdgeForm.Generic, 4, 10, 0));
    }

    [Fact]
    public void A_grid_is_sent_and_the_default_jog_threshold_follows_it()
    {
        Assert.Equal(new EditSettings(TypeLevelEdgeForm.Generic, 8, 10, 8), CsdSettings.ToEditSettings(TypeLevelEdgeForm.Generic, 4, 10, 8));
    }

    [Fact]
    public void A_changed_jog_threshold_wins_over_the_grid()
    {
        Assert.Equal(new EditSettings(TypeLevelEdgeForm.String, 2, 6, 8), CsdSettings.ToEditSettings(TypeLevelEdgeForm.String, 2, 6, 8));
    }

    [Fact]
    public void The_string_form_is_passed_on()
    {
        Assert.Equal(TypeLevelEdgeForm.String, CsdSettings.ToEditSettings(TypeLevelEdgeForm.String, 4, 10, 0).TypeLevelEdgeForm);
    }

    [Fact]
    public void An_invalid_jog_threshold_with_a_grid_falls_back_to_the_default()
    {
        Assert.Equal(new EditSettings(TypeLevelEdgeForm.Generic, 4, 10, 8), CsdSettings.ToEditSettings(TypeLevelEdgeForm.Generic, -2, 10, 8));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-3)]
    public void An_invalid_grid_alone_means_no_grid(double grid)
    {
        Assert.Equal(new EditSettings(TypeLevelEdgeForm.Generic, 5, 12), CsdSettings.ToEditSettings(TypeLevelEdgeForm.Generic, 5, 12, grid));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Invalid_numbers_fall_back_to_the_defaults(double bad)
    {
        Assert.Equal(new EditSettings(TypeLevelEdgeForm.Generic, 4, 10), CsdSettings.ToEditSettings(TypeLevelEdgeForm.Generic, bad, bad, bad));
    }
}
