using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// How a vehicle finds its way off a map (Framework 0.694.1; the owner's report of 15 Dec 2026: a tractor on a supply run, driven over a radio
/// link, "keeps complaining about how it cannot find a way off the colony map"), game-free. Sides are numbered as the game's Rot4: 0 north,
/// 1 east, 2 south, 3 west. Vehicle Framework keeps a vehicle's centre a padding inside each edge so its body fits on the map; the padding
/// is Vehicle Framework's own figure, passed in. The figures here are an agent's choice, for the owner to revise
/// (docs/development/vehicle-road-work.md, "Leaving a map").
/// </summary>
public static class MapExitRule
{
    /// <summary>How far apart, in cells, the places tested along one side are: a vehicle is at least three cells wide.</summary>
    public const int StepCells = 4;

    /// <summary>How many places along one side are tested for a way there, nearest first: each test is Vehicle Framework's region search.</summary>
    public const int MostTestsPerSide = 12;

    /// <summary>How many ways out it tries to drive before it waits and says why.</summary>
    public const int MostDriveTries = 4;

    /// <summary>How far a side lies from a cell: the cells between it and the map's last row or column on that side.</summary>
    public static int DistanceToSide(int side, int x, int z, int width, int height) => side switch
    {
        0 => height - 1 - z,
        1 => width - 1 - x,
        2 => z,
        _ => x,
    };

    /// <summary>
    /// Whether a vehicle whose centre is this far from a side may leave through it from where it stands: within its own length of the line
    /// Vehicle Framework would send it to, the same allowance a vehicle driving to its exit has on arriving there.
    /// </summary>
    public static bool AtSide(int distanceToSide, int padding, int length) => distanceToSide >= 0 && distanceToSide <= padding + System.Math.Max(1, length);

    /// <summary>The four sides, the nearest to the cell first; a tie keeps the game's order (north, east, south, west).</summary>
    public static int[] SidesNearestFirst(int x, int z, int width, int height)
    {
        var sides = new[] { 0, 1, 2, 3 };
        System.Array.Sort(sides, (a, b) =>
        {
            int byDistance = DistanceToSide(a, x, z, width, height).CompareTo(DistanceToSide(b, x, z, width, height));
            return byDistance != 0 ? byDistance : a.CompareTo(b);
        });
        return sides;
    }

    /// <summary>
    /// The places along a side to test, nearest to <paramref name="from"/> first and then alternately beyond and before it, every
    /// <paramref name="step"/> cells, kept within <paramref name="min"/> and <paramref name="max"/> (the padded ends of the side), at most
    /// <paramref name="most"/> of them, none twice.
    /// </summary>
    public static List<int> AlongSide(int from, int min, int max, int step, int most)
    {
        var found = new List<int>();
        if (max < min || most <= 0) return found;
        step = System.Math.Max(1, step);
        int start = System.Math.Min(max, System.Math.Max(min, from));
        found.Add(start);
        for (int k = 1; found.Count < most; k++)
        {
            int beyond = start + k * step;
            int before = start - k * step;
            if (beyond > max && before < min) break;
            if (beyond <= max) found.Add(beyond);
            if (before >= min && found.Count < most) found.Add(before);
        }
        return found;
    }
}
