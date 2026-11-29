using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The shape of one fall of fallout on a map, in cells (Framework 0.390.0; docs/development/ground-fallout.md, slice 1; the owner's go-ahead of
/// 30 Nov 2026). Where it lies: a heavy patch round ground zero, a plume drifting one way, patchy hot spots, and a little everywhere.
/// <see cref="Heading"/> is degrees clockwise from north, as the game's are. Ground zero may lie off the map (fallout drifting in from a
/// neighbouring strike). Every figure but the position, heading and seed is authored.
/// </summary>
public readonly record struct FalloutShape(
    double CentreX,
    double CentreZ,
    double Heading,
    double GroundZeroRadius,
    double PlumeLength,
    double PlumeWidth,
    double PlumeSpread,
    double Patchiness,
    double PatchSize,
    double Everywhere,
    int Seed);

/// <summary>
/// How much of a fall's rate lies on a cell: 1 on the plume's axis at ground zero, more on a hot spot, less away from it (Framework 0.390.0;
/// docs/development/ground-fallout.md). A real fallout pattern is a cigar-shaped plume downwind of the burst, with the heaviest ground round
/// ground zero and patches where rain or the cloud's eddies brought more down (Glasstone and Dolan, The Effects of Nuclear Weapons, 1977,
/// chapter IX, its idealised fallout patterns). Ours is authored after that picture, squeezed onto a map of a few hundred cells:
/// <list type="bullet">
/// <item>round ground zero, a bell falling to 1/e at <see cref="FalloutShape.GroundZeroRadius"/> (none when 0);</item>
/// <item>downwind, the plume: falling to 1/e every <see cref="FalloutShape.PlumeLength"/> cells along its axis, and across it a bell whose
/// 1/e half-width starts at <see cref="FalloutShape.PlumeWidth"/> and grows by <see cref="FalloutShape.PlumeSpread"/> a cell; nothing upwind;</item>
/// <item>a share of <see cref="FalloutShape.Everywhere"/> on every cell (shifting winds, dust raised again);</item>
/// <item>the largest of the three, times hot and cold patches of about <see cref="FalloutShape.PatchSize"/> cells, from 1 - patchiness to
/// 1 + patchiness, by smooth noise from the seed, so the same fall always lies the same way.</item>
/// </list>
/// Game-free; nothing here is saved but the shape's numbers, so a cell's share is worked out when it is wanted.
/// </summary>
public static class FalloutPatternRule
{
    /// <summary>The share of the fall's rate on the cell at (x, z), never below 0.</summary>
    public static double Share(in FalloutShape shape, double x, double z)
    {
        double dx = x - shape.CentreX, dz = z - shape.CentreZ;
        double rad = shape.Heading * Math.PI / 180;
        double ax = Math.Sin(rad), az = Math.Cos(rad);
        double along = dx * ax + dz * az;
        double across = dx * az - dz * ax;

        double groundZero = 0;
        if (shape.GroundZeroRadius > 0)
        {
            double r = Math.Sqrt(dx * dx + dz * dz) / shape.GroundZeroRadius;
            groundZero = Math.Exp(-r * r);
        }

        double plume = 0;
        if (along >= 0 && shape.PlumeLength > 0 && shape.PlumeWidth > 0)
        {
            double width = shape.PlumeWidth + Math.Max(0, shape.PlumeSpread) * along;
            double w = across / width;
            plume = Math.Exp(-along / shape.PlumeLength) * Math.Exp(-w * w);
        }

        double share = Math.Max(Math.Max(groundZero, plume), Math.Max(0, shape.Everywhere));
        if (shape.Patchiness > 0 && shape.PatchSize > 0) share *= 1 + shape.Patchiness * Noise(x / shape.PatchSize, z / shape.PatchSize, shape.Seed);
        return Math.Max(0, share);
    }

    /// <summary>The most any cell can hold: 1, or the everywhere share if larger, times the hottest patch.</summary>
    public static double Most(in FalloutShape shape) =>
        Math.Max(1, shape.Everywhere) * (1 + Math.Max(0, shape.Patchiness));

    /// <summary>Smooth value noise in [-1, 1]: random heights on a grid of whole numbers, blended smoothly between them. Deterministic.</summary>
    public static double Noise(double x, double z, int seed)
    {
        int x0 = (int)Math.Floor(x), z0 = (int)Math.Floor(z);
        double fx = Smooth(x - x0), fz = Smooth(z - z0);
        double a = Lattice(x0, z0, seed), b = Lattice(x0 + 1, z0, seed);
        double c = Lattice(x0, z0 + 1, seed), d = Lattice(x0 + 1, z0 + 1, seed);
        double top = a + (b - a) * fx, bottom = c + (d - c) * fx;
        return top + (bottom - top) * fz;
    }

    static double Smooth(double t) => t * t * (3 - 2 * t);

    /// <summary>A height in [-1, 1] for a grid point, from a hash of its position and the seed.</summary>
    static double Lattice(int x, int z, int seed)
    {
        unchecked
        {
            uint h = (uint)seed * 0x9E3779B1u;
            h ^= (uint)x * 0x85EBCA77u;
            h = (h << 13) | (h >> 19);
            h ^= (uint)z * 0xC2B2AE3Du;
            h ^= h >> 16;
            h *= 0x7FEB352Du;
            h ^= h >> 15;
            h *= 0x846CA68Bu;
            h ^= h >> 16;
            return h / (double)uint.MaxValue * 2 - 1;
        }
    }

    /// <summary>The eighth of the compass a heading points to: 0 north, 1 north-east, and so on clockwise to 7 north-west.</summary>
    public static int CompassPoint(double heading)
    {
        double a = heading % 360;
        if (a < 0) a += 360;
        return (int)Math.Floor((a + 22.5) / 45) % 8;
    }
}
