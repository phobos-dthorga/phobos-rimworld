using System;
using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// How a yard's maker grades the hull it builds (docs/development/strategic-submarine-other-boats.md, OB5 and OB6): figures from the vessel's Def,
/// every one authored [A].
/// </summary>
/// <param name="QuietPerTechStep">Decibels of quiet a hull gains for each step of its maker's tech above the least that keeps one.</param>
/// <param name="MostTechSteps">The most tech steps that count.</param>
/// <param name="QuietForFortune">Decibels of quiet a hull gains when every town of its maker is in a boom, and loses when every one is in hard times.</param>
public readonly record struct VesselGradeFigures(double QuietPerTechStep, int MostTechSteps, double QuietForFortune);

/// <summary>
/// Who keeps a vessel of a kind, where, and how well it is built (Framework 0.804.0; docs/development/strategic-submarine-other-boats.md, slice sub-s11).
/// Game-free: tech levels are the game's <c>TechLevel</c> as numbers, towns are IDs and head counts. Never saved.
/// <para>The owner's answer to card sh-sister-sails (20 Dec 2026): <b>industrial factions with a coast</b>, never tribes. The owner's answer to
/// sh-sister-differs the same day: <b>her figures follow the faction that built her</b>, "a richer faction's quieter, a poorer one's louder".</para>
/// </summary>
public static class FactionVesselRule
{
    /// <summary>
    /// Whether a faction keeps a vessel of this kind: one of the world's own humanlike factions (not the player's, not hidden, not beaten) at the
    /// kind's least tech level or above, with at least one town on a coast to berth her.
    /// </summary>
    public static bool Keeps(int techLevel, int leastTechLevel, bool player, bool hidden, bool defeated, bool humanlike, bool coastTown) =>
        !player && !hidden && !defeated && humanlike && coastTown && techLevel >= leastTechLevel;

    /// <summary>A faction's fortune from its towns: the share in a boom less the share in hard times, from -1 to 1; 0 with no towns.</summary>
    public static double Fortune(int boomTowns, int hardTowns, int towns) =>
        towns <= 0 ? 0 : Math.Clamp((boomTowns - hardTowns) / (double)towns, -1, 1);

    /// <summary>
    /// The quiet a maker's yard gives the hull against her class's own figure, in decibels: more for a richer or more advanced maker, less for a
    /// poorer one. Positive is quieter (her quiet budget's own sense); a maker at the least tech in ordinary times gives 0.
    /// </summary>
    public static double QuietDecibels(int techLevel, int leastTechLevel, double fortune, VesselGradeFigures f)
    {
        int steps = Math.Clamp(techLevel - leastTechLevel, 0, Math.Max(0, f.MostTechSteps));
        return steps * f.QuietPerTechStep + Math.Clamp(fortune, -1, 1) * f.QuietForFortune;
    }

    /// <summary>Whether a vessel lost or taken has been replaced by now: once the build's days have passed since it ended.</summary>
    public static bool Rebuilt(int endedAt, int now, int buildTicks) => endedAt >= 0 && now - endedAt >= Math.Max(0, buildTicks);

    /// <summary>
    /// Her home among a faction's coast towns: the one with the most people, the lowest ID among equals; -1 with none. The town she berths at
    /// now keeps her while it is still a coast town of the faction's (<paramref name="current"/>), so she is never moved for a head count.
    /// </summary>
    public static int Home(IReadOnlyList<(int Id, int People)> coastTowns, int current = -1)
    {
        int best = -1, most = int.MinValue;
        foreach ((int id, int people) in coastTowns)
        {
            if (id == current) return current;
            if (people > most || (people == most && id < best))
            {
                best = id;
                most = people;
            }
        }
        return best;
    }
}

/// <summary>A rectangle of open water for a hull: its lowest corner, its size on the map, and whether her length lies along x.</summary>
public readonly record struct BerthSpot(int MinX, int MinZ, int Width, int Height, bool AlongX)
{
    /// <summary>Her centre cell, as the game reads an odd footprint: the middle cell of each side.</summary>
    public int CentreX => MinX + Width / 2;
    public int CentreZ => MinZ + Height / 2;
}

/// <summary>
/// Where a large hull can lie on a map's water (Framework 0.804.0; docs/development/strategic-submarine-other-boats.md, OB7): the rectangle of her
/// footprint, either way round, all of it open with a margin of open water round it inside the map, nearest a target cell. Game-free, on a grid of
/// open cells (water she may sail, nothing built on it), row by row. One pass over the grid makes a table of sums, so each rectangle is tested in
/// four look-ups: a map of 325 by 325 is about 200,000 tests, once, when the map is made.
/// </summary>
public static class BerthSpotRule
{
    /// <summary>The table of sums: entry (x, z) holds the open cells below and left of it, (width + 1) by (height + 1).</summary>
    public static int[] Sums(bool[] open, int width, int height)
    {
        var sums = new int[(width + 1) * (height + 1)];
        for (int z = 0; z < height; z++)
        {
            int row = 0;
            for (int x = 0; x < width; x++)
            {
                if (open[z * width + x]) row++;
                sums[(z + 1) * (width + 1) + x + 1] = sums[z * (width + 1) + x + 1] + row;
            }
        }
        return sums;
    }

    /// <summary>The open cells in a rectangle, from the table of sums.</summary>
    public static int OpenIn(int[] sums, int width, int minX, int minZ, int w, int h)
    {
        int stride = width + 1;
        return sums[(minZ + h) * stride + minX + w] - sums[minZ * stride + minX + w] - sums[(minZ + h) * stride + minX] + sums[minZ * stride + minX];
    }

    /// <summary>
    /// The spot nearest the target for a hull of this beam and length, with <paramref name="margin"/> cells of open water round her, or null when the
    /// map has none. Her length along z is tried as well as along x; the nearer centre wins, along z first among equals.
    /// </summary>
    public static BerthSpot? Nearest(bool[] open, int width, int height, int beam, int length, int targetX, int targetZ, int margin)
    {
        if (beam <= 0 || length <= 0 || open.Length != width * height) return null;
        int[] sums = Sums(open, width, height);
        BerthSpot? best = null;
        long bestDistance = long.MaxValue;
        foreach (bool alongX in new[] { false, true })
        {
            int w = alongX ? length : beam, h = alongX ? beam : length;
            int outerW = w + 2 * margin, outerH = h + 2 * margin;
            if (outerW > width || outerH > height) continue;
            for (int z = 0; z + outerH <= height; z++)
            {
                for (int x = 0; x + outerW <= width; x++)
                {
                    if (OpenIn(sums, width, x, z, outerW, outerH) != outerW * outerH) continue;
                    var spot = new BerthSpot(x + margin, z + margin, w, h, alongX);
                    long dx = spot.CentreX - targetX, dz = spot.CentreZ - targetZ, distance = dx * dx + dz * dz;
                    if (distance >= bestDistance) continue;
                    bestDistance = distance;
                    best = spot;
                }
            }
        }
        return best;
    }
}
