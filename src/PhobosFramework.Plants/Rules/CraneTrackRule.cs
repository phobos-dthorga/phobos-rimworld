using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// A pair of crane rails, as one place to work in (Framework 0.1054.0; docs/development/machines-and-chemistry/heavy-lifts.md, HM233 and HM234): its lowest corner, which way it runs
/// and how long it is. A place on it is so many cells along the rails and so many across from the lower one, in fractions, counted from the middle of the first cell.
/// </summary>
public readonly record struct CraneTrack(int X, int Z, bool AlongX, int Length, int Gauge = CraneTrack.Yard)
{
    /// <summary>A gantry crane's gauge, from one rail to the other, cell to cell: 15 cells wide, with 13 clear between its rails. A hoist's is as wide as its hall.</summary>
    public const int Yard = 14;

    public (int x, int z) Cell(int along, int across) => AlongX ? (X + along, Z + across) : (X + across, Z + along);

    /// <summary>Where a cell is on it; outside it too.</summary>
    public (int along, int across) Place(int x, int z) => AlongX ? (x - X, z - Z) : (z - Z, x - X);

    /// <summary>Whether a hook can hang over this cell: between the rails, and within their length.</summary>
    public bool Holds(int x, int z)
    {
        (int along, int across) = Place(x, z);
        return along >= 0 && along < Length && across > 0 && across < Gauge;
    }

    /// <summary>Whether all of this ground lies between the rails.</summary>
    public bool HoldsAll(int minX, int minZ, int maxX, int maxZ) => Holds(minX, minZ) && Holds(maxX, maxZ);

    /// <summary>Whether two of them would work over some of the same ground.</summary>
    public bool Crosses(CraneTrack other)
    {
        (int x, int z) = Cell(Length - 1, Gauge - 1);
        (int fromX, int fromZ) = Cell(0, 1);
        (int ox, int oz) = other.Cell(other.Length - 1, other.Gauge - 1);
        (int fromOx, int fromOz) = other.Cell(0, 1);
        return fromX <= ox && fromOx <= x && fromZ <= oz && fromOz <= z;
    }
}

/// <summary>Why a control post has no crane to work.</summary>
public enum CraneTrackFault
{
    None,
    /// <summary>No rail touches the post.</summary>
    NoRail,
    /// <summary>The rail beside it has no second one at the right distance.</summary>
    NoPartner,
    /// <summary>The two run side by side for too few cells.</summary>
    Short,
    /// <summary>An older post works these rails already.</summary>
    Taken,
    /// <summary>A hoist's post stands at no wall.</summary>
    NoWall,
    /// <summary>A hoist's post has no roof over it.</summary>
    NoRoof,
    /// <summary>No wall stands opposite, at a distance a hoist's beam can span.</summary>
    NoSpan,
}

/// <summary>Finds the pair of rails a control post stands at, game-free (HM233). Every figure is authored [A].</summary>
public static class CraneTrackRule
{
    public const int Shortest = 10, Longest = 60;

    /// <summary>How far a line of rail is followed each way; no crane needs more.</summary>
    const int Farthest = 120;

    /// <param name="rail">Whether a sound rail with nothing standing on it lies in a cell.</param>
    /// <param name="beside">The cells round the post.</param>
    /// <param name="track">The longest pair found, no longer than a crane may run, and at the post's end where they are longer.</param>
    public static CraneTrackFault Find(Func<int, int, bool> rail, IEnumerable<(int x, int z)> beside, out CraneTrack track)
    {
        track = default;
        var fault = CraneTrackFault.NoRail;
        foreach ((int x, int z) in beside)
        {
            if (!rail(x, z)) continue;
            foreach (bool alongX in new[] { true, false })
            {
                bool On(int at, int side) => alongX ? rail(x + at, z + side) : rail(x + side, z + at);
                int low = 0, high = 0;
                while (low > -Farthest && On(low - 1, 0)) low--;
                while (high < Farthest && On(high + 1, 0)) high++;
                foreach (int side in new[] { CraneTrack.Yard, -CraneTrack.Yard })
                {
                    if (!LongestRun(low, high, at => On(at, side), out int first, out int length)) continue;
                    if (length > Longest)
                    {
                        // The part of it nearest the post.
                        first = Math.Clamp(-Longest / 2, first, first + length - Longest);
                        length = Longest;
                    }
                    if (length < Shortest)
                    {
                        // A line that is long enough and has part of its partner; a lone rail that crosses another says nothing.
                        if (length > 1 && fault != CraneTrackFault.None) fault = CraneTrackFault.Short;
                        continue;
                    }
                    if (fault == CraneTrackFault.None && length <= track.Length) continue;
                    int lower = Math.Min(0, side);
                    track = alongX ? new CraneTrack(x + first, z + lower, true, length) : new CraneTrack(x + lower, z + first, false, length);
                    fault = CraneTrackFault.None;
                }
            }
            if (fault == CraneTrackFault.NoRail) fault = CraneTrackFault.NoPartner;
        }
        return fault;
    }

    /// <summary>The longest unbroken stretch of the partner between two places; the one nearer the post where two are as long.</summary>
    static bool LongestRun(int low, int high, Func<int, bool> on, out int first, out int length)
    {
        first = length = 0;
        int nearest = int.MaxValue;
        for (int at = low; at <= high; at++)
        {
            if (!on(at)) continue;
            int begin = at;
            while (at < high && on(at + 1)) at++;
            int run = at - begin + 1, away = begin > 0 ? begin : at < 0 ? -at : 0;
            if (run < length || (run == length && away >= nearest)) continue;
            (first, length, nearest) = (begin, run, away);
        }
        return length > 0;
    }

    /// <summary>
    /// Where the second rail belongs, for whoever is laying them: the cells beside each line of rail that has no partner yet, on the side where one was begun, or on both.
    /// </summary>
    public static HashSet<(int x, int z)> Wanting(ISet<(int x, int z)> rails)
    {
        var wanting = new HashSet<(int, int)>();
        var seen = new HashSet<(int, int, bool)>();
        foreach ((int x, int z) in rails)
        {
            foreach (bool alongX in new[] { true, false })
            {
                (int dx, int dz) = alongX ? (1, 0) : (0, 1);
                if (seen.Contains((x, z, alongX))) continue;
                int low = 0, high = 0;
                while (low > -Farthest && rails.Contains((x + (low - 1) * dx, z + (low - 1) * dz))) low--;
                while (high < Farthest && rails.Contains((x + (high + 1) * dx, z + (high + 1) * dz))) high++;
                for (int at = low; at <= high; at++) seen.Add((x + at * dx, z + at * dz, alongX));
                if (low == high) continue;
                (int, int) Beside(int at, int side) => (x + at * dx + side * dz, z + at * dz + side * dx);
                bool above = false, below = false;
                for (int at = low; at <= high; at++)
                {
                    above |= rails.Contains(Beside(at, CraneTrack.Yard));
                    below |= rails.Contains(Beside(at, -CraneTrack.Yard));
                }
                for (int at = low; at <= high; at++)
                {
                    if ((above || !below) && !rails.Contains(Beside(at, CraneTrack.Yard))) wanting.Add(Beside(at, CraneTrack.Yard));
                    if ((below || !above) && !rails.Contains(Beside(at, -CraneTrack.Yard))) wanting.Add(Beside(at, -CraneTrack.Yard));
                }
            }
        }
        return wanting;
    }
}
