using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>How much of what is aboard one pass lets go (AR20, AR21; docs/development/aircraft-attack-runs.md).</summary>
public enum ReleaseSalvo
{
    One,
    Pair,
    Half,
    All,
}

/// <summary>
/// One thing let go on a pass: where it comes down from the aim point (cells along the line, and to its right), how far along the line she is as it
/// leaves, and which release it belongs to (a pair shares one).
/// </summary>
public readonly record struct ReleaseDrop(double Along, double Aside, double Leaves, int Group);

/// <summary>
/// Things released on an attack run (AR20 to AR25): how long they fall, how far that throws them, how a stick, a salvo of rockets, a strip of
/// fire and an oval of bomblets lie on the ground, and how far off one lands that lost its guidance. The preview and the release both read
/// these. No drag is modelled (the vehicles' rule). Every pattern is worked out, never rolled. Game-free and tested.
/// </summary>
public static class ReleaseRule
{
    /// <summary>Standard gravity, metres a second squared.</summary>
    public const double Gravity = 9.80665;

    /// <summary>How long a thing let go in level flight falls from a height, with no drag: the square root of twice the height over gravity.</summary>
    public static double FallSeconds(double heightMetres) => heightMetres <= 0 ? 0 : Math.Sqrt(2 * heightMetres / Gravity);

    /// <summary>How far forward it goes while it falls: her speed times the fall.</summary>
    public static double ThrowCells(double cellsPerSecond, double heightMetres) => Math.Max(0, cellsPerSecond) * FallSeconds(heightMetres);

    /// <summary>How far behind a wall the ground is out of its reach as it comes down, cells: the wall's height over the slope it falls at.</summary>
    public static double ShadeCells(double wallHeightCells, double cellsPerSecond, double heightMetres, double metresPerCell)
    {
        double down = Gravity * FallSeconds(heightMetres) / metresPerCell;
        double thrown = ThrowCells(cellsPerSecond, heightMetres);
        return down <= 0 ? thrown : Math.Min(thrown, wallHeightCells * Math.Max(0, cellsPerSecond) / down);
    }

    /// <summary>How high it still is this far through its fall, as a share of where it left: it starts level and falls ever faster.</summary>
    public static double HeightShare(double through) => 1 - Share(through) * Share(through);

    /// <summary>How many one pass lets go. Half is rounded up to a whole pair, so a salvo stays even while there is enough aboard.</summary>
    public static int Count(ReleaseSalvo salvo, int aboard, int most)
    {
        int wanted = salvo switch
        {
            ReleaseSalvo.One => 1,
            ReleaseSalvo.Pair => 2,
            ReleaseSalvo.Half => Math.Max(2, (aboard + 3) / 4 * 2),
            _ => aboard,
        };
        return Math.Max(0, Math.Min(Math.Min(wanted, aboard), most));
    }

    /// <summary>Two things whose lanes are nearer than this share one, cells.</summary>
    const double SameLane = 0.5;

    /// <summary>The release each belongs to. So many leave at once only where each has a lane of its own: two let go together from one lane would come
    /// down in one place, so they leave one after the other (Framework 0.1011.0; RB31, the owner's card of 30 Dec 2026).</summary>
    static int[] Releases(IReadOnlyList<double> lanes, int perRelease)
    {
        int each = Math.Max(1, perRelease), first = 0;
        var release = new int[lanes.Count];
        for (int i = 1; i < lanes.Count; i++)
        {
            bool joins = i - first < each;
            for (int j = first; joins && j < i; j++) joins = Math.Abs(lanes[j] - lanes[i]) >= SameLane;
            release[i] = joins ? release[i - 1] : release[i - 1] + 1;
            if (!joins) first = i;
        }
        return release;
    }

    /// <summary>How many releases these lanes make.</summary>
    public static int Groups(IReadOnlyList<double> lanes, int perRelease) => lanes.Count == 0 ? 0 : Releases(lanes, perRelease)[lanes.Count - 1] + 1;

    /// <summary>The kind's own gap for so many in so many releases: where a kind that lets go of a pair has to let them all go singly, that much
    /// closer, so the ground is covered as densely.</summary>
    public static double UsualGap(int count, int groups, int perRelease, double usual) => count > 1 && groups == count ? usual / Math.Max(1, perRelease) : usual;

    /// <summary>The gap between releases that puts the first and the last this far either side of the point (AR2: the drag's length); the kind's
    /// own gap where nothing was dragged, and never outside its limits.</summary>
    public static double Gap(double reachEachWay, int groups, double usual, double least, double most)
    {
        if (groups <= 1) return 0;
        double wanted = reachEachWay <= 0 ? usual : 2 * reachEachWay / (groups - 1);
        return Math.Clamp(wanted, least, Math.Max(least, most));
    }

