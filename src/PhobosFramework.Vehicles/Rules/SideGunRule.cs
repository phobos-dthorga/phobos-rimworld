using System;
using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// Several side guns in one circle (Framework 0.1008.0; docs/development/aircraft/vehicle-ac130u.md, GS9 to GS12): how many things they may fire on
/// at once, which each gun would rather have, which gives way, and how fast hands load one. Game-free.
/// </summary>
public static class SideGunRule
{
    /// <summary>
    /// How many targets her guns may be on at once: one for each sensor somebody works, never fewer than one (a gun can always be aimed by eye) and
    /// never more than her fire control handles.
    /// </summary>
    public static int Targets(int operators, int most) => Math.Max(1, Math.Min(operators, most));

    /// <summary>
    /// How much a gun would rather not have a target; the least is taken, and the nearest of equals. What it is meant for comes first. Then one that a
    /// gun meant for the same is already on, then one nobody is on, and last one that a gun meant for something else is on: so her two heavy guns
    /// work together and the light one takes the other target.
    /// </summary>
    public static int Rank(bool meantFor, bool heldByAlike, bool heldByOther) => (meantFor ? 0 : 3) + (heldByAlike ? 0 : heldByOther ? 2 : 1);

    /// <summary>
    /// Which targets are given up, by their place in the list: the longest held, until no more than are allowed remain. One just chosen
    /// (<paramref name="keep"/>, or -1) is never the one.
    /// </summary>
    /// <param name="takenAt">When each target was taken, ticks.</param>
    public static List<int> GiveWay(IReadOnlyList<int> takenAt, int allowed, int keep)
    {
        var gone = new List<int>();
        while (takenAt.Count - gone.Count > Math.Max(1, allowed))
        {
            int oldest = -1;
            for (int i = 0; i < takenAt.Count; i++)
            {
                if (i == keep || gone.Contains(i)) continue;
                if (oldest < 0 || takenAt[i] < takenAt[oldest]) oldest = i;
            }
            if (oldest < 0) break;
            gone.Add(oldest);
        }
        return gone;
    }

    /// <summary>
    /// What the time between shots of a gun loaded by hand is multiplied by: 1 with as many hands as it wants, twice that with half of them, and longer
    /// for hands that are hurt or a mount that is damaged.
    /// </summary>
    /// <param name="pace">How well they work, 0 to 1 (<see cref="TurretPaceRule"/>).</param>
    public static double LoadTime(int hands, int wanted, double pace) =>
        (double)Math.Max(1, wanted) / Math.Max(1, Math.Min(hands, Math.Max(1, wanted))) * TurretPaceRule.TimeFactor(pace);

    /// <summary>The rounds in a gun's racks after more were put in: what was there and what came, never more than they hold.</summary>
    public static int AfterRefill(int before, int added, int capacity) => Math.Min(capacity, Math.Max(0, before) + Math.Max(0, added));
}
