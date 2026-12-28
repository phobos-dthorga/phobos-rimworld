using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

// Framework 0.782.0 (docs/development/strategic-submarine-hull.md, "The five budgets", SB15, SH19 to SH24 and SH29): the five budgets of a hull with
// a plan, game-free. Each is a figure worked out from what is built and who is aboard, by the census, at a rare look and at closing; never each tick.
// Over a budget she still sails and does less, with the figure and the reason (the owner's card sh-over-budget): only weight, trim and list ever
// refuse anything, and only a dive. Every figure a hull gives (her lift, her tanks' reach, her exchangers, her air, her quiet) is authored [A] in her
// Def and labelled there.

/// <summary>One mass aboard and where it sits, in plan cells from her middle: along her length (+ toward the bow) and across (+ to starboard).</summary>
public readonly record struct HullMass(double Kg, double Along, double Across);

/// <summary>A hull's own figures for its budgets, from its Def [A].</summary>
public sealed record HullBudgetFigures(
    double LiftKg,
    double TrimReachKgCells,
    double ListReachKgCells,
    double CoolingWatts,
    double AirServesPeople,
    double HullQuietDecibels);

/// <summary>What is built and aboard, as the census counts it.</summary>
public sealed record HullLoad(
    IReadOnlyList<HullMass> Masses,
    double PowerMadeWatts,
    double PowerDrawnWatts,
    double MachineAirServesPeople,
    int Breathers,
    IReadOnlyList<double> MachineDecibels,
    double SeaTemperatureC);

/// <summary>What weight, trim and list allow a dive (SH19, SH20, SH29). Only these ever refuse anything, and only a dive.</summary>
public enum HullDive
{
    /// <summary>Within every limit, with room to spare.</summary>
    Free,
    /// <summary>Within every limit, but near one: she dives slower (SH19).</summary>
    Slow,
    /// <summary>Heavier than her ballast tanks can lift: she cannot dive at all.</summary>
    TooHeavy,
    /// <summary>Her trim tanks cannot level her bow against stern.</summary>
    NotLevelTrim,
    /// <summary>Her trim tanks cannot level her port against starboard.</summary>
    NotLevelList,
}

/// <summary>The five budgets, worked out once.</summary>
public sealed record HullBudgets(
    double MassKg,
    double WeightShare,
    double TrimMomentKgCells,
    double TrimShare,
    double ListMomentKgCells,
    double ListShare,
    HullDive Dive,
    double PowerMadeWatts,
    double PowerDrawnWatts,
    double PowerShare,
    double CoolingWatts,
    double HeatWatts,
    double CoolingShare,
    double AirServesPeople,
    int Breathers,
    double NoiseDecibels)
{
    /// <summary>
    /// The share of what her plant makes that her cooling lets it give (Framework 0.837.0, SH22): 1 while the heat is within her exchangers' reach.
    /// Over it she still sails, with her plant held back, and says so.
    /// </summary>
    public double PlantHeldShare { get; init; } = 1;
}

public static class HullBudgetRule
{
    /// <summary>
    /// The share of a limit past which she dives slower [A]: near the limit her tanks work hard to hold her level. The slower dive itself waits on
    /// her dive's figures (the submersible's own pace); today the window says so.
    /// </summary>
    public const double SlowShare = 0.85;

    /// <summary>
    /// How much her sea-water exchangers take away in warm water [A]: the whole of their figure at or below 4 °C (deep cold water), falling in a
    /// straight line to 60 % at 30 °C and staying there. A simplification: an exchanger's duty falls with the difference between the water and
    /// what it cools, which is all this models.
    /// </summary>
    public static double CoolingInSea(double coolingWatts, double seaC)
    {
        const double coldC = 4, warmC = 30, warmShare = 0.6;
        double t = Math.Clamp((seaC - coldC) / (warmC - coldC), 0, 1);
        return coolingWatts * (1 - t * (1 - warmShare));
    }

