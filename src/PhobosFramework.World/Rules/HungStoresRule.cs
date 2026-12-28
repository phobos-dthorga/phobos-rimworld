using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>Where a station is: inside a bay with a door, under a wing, or under the body.</summary>
public enum StationPlace { Bay, Wing, Centreline }

/// <summary>Whether a store goes on a station, and if not, why.</summary>
public enum StoreFit { Fits, WrongKind, OutsideOnly, TooHeavy }

/// <summary>What hangs on one station: how many, what each weighs, and what each does to the aircraft while it hangs in the open.</summary>
public readonly record struct HungStore(StationPlace Place, int Count, double KilogramsEach, double SquareMetresEach, double LossEach);

/// <summary>What everything aboard comes to: the weight, how much plainer it makes the aircraft to a radar, and the share of its reach it costs.</summary>
public readonly record struct StoresSum(double Kilograms, double OutsideSquareMetres, double OutsideLoss);

/// <summary>Where a station lies from the aircraft's middle: how far to the right (below 0 to the left) and how far ahead, cells.</summary>
public readonly record struct StationSpot(StationPlace Place, double Aside, double Along);

/// <summary>
/// The stations of an aircraft and what hangs there (Framework 0.929.0; docs/development/vehicle-f35b-stores.md, JW1 to JW16), game-free, with tests:
/// what fits where, what it all weighs and costs in the open, the order things leave in, how long hanging one takes, and what one that falls does.
/// Every figure not taken from a source is authored and said so.
/// </summary>
public static class HungStoresRule
{
    /// <summary>Hanging or taking off one store: a fixed part, and more with its weight [authored: a 230 kg bomb a quarter of an hour, a 925 kg one
    /// about forty minutes, as one person with a hoist].</summary>
    public const double FitTicksFixed = 250, FitTicksPerKilogram = 1.5;

    /// <summary>The share of what a hit takes from the part above that the thing hanging there takes too [authored].</summary>
    public const double HitShare = 0.5;

    /// <summary>
    /// Whether <paramref name="count"/> of a store go on a station: of a kind the station takes, one that goes inside where the station is inside, and
    /// no heavier together than the station holds.
    /// </summary>
    public static StoreFit Fit(StationPlace place, double mostKg, bool kindTaken, double kilogramsEach, int count, bool outsideOnly) =>
        !kindTaken ? StoreFit.WrongKind
        : outsideOnly && place == StationPlace.Bay ? StoreFit.OutsideOnly
        : kilogramsEach * Math.Max(1, count) > mostKg + 0.5 ? StoreFit.TooHeavy : StoreFit.Fits;

    /// <summary>How many of a store a station takes: as many as its own rack holds, as far as the station's weight allows.</summary>
    public static int MostThere(double mostKg, double kilogramsEach, int perStation) =>
        kilogramsEach <= 0 ? Math.Max(0, perStation) : Math.Max(0, Math.Min(perStation, (int)Math.Floor((mostKg + 0.5) / kilogramsEach)));

    /// <summary>How long hanging or taking off one thing takes, ticks.</summary>
    public static int FitTicks(double kilograms) => (int)Math.Round(FitTicksFixed + FitTicksPerKilogram * Math.Max(0, kilograms));

    /// <summary>Everything aboard together. What is inside a bay is weight and nothing else while its door is shut.</summary>
    public static StoresSum Sum(IEnumerable<HungStore> aboard)
    {
        double kilograms = 0, squareMetres = 0, loss = 0;
        foreach (HungStore store in aboard)
        {
            if (store.Count <= 0) continue;
            kilograms += store.KilogramsEach * store.Count;
            if (store.Place == StationPlace.Bay) continue;
            squareMetres += store.SquareMetresEach * store.Count;
            loss += store.LossEach * store.Count;
        }
        return new StoresSum(kilograms, squareMetres, loss);
    }

    /// <summary>
    /// The order stations are emptied in: those in the open before the bays, so the aircraft is small and clean again the soonest; the furthest from
    /// the middle first; and left before right, so a pair leaves from both sides. The answer is the stations' numbers in the list given.
    /// </summary>
    public static List<int> EmptyingOrder(IReadOnlyList<StationSpot> stations)
    {
        var order = new List<int>(stations.Count);
        for (int i = 0; i < stations.Count; i++) order.Add(i);
        order.Sort((a, b) =>
        {
            StationSpot one = stations[a], other = stations[b];
            int by = (one.Place == StationPlace.Bay).CompareTo(other.Place == StationPlace.Bay);
            if (by == 0 && Math.Abs(Math.Abs(one.Aside) - Math.Abs(other.Aside)) > 0.01) by = Math.Abs(other.Aside).CompareTo(Math.Abs(one.Aside));
            if (by == 0 && Math.Abs(one.Along - other.Along) > 0.01) by = other.Along.CompareTo(one.Along);
            if (by == 0) by = one.Aside.CompareTo(other.Aside);
            return by != 0 ? by : a.CompareTo(b);
        });
        return order;
    }

    /// <summary>
    /// What a thing that falls unarmed does to what it lands on, in points of blunt damage: by the root of its weight, as a heavier thing is also
    /// blunter [authored: a 45 kg rail 23, a 460 kg bomb 53, a 925 kg one 71].
    /// </summary>
    public static int FallHarm(double kilograms) => (int)Math.Round(10 + 2 * Math.Sqrt(Math.Max(0, kilograms)));
}
