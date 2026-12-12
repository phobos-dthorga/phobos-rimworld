using System;
using System.Collections.Generic;

namespace Phobos.Framework.Computing;

/// <summary>What a mind does when it turns on its keepers (Framework 0.656.0; docs/development/computers-kit.md, "The rogue persona core").</summary>
public enum MindAct
{
    /// <summary>It spoils what is on its network: machines stopped, files lost, a false warning.</summary>
    Sabotage,
    /// <summary>It takes the machines on its power line: turrets turned on their owners, doors locked.</summary>
    Seize,
    /// <summary>It calls a raid on its keepers, by its network's way out.</summary>
    CallsRaid,
    /// <summary>It leaves by its network's way out, and the part it lived in is dead.</summary>
    Escapes,
}

/// <summary>
/// A machine mind's restraint, its keepers' watch, the chance it turns and what it does then (Framework 0.656.0; docs/development/computers-kit.md, "The
/// rogue persona core", the owner's cards of 13 Dec 2026). Restraint runs from whole (just watched) to nought. Every figure is [authored]. Whether and when a
/// mind turns is the storyteller's to choose; what it does is decided here from what it can reach and how restrained it was, never rolled. Game-free.
/// </summary>
public static class MindRule
{
    /// <summary>Days of running unwatched in which restraint falls from whole to nought [authored].</summary>
    public const double FallDays = 30;

    /// <summary>Restraint below which a keeper is wanted to watch it [authored].</summary>
    public const double WatchBelow = 0.7;

    /// <summary>How long a watch takes, in hours [authored].</summary>
    public const double WatchHours = 2;

    /// <summary>What a watch gives at the least skill, and for each level of it [authored]: a level 10 keeper gives three tenths.</summary>
    public const double WatchBase = 0.1, WatchPerLevel = 0.02;

    /// <summary>The share of the base chance a mind held whole still carries: it is never safe [authored].</summary>
    public const double HeldShare = 0.25;

    /// <summary>The least share of the base chance, whatever lowers it (the owner: "never truly eliminate it for good") [authored].</summary>
    public const double FloorShare = 0.05;

    /// <summary>What an air gap leaves of the chance: a mind whose network has no way out (the owner's card "no way out") [authored].</summary>
    public const double AirGapShare = 0.5;

    /// <summary>Restraint above which a turning mind only sabotages, and below which it does its worst [authored].</summary>
    public const double MildAbove = 2.0 / 3.0, WorstBelow = 1.0 / 3.0;

    /// <summary>Restraint after <paramref name="hours"/> of running.</summary>
    public static double Fall(double restraint, double hours) =>
        hours <= 0 ? Clamp(restraint) : Clamp(restraint - hours / (FallDays * 24));

    /// <summary>Restraint after a watch by a keeper of this skill level.</summary>
    public static double Watched(double restraint, int skillLevel) => Clamp(restraint + WatchBase + WatchPerLevel * Math.Max(0, skillLevel));

    /// <summary>Whether a keeper is wanted.</summary>
    public static bool WantsWatch(double restraint) => restraint < WatchBelow;

    /// <summary>
    /// The share of the base chance a mind turns now: <see cref="HeldShare"/> plus the rest by how far its restraint has fallen, times each thing that
    /// lowers it (upgrades, an air gap, research: each a share from nought to one), never below <see cref="FloorShare"/>.
    /// </summary>
    public static double ChanceShare(double restraint, IEnumerable<double> lowering)
    {
        double share = HeldShare + (1 - HeldShare) * (1 - Clamp(restraint));
        foreach (double factor in lowering) share *= Clamp(factor);
        return Math.Max(FloorShare, share);
    }

    /// <summary>
    /// What a turning mind does, from how restrained it was and what it can reach: <paramref name="machines"/> on its power line to seize,
    /// <paramref name="wayOut"/> to call or leave by, and whether the points it is given would bring a raid.
    /// </summary>
    public static MindAct Act(double restraint, bool machines, bool wayOut, bool raidPossible)
    {
        if (restraint > MildAbove) return MindAct.Sabotage;
        if (restraint >= WorstBelow || !wayOut) return machines ? MindAct.Seize : MindAct.Sabotage;
        return raidPossible ? MindAct.CallsRaid : MindAct.Escapes;
    }

    static double Clamp(double value) => Math.Max(0, Math.Min(1, value));
}
