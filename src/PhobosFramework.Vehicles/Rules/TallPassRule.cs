using System;
using System.Collections.Generic;


namespace Phobos.Framework.Rules;

/// <summary>The ground a tall thing stands on, in cells, and how high its top is, metres.</summary>
public readonly record struct TallBox(double MinX, double MinZ, double MaxX, double MaxZ, double Metres)
{
    /// <summary>How far a point is from it, cells; 0 over it.</summary>
    public double From(double x, double z)
    {
        double dx = Math.Max(0, Math.Max(MinX - x, x - MaxX)), dz = Math.Max(0, Math.Max(MinZ - z, z - MaxZ));
        return Math.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>Whether a straight line of so many cells from a pose, so wide each side, passes over it. Its corners are counted square, so a line that
    /// only brushes one counts as over it.</summary>
    public bool Beneath(FlightPose from, double cells, double halfWidth)
    {
        FlightPose to = from.Ahead(cells);
        double first = 0, last = 1;
        return Slab(from.X, to.X - from.X, MinX - halfWidth, MaxX + halfWidth, ref first, ref last)
            && Slab(from.Z, to.Z - from.Z, MinZ - halfWidth, MaxZ + halfWidth, ref first, ref last);
    }

    static bool Slab(double at, double change, double least, double most, ref double first, ref double last)
    {
        if (Math.Abs(change) < 1e-9) return at >= least && at <= most;
        double a = (least - at) / change, b = (most - at) / change;
        first = Math.Max(first, Math.Min(a, b));
        last = Math.Min(last, Math.Max(a, b));
        return first <= last;
    }
}

/// <summary>How high a low run is flown, cell by cell along its way: down to its height by <see cref="LowFrom"/>, held to <see cref="LowTo"/>, and
/// up again after.</summary>
public readonly record struct LowPass(double LowFrom, double LowTo, double LowMetres, double HighMetres, double DownCells, double UpCells)
{
    public double HeightAt(double along)
    {
        if (LowMetres >= HighMetres) return HighMetres;
        double up = along < LowFrom ? Share(LowFrom - along, DownCells) : along > LowTo ? Share(along - LowTo, UpCells) : 0;
        return LowMetres + (HighMetres - LowMetres) * up;
    }

    static double Share(double cells, double whole) => whole <= 0 ? 1 : Math.Min(1, cells / whole);
}

/// <summary>
/// Pilots and tall things (Framework 0.1021.0, slice hm-s12.3; docs/development/machines-and-chemistry/tall-things.md, HM417 to HM419): an aircraft
/// flies higher over a thing that stands near its height, will not run in low through one, and comes down more steeply and slowly beside one. The
/// owner's card of 30 Dec 2026: pilots always steer round, and nothing is ever struck. Game-free and tested. Every figure is authored.
/// </summary>
public static class TallPassRule
{
    /// <summary>How far above a tall thing it passes, metres (HM417).</summary>
    public const double OverMetres = 20;
    /// <summary>How far above a tall thing a low run must be to be flown at all, metres.</summary>
    public const double ClearMetres = 5;
    /// <summary>It looks this many cells further than it needs, and never more than <see cref="MostAheadCells"/> ahead.</summary>
    public const double SpareCells = 4, MostAheadCells = 120;
    /// <summary>Over a thing already and still too low, it makes up what is missing in about this long, seconds.</summary>
    public const double HurrySeconds = 1;

    /// <summary>A thing this tall or taller, this near a landing place, is come down beside with care (HM419).</summary>
    public const double LandingLeastMetres = 20, LandingNearCells = 15;
    /// <summary>What such a landing costs: its descent begins this share as far out, it flies its approach at this share of its speed, and one that
    /// settles straight down takes this many times as long.</summary>
    public const double SteepShare = 0.7, SlowShare = 0.9, SettleTimes = 1.5;

    /// <summary>How much higher than it flies now it must go to pass over a thing, metres.</summary>
    public static double Extra(double tallMetres, double ownMetres) => Math.Max(0, tallMetres + OverMetres - ownMetres);

    /// <summary>How many cells before a thing it begins to climb.</summary>
    public static double AheadCells(double extraMetres, double metresPerSecond, double cellsPerSecond) =>
        Math.Min(MostAheadCells, Math.Max(0, extraMetres) / Math.Max(0.1, metresPerSecond) * Math.Max(0, cellsPerSecond) + SpareCells);

    /// <summary>
    /// How much higher than its own height it wants to be here, metres, and whether it is over the thing that asks for it: the most that any tall thing
    /// beneath it, or close enough ahead on the way it points, asks for.
    /// </summary>
    public static (double Extra, bool Above) Wanted(IReadOnlyList<TallBox> things, FlightPose at, double halfWidth, double ownMetres, double metresPerSecond, double cellsPerSecond)
    {
        double most = 0;
        bool above = false;
        for (int i = 0; i < things.Count; i++)
        {
            double extra = Extra(things[i].Metres, ownMetres);
            if (extra <= most) continue;
            bool over = things[i].From(at.X, at.Z) <= halfWidth;
            if (!over && !things[i].Beneath(at, AheadCells(extra, metresPerSecond, cellsPerSecond), halfWidth)) continue;
            (most, above) = (extra, over);
        }
        return (most, above);
    }

    /// <summary>One step of its height above its own: at its climb rate, and quicker where it is over the thing already and too low.</summary>
    public static double Step(double extra, double wanted, bool above, double metresPerSecond, double seconds)
    {
        double most = Math.Max(0, metresPerSecond);
        if (above && wanted > extra) most = Math.Max(most, (wanted - extra) / HurrySeconds);
        return extra < wanted ? Math.Min(wanted, extra + most * seconds) : Math.Max(wanted, extra - most * seconds);
    }

    /// <summary>
    /// The first thing a low run would be flown through, or -1 (HM418): one within half its width of the way, less than <see cref="ClearMetres"/> under it
    /// there. <paramref name="at"/> gives the way's pose so many cells along; the way is looked at a cell at a time from <paramref name="from"/> to
    /// <paramref name="to"/>.
    /// </summary>
    public static int Meets(Func<double, FlightPose> at, LowPass pass, double from, double to, double halfWidth, IReadOnlyList<TallBox> things)
    {
        bool any = false;
        for (int i = 0; i < things.Count && !any; i++) any = things[i].Metres + ClearMetres > pass.LowMetres;
        if (!any) return -1;
        for (double s = from; s <= to; s += 1)
        {
            double height = pass.HeightAt(s);
            FlightPose pose = at(s);
            for (int i = 0; i < things.Count; i++)
                if (things[i].Metres + ClearMetres > height && things[i].From(pose.X, pose.Z) <= halfWidth) return i;
        }
        return -1;
    }

    /// <summary>The tallest thing a landing there is flown with care for, or -1 (HM419).</summary>
    public static int Beside(TallBox place, IReadOnlyList<TallBox> things)
    {
        int found = -1;
        for (int i = 0; i < things.Count; i++)
        {
            if (things[i].Metres < LandingLeastMetres || Apart(place, things[i]) > LandingNearCells) continue;
            if (found < 0 || things[i].Metres > things[found].Metres) found = i;
        }
        return found;
    }

    /// <summary>The gap between two pieces of ground, cells.</summary>
    public static double Apart(TallBox a, TallBox b)
    {
        double dx = Math.Max(0, Math.Max(a.MinX - b.MaxX, b.MinX - a.MaxX)), dz = Math.Max(0, Math.Max(a.MinZ - b.MaxZ, b.MinZ - a.MaxZ));
        return Math.Sqrt(dx * dx + dz * dz);
    }
}
