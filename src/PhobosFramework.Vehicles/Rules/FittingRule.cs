using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a fitting on one part of several is worth, and who may do the work, game-free (vehicle tuning and upgrades; agent rule). Each of
/// a role's parts gives its root of the listed factor, so fitting all of them gives exactly that factor whatever the number of parts.
/// </summary>
public static class FittingRule
{
    /// <summary>
    /// Which fitting a vehicle's logbook last says was put on a part (Framework 0.444.0: the radios a wrong hit weight cost), read from the
    /// latest entry back: its index in <paramref name="fitted"/>, <see cref="TakenOff"/> when the last thing done was taking one off, or
    /// <see cref="NotLogged"/>. Each text is how an entry of that work begins; the two lists go together, a fitting to a place.
    /// </summary>
    public static int LastLogged(IReadOnlyList<string> entries, IReadOnlyList<string> fitted, IReadOnlyList<string> removed)
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            string entry = entries[i];
            if (string.IsNullOrEmpty(entry)) continue;
            for (int f = 0; f < fitted.Count; f++)
            {
                if (entry.StartsWith(removed[f], StringComparison.Ordinal)) return TakenOff;
                if (entry.StartsWith(fitted[f], StringComparison.Ordinal)) return f;
            }
        }
        return NotLogged;
    }

    public const int NotLogged = -1;
    public const int TakenOff = -2;

    /// <summary>The factor one fitted part gives, among this many parts of its role.</summary>
    public static double PartShare(double factor, int partsOfRole)
    {
        if (factor <= 0) return 0;
        return partsOfRole <= 1 ? factor : Math.Pow(factor, 1.0 / partsOfRole);
    }

    /// <summary>
    /// How many of a fitting's parts count towards its effect (Framework 0.246.0, a matched set: owner, 23 Nov 2026, an aircraft's
    /// re-engining fitted to both engines together). An ordinary fitting counts every part that carries it; a matched set counts none of
    /// them until every part of its roles does, so a twin-engined jet never flies with one engine stronger than the other.
    /// </summary>
    public static int PartsCounted(int fittedParts, int partsOfRole, bool matchedSet) =>
        fittedParts <= 0 ? 0 : matchedSet && fittedParts < partsOfRole ? 0 : fittedParts;

    /// <summary>A mechanic at or above the job's minimum skill always succeeds; one below it may not try (owner: no random failure).</summary>
    public static bool SkilledEnough(int skill, int minimum) => skill >= minimum;

    /// <summary>What a grade adds to a part's maximum health (negative for a poorer part): health is additive, so this is the difference.</summary>
    public static double GradeHealthModifier(double baseHealth, double healthFactor) => baseHealth * (healthFactor - 1);

    /// <summary>How severe a fault a hit gives a part of this grade.</summary>
    public static double FaultSeverity(double severity, double faultFactor) => severity * faultFactor;

    /// <summary>The fuel a tuned engine burns per hour beyond what Vehicle Framework already burned at this share of its rate.</summary>
    public static double TunedFuelShare(double modelShare, double factor) => modelShare * factor;

    /// <summary>
    /// What extra tanks add to a vehicle's fuel capacity (the long range family, Framework 0.103.0): the capacity it has without them, times
    /// the tanks' factor less one. Capacity is additive in Vehicle Framework, so this is the difference, as a grade's health is. Below nothing
    /// for a factor under one (Framework 0.977.0: foam takes some of the tank's room). Nothing for a vehicle with no tank, or for a factor that
    /// would leave it none.
    /// </summary>
    public static double FuelCapacityOffset(double capacityWithout, double factor) =>
        capacityWithout <= 0 || factor <= 0 ? 0 : capacityWithout * (factor - 1);

    /// <summary>The fuel left above a tank's capacity once a tank comes off (never below nothing).</summary>
    public static double FuelAbove(double fuel, double capacity) => Math.Max(0, fuel - Math.Max(0, capacity));

    /// <summary>Of the fuel above capacity, the whole units a mechanic drains into containers; the fraction left over is lost in the
    /// draining (a simplification: the game counts fuel in whole items).</summary>
    public static int WholeUnits(double amount) => amount <= 0 ? 0 : (int)Math.Floor(amount + 1e-6);

    /// <summary>
    /// Wear left after one more part of a role is renewed (owner's test of 13 Nov 2026: new tyres left the tread as worn as before). A vehicle
    /// keeps one wear figure for all its wheels, the average; parts already renewed count as unworn, so the wear sits on the others. Renewing
    /// one of the <paramref name="notYetRenewed"/> parts takes away its share: 4 wheels in turn leave 3/4, 2/4, 1/4 and none of the wear.
    /// A simplification: it assumes the wear was even across the parts when the first was renewed.
    /// </summary>
    public static double WearAfterRenewing(double wear, int notYetRenewed) =>
        notYetRenewed <= 1 ? 0 : Math.Max(0, wear) * (notYetRenewed - 1) / notYetRenewed;

    /// <summary>
    /// How many units of a fixed voltage a vehicle's electrical system takes in series (Framework 0.333.0, the house battery: the owner's
    /// card of 27 Nov 2026, "two batteries" on a 24-volt vehicle). Two 12-volt batteries make a 24-volt bank of the same ampere-hours and
    /// twice the energy, so a 24-volt truck pays for, carries and gets back two. Never fewer than one; a unit of no stated voltage is one.
    /// </summary>
    public static int UnitsInSeries(double systemVolts, double unitVolts) =>
        unitVolts <= 0 || systemVolts <= unitVolts ? 1 : Math.Max(1, (int)Math.Round(systemVolts / unitVolts));

    /// <summary>
    /// How many units of a fitting each of <paramref name="parts"/> fuel tanks takes, when one unit covers <paramref name="unitFuel"/> of fuel
    /// (Framework 0.977.0: a pack of foam, a sheet of liner): the vehicle's fuel shared by its tanks, rounded up. Never fewer than one.
    /// </summary>
    public static int UnitsForFuel(double fuelCapacity, double unitFuel, int parts) =>
        unitFuel <= 0 || fuelCapacity <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(fuelCapacity / Math.Max(1, parts) / unitFuel - 1e-6));

    /// <summary>
    /// The share a fitting takes over from the kits it was made from (Framework 0.333.0: a house battery's charge travels with the
    /// battery). Several kits in series charge and discharge together, so the bank holds their average; with no kit read (a fitting
    /// given by a dev action or an older save) it holds <paramref name="fallback"/>. Always between nothing and full.
    /// </summary>
    /// <summary>
    /// A store kept as a share of its capacity, after a fitting changes the capacity (Framework 0.344.0, the fittings audit: a deep-cycle
    /// battery fitted to a half-charged truck came up half-full of the bigger battery, a free top-up). The amount held stays: the share
    /// times the old capacity over the new, never above full, so a smaller capacity loses what no longer fits. Unchanged when either
    /// capacity is unknown.
    /// </summary>
    public static double ShareAfterCapacityChange(double share, double oldCapacity, double newCapacity)
    {
        if (oldCapacity <= 0 || newCapacity <= 0) return share;
        return Math.Clamp(share * oldCapacity / newCapacity, 0, 1);
    }

    public static double CarriedShare(System.Collections.Generic.IReadOnlyList<double> kitShares, double fallback)
    {
        if (kitShares.Count == 0) return Math.Clamp(fallback, 0, 1);
        double sum = 0;
        for (int i = 0; i < kitShares.Count; i++) sum += Math.Clamp(kitShares[i], 0, 1);
        return sum / kitShares.Count;
    }
}
