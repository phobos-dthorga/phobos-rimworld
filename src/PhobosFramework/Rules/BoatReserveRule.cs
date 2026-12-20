using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A boat's load, as her shedding reads it (SF6, SF7): its rank by charge, its rank by noise, and whether it may never go out while used.</summary>
/// <param name="Rank">1 comforts, 2 work, 3 speed above creep; 0 never shed by charge (what blows her ballast and starts her plant).</param>
/// <param name="QuietRank">Rig for quiet puts out every load with a quiet rank above nothing; 0 stays on.</param>
/// <param name="KeptWhileUsed">The air plant with anyone aboard, pumps while she floods: never out while <paramref name="InUse"/>.</param>
public readonly record struct BoatLoad(int Rank, int QuietRank = 0, bool KeptWhileUsed = false, bool InUse = false);

/// <summary>Why a load is out, if it is.</summary>
public enum LoadOut
{
    On,
    ShedForCharge,
    RiggedForQuiet,
}

/// <summary>
/// Her reserve from real batteries, shedding before flat, and rig for quiet, game-free (Framework 0.734.0; docs/development/submarine-finding-and-depth.md,
/// SF5 to SF7, built with her plant by the owner's answer to <c>sf-batteries-host</c>; docs/development/strategic-submarine-plant.md, SP13 to
/// SP17). The rank order is the shared rule on stored charge (<see cref="ChargeReserveRule"/>); this adds what a boat adds: speed by the cube,
/// charging only where her plant can breathe, and a second rank by noise.
/// </summary>
public static class BoatReserveRule
{
    /// <summary>Comforts: the galley, laundry, sauna, pool heating.</summary>
    public const int ComfortRank = 1;

    /// <summary>Work: benches, the active sonar set.</summary>
    public const int WorkRank = 2;

    /// <summary>Speed above creep.</summary>
    public const int SpeedRank = 3;

    /// <summary>How many ranks a boat sheds in.</summary>
    public const int Ranks = SpeedRank;

    /// <summary>
    /// What her motors draw at a share of her best speed: her best draw by the cube of the share [I: the usual rule for a hull's resistance,
    /// power going as speed cubed at these speeds; no source opened].
    /// </summary>
    public static double PropulsionWatts(double bestWatts, double speedShare)
    {
        double share = Math.Max(0.0, Math.Min(1.0, Clean(speedShare)));
        return Clean(bestWatts) * share * share * share;
    }

    /// <summary>Hours her charge lasts at her hotel load and her motors' draw, with what her plant gives taken off (none when it cannot run).</summary>
    public static double HoursLeft(double storedWattDays, double hotelWatts, double propulsionWatts, double plantWatts) =>
        PlantSumsRule.ChargeHours(storedWattDays, Clean(hotelWatts) + Clean(propulsionWatts), plantWatts);

    /// <summary>
    /// Whether her plant can run at this rung: a plant that needs no air anywhere; one that burns fuel only surfaced, or with her snorkel
    /// mast up at a rung that allows masts (SB24, by card "Yes, as real boats").
    /// </summary>
    public static bool PlantRuns(bool plantNeedsAir, bool surfaced, bool mastsAllowed, bool snorkelUp) =>
        !plantNeedsAir || surfaced || (mastsAllowed && snorkelUp);

    /// <summary>The indiscretion ratio [S: the real boats' measure]: the share of hours spent at periscope depth or surfaced charging.</summary>
    public static double Indiscretion(double hoursCharging, double hoursTotal) =>
        Clean(hoursTotal) <= 0.0 ? 0.0 : Math.Min(1.0, Clean(hoursCharging) / hoursTotal);

    /// <summary>How many ranks are out on this charge share: the shared rule, with a tenth kept back as the floor [A, the buildings' floor].</summary>
    public static int Depth(double chargeShare, bool charging, int previousDepth) =>
        ChargeReserveRule.Depth(chargeShare, MachineFloorShare, Ranks, previousDepth, charging);

    /// <summary>The share of a full charge kept back for what is never shed [A: as buildings keep, a tenth].</summary>
    public const double MachineFloorShare = 0.1;

    /// <summary>Whether a load is out, and why: rig for quiet first, then charge; never one kept while in use.</summary>
    public static LoadOut Out(BoatLoad load, int depth, bool quiet)
    {
        if (load.KeptWhileUsed && load.InUse) return LoadOut.On;
        if (quiet && load.QuietRank > 0) return LoadOut.RiggedForQuiet;
        return ChargeReserveRule.IsOut(load.Rank, depth) ? LoadOut.ShedForCharge : LoadOut.On;
    }

    /// <summary>The most of her best speed she may ask for: creep when rigged for quiet or when speed is shed, else all of it.</summary>
    public static double SpeedCap(int depth, bool quiet, double creepShare) => SpeedCap(depth, quiet, creepShare, 0.0);

    /// <summary>
    /// The most of her best speed she may ask for, with what her plant keeps up by itself (Framework 0.837.0, SH22): creep when rigged for
    /// quiet; when speed is shed, creep or what her plant's spare output holds, whichever is more; else all of it.
    /// </summary>
    public static double SpeedCap(int depth, bool quiet, double creepShare, double sustainedShare)
    {
        double creep = Math.Max(0.0, Math.Min(1.0, Clean(creepShare)));
        if (quiet) return creep;
        if (!ChargeReserveRule.IsOut(SpeedRank, depth)) return 1.0;
        return Math.Max(creep, Math.Min(1.0, Clean(sustainedShare)));
    }

    /// <summary>
    /// The share of her best speed her plant keeps up with her batteries spared (SH22): the cube root of what it has over her hotel load, against
    /// her motors' best draw (the inverse of <see cref="PropulsionWatts"/>); none when it cannot run or has nothing spare.
    /// </summary>
    public static double SustainedShare(double plantWatts, double hotelWatts, double bestWatts)
    {
        double spare = Clean(plantWatts) - Clean(hotelWatts);
        if (spare <= 0.0 || Clean(bestWatts) <= 0.0) return 0.0;
        return Math.Min(1.0, Math.Cbrt(spare / bestWatts));
    }

    /// <summary>
    /// The share of a closed plant room's shut hours its plant is summed for when it opens again (Framework 0.840.0; the owner's answer to card
    /// sub-plant-room-closed, "Sum it when it wakes"; SP37): every hour where nothing in it burns air, else the hours she could breathe, counted
    /// hour by hour while it was shut, over all of them [A: the hours she could not breathe rest, as a closed room does].
    /// </summary>
    public static double WakeShare(bool burnsAir, double breathedHours, double shutHours)
    {
        if (!burnsAir) return 1.0;
        if (Clean(shutHours) <= 0.0) return 0.0;
        return Math.Min(1.0, Clean(breathedHours) / shutHours);
    }

    /// <summary>The spell's hours with each one's weight taken down to <paramref name="share"/>, for the place sums to run (SP37).</summary>
    public static List<SpellHour> WakeHours(IReadOnlyList<SpellHour> hours, double share)
    {
        double kept = Math.Min(1.0, Clean(share));
        var scaled = new List<SpellHour>(hours.Count);
        foreach (SpellHour hour in hours) scaled.Add(hour with { Weight = hour.Weight * kept });
        return scaled;
    }

    /// <summary>
    /// At the floor she must come up to charge (SF6): when every rank is out and she is not charging. The stay-down order still overrides
    /// [O, 10 Nov 2026].
    /// </summary>
    public static bool MustRiseToCharge(double chargeShare, bool charging, bool stayDown) =>
        !charging && !stayDown && chargeShare < MachineFloorShare;

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) || value < 0.0 ? 0.0 : value;
}
