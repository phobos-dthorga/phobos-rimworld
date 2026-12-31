using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One straight piece of a flue on the ground, from one end to the other, in cells.</summary>
public readonly record struct FlueRun(double FromX, double FromZ, double ToX, double ToZ)
{
    public double Length => Math.Abs(ToX - FromX) + Math.Abs(ToZ - FromZ);
}

/// <summary>
/// What a stack does with the smoke of the units near it, game-free (docs/development/machines-and-chemistry/tall-things.md, HM413 to HM416). What reaches the ground
/// near by falls with the square of the height the smoke is let go at, a relation Bosanquet and Pearson showed in 1936. The rest of it is carried off, and lands on
/// somebody else. Every figure but that relation is authored.
/// </summary>
public static class StackRule
{
    /// <summary>How near a unit must stand to be served, and how far its smoke hangs with no stack, in cells.</summary>
    public const int Reach = 12, HazeReach = 10;
    /// <summary>Puffs of smoke an hour that count as one whole unit's: a boiler house on wood.</summary>
    public const double FullPuffs = 480;
    /// <summary>The height a unit's own flue is taken to have where its Def gives none, metres.</summary>
    public const double OwnFlueMetres = 8;
    /// <summary>The haze from which people mind it.</summary>
    public const double Minded = 0.12;
    /// <summary>What a scrubber lets through.</summary>
    public const double Scrubbed = 0.1;
    /// <summary>The share of a world tile's pollution a whole unit's smoke is, for a quadrum at full work: less than half of a small hall's.</summary>
    public const double TileShareAQuadrum = 0.002;
    /// <summary>Specks of soot a day that come in at a door in a whole unit's haze.</summary>
    public const double SootADay = 3;

    /// <summary>A unit's smoke now, 1 for a whole one: its puffs an hour by how hard each fire burns.</summary>
    public static double Smoke(double puffs) => Math.Max(0, puffs) / FullPuffs;

    /// <summary>The share of its smoke that comes down round about, against letting it go at its own flue's height.</summary>
    public static double GroundShare(double ownMetres, double stackMetres)
    {
        double own = ownMetres > 0 ? ownMetres : OwnFlueMetres;
        if (stackMetres <= own) return 1;
        double share = own / stackMetres;
        return share * share;
    }

    /// <summary>The haze at a place so many cells from a unit, 0 beyond its reach: thickest beside it.</summary>
    public static double Haze(double smoke, double groundShare, double cells) =>
        cells >= HazeReach ? 0 : Math.Max(0, smoke) * groundShare * (1 - cells / HazeReach);

    /// <summary>How high a unit's plume stands above the unit's own top once a stack lets it go, metres.</summary>
    public static double Rise(double ownTop, double stackTop, double rise) => rise <= 0 ? 0 : rise + Math.Max(0, stackTop - ownTop);

    /// <summary>Which of several stacks in reach serves a unit: the tallest, and of equals the nearest. -1 for none.</summary>
    public static int Best(IReadOnlyList<(double metres, double cells)> stacks)
    {
        int best = -1;
        for (int i = 0; i < stacks.Count; i++)
        {
            if (stacks[i].cells > Reach) continue;
            if (best < 0 || stacks[i].metres > stacks[best].metres || (stacks[i].metres == stacks[best].metres && stacks[i].cells < stacks[best].cells)) best = i;
        }
        return best;
    }

    /// <summary>The flue from a unit to its stack: along, then up or down. A run with no length is left out.</summary>
    public static List<FlueRun> Flue(double unitX, double unitZ, double stackX, double stackZ)
    {
        var runs = new List<FlueRun>();
        if (Math.Abs(stackX - unitX) > 0.01) runs.Add(new FlueRun(unitX, unitZ, stackX, unitZ));
        if (Math.Abs(stackZ - unitZ) > 0.01) runs.Add(new FlueRun(stackX, unitZ, stackX, stackZ));
        return runs;
    }

    /// <summary>
    /// What a home's works sent up over some days, for the land it falls on: as a share of a tile's pollution, with the share of it that comes down at home,
    /// each unit's by its own height.
    /// </summary>
    public static (double tile, double home) Sent(double smokeDays, double groundDays, double daysAQuadrum) =>
        smokeDays <= 0 || daysAQuadrum <= 0 ? (0, 0) : (smokeDays / daysAQuadrum * TileShareAQuadrum, Math.Clamp(groundDays / smokeDays, 0, 1));
}
