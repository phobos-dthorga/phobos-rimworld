using System;

namespace Phobos.Framework.Rules;

// Framework 0.796.0 (docs/development/vehicle-excavator.md, "1. Quarry rock and load tippers", slice F2): how a machine quarries a marked rock face
// and what it may swing into a truck beside it. Game-free, so a wheeled sister, a fixed crane or a next game can use it. The game side brings the
// ground's rate for the tool, the driver's pace, the machine's power to work, the tool's sharpness and the truck's room.
//
// The figures that are the game's own: a miner's pick hits natural rock for 80 every 100 ticks at a mining speed of 1, and anything else for 40
// (read in its JobDriver_Mine, 19 Dec 2026), and a cell's yield follows the miner's own mining yield as the damage goes in (its Mineable). The
// machine's loss is the owner's choice (card of 18 Dec 2026, "The driver's, with a machine loss"); its figure, 0.9, is the agent's [A]: a bucket is
// less careful than a pick. Lifting is the balance rule's (ISO 10567, BalanceRule), read here for the first time.

/// <summary>How a machine quarries a rock face and loads a truck beside it, game-free (Framework 0.796.0, slice F2 of the Fossor).</summary>
public static class QuarryRule
{
    /// <summary>A pick's damage a tick on natural rock at a mining speed of 1: the game's 80 every 100 ticks.</summary>
    public const double PickDamagePerTickNaturalRock = 0.8;

    /// <summary>A pick's damage a tick on anything else mineable (a wall of blocks, a ruin's): the game's 40 every 100 ticks.</summary>
    public const double PickDamagePerTickOther = 0.4;

    /// <summary>The share of the driver's own mining yield a machine keeps: the owner's choice of a machine loss, at the agent's 0.9 [A].</summary>
    public const double MachineYieldShare = 0.9;

    /// <summary>
    /// The mining damage a machine does to a rock face over this many ticks: an ordinary miner's, times the tool's rate on this ground (5 for a
    /// breaker in granite), the driver's pace (a mining speed, 1 for an ordinary hand), its power to work (0 to 1) and its tool's sharpness (0 to 1).
    /// Never negative: no ticks, no rate or no power is no damage.
    /// </summary>
    public static double MiningDamage(double ticks, double groundRate, double driverPace, double powerToWork, double sharpness, bool naturalRock)
    {
        if (ticks <= 0 || groundRate <= 0 || driverPace <= 0 || powerToWork <= 0 || sharpness <= 0) return 0;
        double perTick = naturalRock ? PickDamagePerTickNaturalRock : PickDamagePerTickOther;
        return perTick * ticks * groundRate * driverPace * Math.Min(1, powerToWork) * Math.Min(1, sharpness);
    }

    /// <summary>
    /// What a blow puts towards the cell's yield, in the game's own terms (damage that the miner's mining yield then scales): the blow, no more
    /// than the face has left, times the machine's share. The game reads it as a share of the face's whole health, so a face taken down by a
    /// machine yields 0.9 of what its driver would have got with a pick.
    /// </summary>
    public static double YieldDamage(double blow, double hitPointsLeft, double share = MachineYieldShare) =>
        blow <= 0 || hitPointsLeft <= 0 ? 0 : Math.Min(blow, hitPointsLeft) * Math.Clamp(share, 0, 1);

    /// <summary>Whether this blow takes the face down: it is at least what the face has left.</summary>
    public static bool Finishes(double blow, double hitPointsLeft) => blow > 0 && blow >= hitPointsLeft;

    /// <summary>How far round from its tracks' front the house points, 0 to 180 degrees, for the balance rule's direction.</summary>
    public static double DegreesFromFront(double houseHeading, double trackHeading) => Math.Abs(DigRule.Difference(trackHeading, houseHeading));

    /// <summary>
    /// How firm the ground under the machine is, for the balance rule (1 firm; less lets its edge sink): read from how hard the ground is to cross
    /// [A]. Firm up to a cost of 10 (soil, gravel, a floor), 0.8 from a cost of 40 (mud, marsh), between them by a straight line.
    /// </summary>
    public static double Firmness(double pathCost)
    {
        const double firmTo = 10, softFrom = 40, softest = 0.8;
        if (pathCost <= firmTo) return 1;
        if (pathCost >= softFrom) return softest;
        return 1 - (1 - softest) * (pathCost - firmTo) / (softFrom - firmTo);
    }

    /// <summary>
    /// What the arm may lift at this reach and direction, in kilograms, beyond its own tool: the balance rule's safe load, less the tool's mass.
    /// Nothing where the tool alone is past the chart.
    /// </summary>
    public static double SafeLiftKilograms(BalanceSpec spec, double reachMetres, double degreesFromFront, double toolKilograms, double firmness = 1,
        double gravity = 1)
    {
        double safe = BalanceRule.SafeLoad(spec, reachMetres, degreesFromFront, firmness, gravity) * 1000;
        return Math.Max(0, safe - Math.Max(0, toolKilograms));
    }

    /// <summary>What the arm may do with this bucketful at this reach: the tool and its load together against the chart.</summary>
    public static BalanceVerdict Judge(BalanceSpec spec, double reachMetres, double degreesFromFront, double toolKilograms, double loadKilograms,
        double firmness = 1, double gravity = 1)
    {
        double safe = BalanceRule.SafeLoad(spec, reachMetres, degreesFromFront, firmness, gravity);
        return BalanceRule.Judge((Math.Max(0, toolKilograms) + Math.Max(0, loadKilograms)) / 1000, safe);
    }

    /// <summary>
    /// How many of a fresh yield go into the truck: as many as the arm's safe lift and the truck's room allow, whichever is fewer (the Talus's
    /// own grab rule, <see cref="GrabRule.CountForLift"/>). The rest stays where it fell.
    /// </summary>
    public static int CountIntoTruck(int stackCount, double unitKilograms, double safeLiftKilograms, double truckRoomKilograms) =>
        GrabRule.CountForLift(stackCount, unitKilograms, safeLiftKilograms, truckRoomKilograms);
}