    /// <summary>
    /// A stick or a salvo centred on the point (AR20, AR21): releases evenly spaced along the line, each of so many at once, each thing in the lane
    /// of the place it hung in. One that leaves alone falls on the centre line, unless each keeps its own lane (a rocket flies straight from its pod).
    /// <paramref name="ahead"/> is how far before it lands each leaves.
    /// </summary>
    public static List<ReleaseDrop> Stick(IReadOnlyList<double> lanes, int perRelease, double gap, double ahead, bool keepLanes)
    {
        int[] release = Releases(lanes, perRelease);
        int groups = lanes.Count == 0 ? 0 : release[lanes.Count - 1] + 1;
        var drops = new List<ReleaseDrop>(lanes.Count);
        for (int i = 0; i < lanes.Count; i++)
        {
            int group = release[i];
            bool alone = (i == 0 || release[i - 1] != group) && (i == lanes.Count - 1 || release[i + 1] != group);
            double along = (group - (groups - 1) / 2.0) * gap;
            drops.Add(new ReleaseDrop(along, alone && !keepLanes ? 0 : lanes[i], along - ahead, group));
        }
        return drops;
    }

    /// <summary>The lanes of what one pass lets go, the stations taken in turn so that a salvo comes from every pod alike; each with the
    /// station it comes from.</summary>
    public static List<(int Station, double Lane)> InTurn(IReadOnlyList<(int Station, double Lane, int Count)> stations, int count)
    {
        var taken = new int[stations.Count];
        var order = new List<(int, double)>();
        bool any = true;
        while (order.Count < count && any)
        {
            any = false;
            for (int i = 0; i < stations.Count && order.Count < count; i++)
            {
                if (taken[i] >= stations[i].Count) continue;
                taken[i]++;
                order.Add((stations[i].Station, stations[i].Lane));
                any = true;
            }
        }
        return order;
    }

    // ---- Fire (AR22) ----

    /// <summary>
    /// The share of its dry length a strip of fire covers in this weather (authored): wet ground takes up to half of it, rain falling up to three
    /// tenths of the rest, snow falling as much, and lying snow up to four tenths.
    /// </summary>
    public static double StripShare(double wetness, double rainRate, double snowRate, double snowDepth) =>
        (1 - 0.5 * Share(wetness)) * (1 - 0.3 * Share(rainRate)) * (1 - 0.3 * Share(snowRate)) * (1 - 0.4 * Share(snowDepth));

    /// <summary>How wide a strip of fire is this far through it, as a share of its widest: it opens over its first fifth and closes over its last.</summary>
    public static double StripWidthShare(double through)
    {
        if (through < 0 || through > 1) return 0;
        const double taper = 0.2;
        double end = Math.Min(through, 1 - through);
        return end >= taper ? 1 : 0.3 + 0.7 * Math.Sqrt(end / taper);
    }

    /// <summary>Whether a point lies in a strip that starts so far short of the impact and runs forward along her path.</summary>
    public static bool InStrip(double along, double aside, double startsShort, double length, double width) =>
        length > 0 && StripWidthShare((along + startsShort) / length) is > 0 and var share && Math.Abs(aside) <= width / 2 * share;

    // ---- Bomblets (AR23) ----

    /// <summary>
    /// Where a case's bomblets come down, from its aim point: an oval lying along her path, filled evenly by the fixed pattern of
    /// <see cref="WarheadRule"/>. The same every time.
    /// </summary>
    public static IEnumerable<(double Along, double Aside)> Bomblets(int count, double halfLength, double halfWidth)
    {
        foreach ((double x, double z) in WarheadRule.Spread(count, 1)) yield return (z * halfLength, x * halfWidth);
    }

    /// <summary>Whether the bomblet of this number fails to go off, for a set share of them: every so many along the pattern, never a roll.</summary>
    public static bool Fails(int index, double share)
    {
        share = Share(share);
        return Math.Floor((index + 1) * share + 0.5) > Math.Floor(index * share + 0.5);
    }

    // ---- Guided (AR24, AR25) ----

    /// <summary>Whether she may let a guided thing go at a point from here: inside its reach, and no further off her nose than it can turn.</summary>
    public static bool InsideReach(FlightPose from, double x, double z, double reachCells, double degreesOffNose)
    {
        double dx = x - from.X, dz = z - from.Z;
        if (dx * dx + dz * dz > reachCells * reachCells) return false;
        return Math.Abs(FlightPathRule.Turn(from.Heading, FlightPathRule.HeadingTo(dx, dz, from.Heading))) <= degreesOffNose;
    }

    /// <summary>How near a place ever comes to an aircraft on this circle, cells: from the circle's nearest point, whether the place is inside it or out.</summary>
    public static double NearestFromCircle(double centreX, double centreZ, double radius, double x, double z) =>
        Math.Abs(Math.Sqrt((x - centreX) * (x - centreX) + (z - centreZ) * (z - centreZ)) - Math.Max(0, radius));

    /// <summary>The number of the fullest of these stations, the first of equals: letting one go at a time from it empties two wings evenly. Below 0 with
    /// nothing on any.</summary>
    public static int Fullest(IReadOnlyList<int> counts)
    {
        int fullest = -1;
        for (int i = 0; i < counts.Count; i++)
        {
            if (counts[i] > 0 && (fullest < 0 || counts[i] > counts[fullest])) fullest = i;
        }
        return fullest;
    }

    /// <summary>How far past its last known aim point a thing lands that flew its last seconds without guidance (authored, cells a second).</summary>
    public static double DriftCells(double secondsBlind, double cellsPerSecond) => Math.Max(0, secondsBlind) * Math.Max(0, cellsPerSecond);

    static double Share(double value) => double.IsNaN(value) || value < 0 ? 0 : value > 1 ? 1 : value;
}
