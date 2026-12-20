using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// When building lamps are lit and how many a tall mast carries, game-free (Framework 0.811.0, slice fx-s2 of docs/development/more-effects.md).
/// Tall structures are lit red at night so aircraft see them, with lights part way up the tallest as well [C: ICAO Annex 14 and national rules
/// differ in detail; spacing intermediate levels at no more than about 45 m is the common figure]. The threshold, 30 m, is the owner's card
/// fx-mast-height [O]; the rest are authored [A].
/// </summary>
public static class BuildingLampRule
{
    /// <summary>The height from which a mast carries obstruction lights, metres (the owner's card fx-mast-height: "30 m and taller").</summary>
    public const double ObstructionFromMetres = 30;

    /// <summary>The most height one level of lights covers, metres [C, a simplification]: a taller mast has another level part way up.</summary>
    public const double LevelSpacingMetres = 45;

    /// <summary>
    /// How many levels of red lights a mast of <paramref name="heightMetres"/> carries: none below <paramref name="fromMetres"/>, one at its top,
    /// and one more for each further <paramref name="spacingMetres"/> (30 m and 45 m one, 60 m two, 100 m three).
    /// </summary>
    public static int ObstructionLevels(double heightMetres, double fromMetres = ObstructionFromMetres, double spacingMetres = LevelSpacingMetres)
    {
        if (double.IsNaN(heightMetres) || heightMetres < fromMetres || spacingMetres <= 0) return 0;
        return Math.Max(1, (int)Math.Ceiling(heightMetres / spacingMetres - 1e-9));
    }

    /// <summary>
    /// The share of a mast's drawn height at which level <paramref name="level"/> of <paramref name="levels"/> stands, 0 at its foot and 1 at its
    /// top: the top level first, the rest spaced evenly below it.
    /// </summary>
    public static double LevelShare(int level, int levels)
    {
        if (levels <= 1) return 1;
        return 1.0 - level / (double)levels;
    }

    /// <summary>
    /// Whether obstruction lights burn now: in the dark (the sky's light below <paramref name="darkBelow"/>, 0 to 1) or in weather that cuts
    /// sight (its sight factor below <paramref name="foggyBelow"/>, 1 for clear air).
    /// </summary>
    public static bool ObstructionLit(double skyLight, double sight, double darkBelow, double foggyBelow) =>
        skyLight < darkBelow || sight < foggyBelow;

    /// <summary>
    /// Where in its turn beacon <paramref name="index"/> of <paramref name="count"/> starts, 0 to 1: spread evenly, so two beacons on one building
    /// flash in turn rather than together, as turning beacons fitted apart seldom keep step.
    /// </summary>
    public static double BeaconPhase(int index, int count) => count <= 1 ? 0 : (index % count) / (double)count;
}
