using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A smooth field over the planet, fixed by the world's seed, one for each ore (Framework 0.770.0; docs/development/world-industry.md, IN26),
/// game-free. **The one exception to "honest data, not dice" in the ground sheet, which the owner accepted** (17 Dec 2026): the game holds no ore
/// figure for a tile, and picks a mineral-rich tile's mineral from a field on the tile's centre in the same way. Drawn from the seed alone, it
/// never rolls again: the same world gives the same field every time it is asked, and neighbouring tiles get nearly the same value, so a world
/// has ore country (a steel valley, a silver range).
/// <para>Value noise: a value fixed at each corner of a lattice of cubes, eased between them, in two octaves. **Each ore's field is salted by its own
/// name**, so a mod that adds an ore leaves every other ore's field as it was.</para>
/// </summary>
public static class OreFieldRule
{
    /// <summary>
    /// How many lattice cells span the planet's radius. **An authored figure** [A]: about 6 of the game's world units a cell on its planet of
    /// radius 100, or about 13 tiles on a world of full coverage, so an ore's country is some tens of tiles across. The game's own mineral-rich
    /// field is finer (0.4 a unit), because it picks one feature, not a country.
    /// </summary>
    public const double CellsPerRadius = 16;

    /// <summary>How much the finer octave adds to the broad one [A]: enough to break a country's edge, too little to scatter it.</summary>
    public const double FineShare = 0.3;

    /// <summary>The field's value at a point on the planet, 0 to 1, for an ore named <paramref name="ore"/>. The point need not be on the unit sphere; only its direction counts.</summary>
    public static double Value(int worldSeed, string ore, double x, double y, double z)
    {
        double length = Math.Sqrt(x * x + y * y + z * z);
        if (length <= 0) return 0.5;
        int salt = unchecked(StableHash(ore) * 31 + worldSeed);
        double ux = x / length * CellsPerRadius, uy = y / length * CellsPerRadius, uz = z / length * CellsPerRadius;
        double broad = Noise(salt, ux, uy, uz);
        double fine = Noise(unchecked(salt + 7919), ux * 2, uy * 2, uz * 2);
        return (broad * (1 - FineShare) + fine * FineShare);
    }

    /// <summary>A name's hash that never changes between runs or machines (FNV-1a), unlike <see cref="string.GetHashCode()"/>.</summary>
    public static int StableHash(string text)
    {
        unchecked
        {
            uint hash = 2166136261;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= 16777619;
            }
            return (int)hash;
        }
    }

    /// <summary>Value noise at a point: the eight corners' fixed values, eased between, 0 to 1.</summary>
    static double Noise(int salt, double x, double y, double z)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y), iz = (int)Math.Floor(z);
        double fx = Ease(x - ix), fy = Ease(y - iy), fz = Ease(z - iz);
        double Corner(int dx, int dy, int dz) => Lattice(salt, ix + dx, iy + dy, iz + dz);
        double x00 = Lerp(Corner(0, 0, 0), Corner(1, 0, 0), fx), x10 = Lerp(Corner(0, 1, 0), Corner(1, 1, 0), fx);
        double x01 = Lerp(Corner(0, 0, 1), Corner(1, 0, 1), fx), x11 = Lerp(Corner(0, 1, 1), Corner(1, 1, 1), fx);
        return Lerp(Lerp(x00, x10, fy), Lerp(x01, x11, fy), fz);
    }

    static double Ease(double t) => t * t * (3 - 2 * t);
    static double Lerp(double a, double b, double t) => a + (b - a) * t;

    /// <summary>A corner's fixed value, 0 to 1, from its place and the salt alone.</summary>
    static double Lattice(int salt, int x, int y, int z)
    {
        unchecked
        {
            uint h = (uint)salt;
            h ^= (uint)x * 0x8DA6B343u;
            h ^= (uint)y * 0xD8163841u;
            h ^= (uint)z * 0xCB1AB31Fu;
            h ^= h >> 16;
            h *= 0x7FEB352Du;
            h ^= h >> 15;
            h *= 0x846CA68Bu;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (double)0xFFFFFF;
        }
    }
}
