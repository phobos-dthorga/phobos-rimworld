using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Which way the weather comes from, game-free (Framework 0.528.0; docs/development/radio-mail-answers.md, MA33): the prevailing wind by latitude, as the planet's three
/// cells of air give it on Earth: easterly trade winds within 30° of the equator, westerlies to 60°, and easterlies again nearer the poles. **A simplification**: no season,
/// no land and sea, no storm swings it; a place's real wind on a given day may come from anywhere. The game has no wind on its world map to go by, and a map's own wind (MapWind) is the wind at the ground, which wanders; weather comes with the belt above it.
/// </summary>
public static class PrevailingWindRule
{
    /// <summary>Where the trades give way to the westerlies, and the westerlies to the polar easterlies, in degrees of latitude.</summary>
    public const double TradesTo = 30, WesterliesTo = 60;

    /// <summary>The bearing the prevailing wind blows from at a latitude, degrees clockwise from north: 90 (from the east) or 270 (from the west).</summary>
    public static double PrevailingFrom(double latitude)
    {
        double away = Math.Abs(latitude);
        return away >= TradesTo && away < WesterliesTo ? 270 : 90;
    }

    /// <summary>How much a place at <paramref name="bearingTo"/> lies upwind, 0 (across the wind or downwind) to 1 (straight upwind): the cosine of the angle between.</summary>
    public static double Upwind(double bearingTo, double windFrom) => Math.Max(0, Math.Cos((bearingTo - windFrom) * Math.PI / 180));

    /// <summary>How much a place at <paramref name="bearingTo"/> lies downwind, 0 to 1.</summary>
    public static double Downwind(double bearingTo, double windFrom) => Upwind(bearingTo, windFrom + 180);
}
