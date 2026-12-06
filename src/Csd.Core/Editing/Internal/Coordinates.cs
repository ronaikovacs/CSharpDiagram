using System.Globalization;

namespace Csd.Core.Editing.Internal;

/// <summary>Numbers as the format stores them (diagram-contract 5.1): whole units, snapped to the grid if one is set.</summary>
internal static class Coordinates
{
    private const double Limit = 1_000_000;

    public static int Whole(double value, double? grid = null)
    {
        // Whole units must fit an int; anything beyond a million units is no diagram coordinate.
        if (!double.IsFinite(value) || Math.Abs(value) > Limit)
        {
            throw EditFailure.Invalid($"Coordinates must be finite numbers within ±{Limit}.");
        }

        var snapped = grid is > 0 ? Math.Round(value / grid.Value, MidpointRounding.AwayFromZero) * grid.Value : value;
        return (int)Math.Round(snapped, MidpointRounding.AwayFromZero);
    }

    /// <summary>A fraction such as an anchor position: at most three decimals, invariant culture.</summary>
    public static string Fraction(double value) => Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture);

    public static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
