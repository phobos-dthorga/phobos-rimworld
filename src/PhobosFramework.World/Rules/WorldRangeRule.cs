using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How far an aircraft flies on its fuel, from what it weighs (D'thorga Framework 0.928.0, slice f35-s3.1; docs/development/vehicle-f35b-stores.md,
/// "What the page showed", finding 5): Breguet's range sum. The fuel burnt over a kilometre is in proportion to the weight at that moment, so a
/// laden aircraft burns more and an emptying tank stretches the rest. One constant per aircraft, in kilometres, holds its cruise speed, its
/// wings and its engine together; what hangs outside takes a share more for every kilometre. Game-free. The F-35B's true constant is worked out
/// from her published combat radius, and every case of her record's table is a test; her Def multiplies it, as the whole fleet's reach is stretched.
/// </summary>
public static class WorldRangeRule
{
    /// <summary>The step a "least fuel" answer goes up in, kilograms (authored: a pump's round figure).</summary>
    public const double FuelStepKg = 125;

    /// <summary>The kilograms burnt over a distance by an aircraft weighing <paramref name="weightKg"/> as it sets out.</summary>
    /// <param name="loss">The share more it burns for what hangs outside; 0 for none.</param>
    public static double Burnt(double weightKg, double kilometres, double constantKm, double loss = 0) =>
        weightKg <= 0 || constantKm <= 0 ? 0 : weightKg * (1 - Math.Exp(-Math.Max(0, kilometres) * (1 + Math.Max(0, loss)) / constantKm));

    /// <summary>The kilometres it flies one way on so much fuel, burnt to the last drop.</summary>
    public static double Reach(double weightKg, double fuelKg, double constantKm, double loss = 0)
    {
        if (weightKg <= 0 || fuelKg <= 0 || constantKm <= 0) return 0;
        double left = Math.Max(1e-6, 1 - fuelKg / weightKg);
        return -constantKm * Math.Log(left) / (1 + Math.Max(0, loss));
    }

    /// <summary>The kilometres it can go out and come back from with a margin in hand, everything brought home: what is burnt is the fuel over
    /// the margin (1.15 keeps 15% of it back).</summary>
    public static double OutAndBack(double weightKg, double fuelKg, double constantKm, double loss, double margin) =>
        Reach(weightKg, fuelKg / Math.Max(1, margin), constantKm, loss) / 2;

    /// <summary>What it weighs at home again, having flown out, let go of <paramref name="releasedKg"/> there and flown back, which may cost less
    /// for having less outside.</summary>
    public static double HomeKg(double weightKg, double kilometres, double constantKm, double lossOut, double releasedKg = 0, double? lossBack = null)
    {
        double there = weightKg - Burnt(weightKg, kilometres, constantKm, lossOut) - Math.Max(0, releasedKg);
        return there - Burnt(there, kilometres, constantKm, lossBack ?? lossOut);
    }

    /// <summary>The least fuel that flies out and back with the margin in hand, in steps; NaN where a full tank does not.</summary>
    /// <param name="dryKg">What it weighs with nothing in the tank.</param>
    public static double LeastFuel(double dryKg, double kilometres, double constantKm, double loss, double margin, double tankKg, double stepKg = FuelStepKg)
    {
        if (kilometres <= 0) return 0;
        double step = Math.Max(1, stepKg);
        for (double fuel = Math.Min(step, tankKg); fuel > 0; fuel = Math.Min(fuel + step, tankKg))
        {
            if (OutAndBack(dryKg + fuel, fuel, constantKm, loss, margin) >= kilometres) return fuel;
            if (fuel >= tankKg) break;
        }
        return double.NaN;
    }

    /// <summary>
    /// What the game's own burn between tiles is multiplied by for an aircraft at this weight now. The game burns one fixed amount a tile; this
    /// makes it the range sum's for that moment, and asked again as the tank empties it follows the whole curve. 1 where nothing can be worked out.
    /// </summary>
    /// <param name="unitsPerTile">What the game burns for a tile as the design is written, in its fuel's own units.</param>
    public static double FuelFactor(double weightKg, double loss, double constantKm, double kgPerUnit, double unitsPerTile,
        double kilometresPerTile = WorldScaleRule.KilometresPerTile) =>
        weightKg <= 0 || constantKm <= 0 || kgPerUnit <= 0 || unitsPerTile <= 0 ? 1
            : weightKg * kilometresPerTile * (1 + Math.Max(0, loss)) / constantKm / kgPerUnit / unitsPerTile;

    /// <summary>
    /// The kilograms a journey burns, given what it would burn were the weight never to fall: the straight-line answer the game works out from
    /// the burn of this moment. Always a little less than that, for the tank empties on the way.
    /// </summary>
    public static double Falling(double weightKg, double straightLineKg) =>
        weightKg <= 0 || straightLineKg <= 0 ? 0 : weightKg * (1 - Math.Exp(-straightLineKg / weightKg));

    /// <summary>The other way round: how many times further it flies on its fuel than the straight-line answer says.</summary>
    public static double Further(double weightKg, double fuelKg)
    {
        if (weightKg <= 0 || fuelKg <= 0) return 1;
        double share = Math.Min(1 - 1e-6, fuelKg / weightKg);
        return -Math.Log(1 - share) / share;
    }
}