    /// <summary>
    /// Noise from machines heard together: levels add as their energies do (10 log10 of the sum of 10 ^ (L / 10)), the textbook way [S: how decibels
    /// add], less her hull's own quiet. No machine running is silence (0).
    /// </summary>
    public static double Noise(IReadOnlyList<double> machineDecibels, double hullQuietDecibels)
    {
        double energy = 0;
        foreach (double level in machineDecibels) energy += Math.Pow(10, level / 10);
        if (energy <= 0) return 0;
        return Math.Max(0, 10 * Math.Log10(energy) - hullQuietDecibels);
    }

    /// <summary>
    /// How much of the heat it raises a plant turns into power [A]: a third, between a diesel's and a steam plant's (each about a third to two-fifths
    /// [S, in outline]). The game's generators name no kind, so one figure stands for all of them.
    /// </summary>
    public const double PlantEfficiency = 1.0 / 3.0;

    /// <summary>The heat a plant gives off besides the power it makes (Framework 0.837.0, SH22): twice its output, at a third efficient.</summary>
    public static double PlantHeatWatts(double madeWatts) => Math.Max(0, madeWatts) * (1 / PlantEfficiency - 1);

    /// <summary>
    /// The share of its output her plant may give while her exchangers take away the heat of it and of every machine (SH22): what keeps the whole
    /// within her cooling, over what it makes. A simplification [A]: the machines' own draw is taken as it is, whatever the plant gives.
    /// </summary>
    public static double PlantHeldShare(double coolingWatts, double drawnWatts, double madeWatts)
    {
        if (madeWatts <= 0) return 1;
        double room = Math.Max(0, coolingWatts - Math.Max(0, drawnWatts));
        return Math.Clamp(room / PlantHeatWatts(madeWatts), 0, 1);
    }

    /// <summary>A share of a limit, 0 with no load; a limit of none counts any load as over it.</summary>
    public static double Share(double load, double limit) => load <= 0 ? 0 : limit <= 0 ? double.PositiveInfinity : load / limit;

    /// <summary>Weight, then trim, then list, as the dive order asks them.</summary>
    public static HullDive DiveBy(double weightShare, double trimShare, double listShare)
    {
        if (weightShare > 1) return HullDive.TooHeavy;
        if (trimShare > 1) return HullDive.NotLevelTrim;
        if (listShare > 1) return HullDive.NotLevelList;
        return weightShare > SlowShare || trimShare > SlowShare || listShare > SlowShare ? HullDive.Slow : HullDive.Free;
    }

    public static HullBudgets Work(HullBudgetFigures hull, HullLoad load)
    {
        double mass = 0, trim = 0, list = 0;
        foreach (HullMass m in load.Masses)
        {
            if (m.Kg <= 0) continue;
            mass += m.Kg;
            trim += m.Kg * m.Along;
            list += m.Kg * m.Across;
        }
        double weightShare = Share(mass, hull.LiftKg);
        double trimShare = Share(Math.Abs(trim), hull.TrimReachKgCells);
        double listShare = Share(Math.Abs(list), hull.ListReachKgCells);
        double cooling = CoolingInSea(hull.CoolingWatts, load.SeaTemperatureC);
        // Every watt a machine draws ends as heat aboard [S: the first law], and her plant gives off twice what it makes besides (SH22, PlantEfficiency).
        double heat = Math.Max(0, load.PowerDrawnWatts) + PlantHeatWatts(load.PowerMadeWatts);
        double air = Math.Max(0, hull.AirServesPeople) + Math.Max(0, load.MachineAirServesPeople);
        return new HullBudgets(mass, weightShare, trim, trimShare, list, listShare, DiveBy(weightShare, trimShare, listShare),
            load.PowerMadeWatts, load.PowerDrawnWatts, Share(load.PowerDrawnWatts, load.PowerMadeWatts),
            cooling, heat, Share(heat, cooling), air, load.Breathers, Noise(load.MachineDecibels, hull.HullQuietDecibels))
        {
            PlantHeldShare = PlantHeldShare(cooling, load.PowerDrawnWatts, load.PowerMadeWatts),
        };
    }
}
