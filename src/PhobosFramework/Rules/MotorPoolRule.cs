using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The sums of a town's kept motor pool (Framework 0.799.0; FA37, FA46 in docs/development/faction-attacks.md, slice fa-s4): how many of its lost
/// vehicles are back after a while, how many raider aircraft a town of so many people keeps, and how far one can strike. Game-free, with tests,
/// and no dice. Every figure is the caller's, from an authored rules Def [A].
/// </summary>
public static class MotorPoolRule
{
    /// <summary>
    /// How many of a pool's missing vehicles are back after <paramref name="ticksSince"/> since its clock last started (the first loss while none
    /// was missing, or the last one that came back): one each <paramref name="replaceTicks"/>, never more than are missing. None with no clock.
    /// </summary>
    public static int Back(int missing, int ticksSince, int replaceTicks)
    {
        if (missing <= 0 || ticksSince <= 0 || replaceTicks <= 0) return 0;
        return Math.Min(missing, ticksSince / replaceTicks);
    }

    /// <summary>The most a vehicle may cost to take another's place (Framework 0.856.0): what the town's budget leaves once its other vehicles are
    /// counted, and never less than the old one cost. So replacing and trading never make a pool worth more than its budget, or than it was.</summary>
    public static double Room(double budget, double othersCost, double oldCost) => Math.Max(oldCost, budget - othersCost);

    /// <summary>The raider aircraft a town keeps: one for each <paramref name="peoplePerAircraft"/> of its people, at most <paramref name="most"/>.
    /// None with no figure.</summary>
    public static int Aircraft(int people, int peoplePerAircraft, int most)
    {
        if (people <= 0 || peoplePerAircraft <= 0 || most <= 0) return 0;
        return Math.Min(most, people / peoplePerAircraft);
    }

    /// <summary>How far, in tiles, an aircraft can strike from its town and come back: half of what a full tank flies, and no farther than a
    /// fixed limit its maker gives (0 or less for none).</summary>
    public static double StrikeReach(double fullTankTiles, double fixedLimitTiles)
    {
        if (double.IsNaN(fullTankTiles) || fullTankTiles <= 0) return 0;
        double reach = fullTankTiles / 2.0;
        return fixedLimitTiles > 0 ? Math.Min(reach, fixedLimitTiles / 2.0) : reach;
    }

    /// <summary>Whether a target this many tiles away is within an aircraft's strike reach.</summary>
    public static bool InReach(double tiles, double reach) => !double.IsNaN(tiles) && !double.IsInfinity(tiles) && tiles >= 0 && tiles <= reach;
}
