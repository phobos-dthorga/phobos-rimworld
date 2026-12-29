using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The figures of fallout lying over the world's tiles (Framework 0.973.0; WM37 in docs/development/strategic-submarine-world.md), 30 km each. All authored [A], after
/// the shape of a real ground burst's fallout: a plume downwind, far longer than it is wide, whose rate falls by about three for each 45 km (Glasstone and Dolan, The
/// Effects of Nuclear Weapons, 1977, chapter IX, its idealised patterns). They live on <c>PhobosWorldFalloutRulesDef</c>, so a pack of Defs can change them.
/// </summary>
public sealed class WorldFalloutFigures
{
    /// <summary>How far downwind the plume lies, in tiles.</summary>
    public float plumeTiles = 6f;
    /// <summary>The tiles over which the plume's rate falls to 1/e, going downwind.</summary>
    public float plumeFallTiles = 1.5f;
    /// <summary>Half the plume's width at the burst, in tiles, and how much wider it is for each tile downwind.</summary>
    public float plumeHalfWidth = 0.5f, plumeWidens = 0.15f;
    /// <summary>The dose rate at which a farm loses its whole harvest, in grays an hour: 10 mGy, a dose nobody could work in for a season.</summary>
    public float farmsLostAt = 0.01f;
    /// <summary>The dose rate below which a farm loses nothing, in grays an hour: 10 µGy, the rate at which our fallout is let go on a map too.</summary>
    public float farmsSafeAt = 1e-5f;
}

/// <summary>
/// Where one nuclear burst's fallout lies over the world, and what it costs a farm there (WM37): all from where it burst, the wind that carried it and how long ago. Its
/// rate is the same as on an open map: whole at the burst, a share beside it, falling with age by <see cref="FalloutRule.RateAt"/>. Game-free; nothing rolled.
/// </summary>
public static class WorldFalloutRule
{
    /// <summary>Within this many tiles a place is the burst's own.</summary>
    const double SamePlace = 0.5;

    /// <summary>
    /// The share of the burst's own rate that lies on a place <paramref name="tiles"/> from it, at <paramref name="bearing"/> from it (degrees clockwise from north), the
    /// plume going <paramref name="heading"/>: all of it at the burst, <paramref name="besideShare"/> within <paramref name="besideTiles"/> all round, and the plume downwind.
    /// </summary>
    public static double Share(double tiles, double bearing, double heading, double besideShare, double besideTiles, WorldFalloutFigures f)
    {
        if (double.IsNaN(tiles) || double.IsInfinity(tiles)) return 0;
        if (tiles <= SamePlace) return 1;
        double beside = tiles <= besideTiles ? besideShare : 0;
        double off = (bearing - heading) * Math.PI / 180, along = tiles * Math.Cos(off), across = tiles * Math.Sin(off);
        if (along <= 0 || tiles > f.plumeTiles || f.plumeFallTiles <= 0f || f.plumeHalfWidth <= 0f) return beside;
        double wide = across / (f.plumeHalfWidth + Math.Max(0f, f.plumeWidens) * along);
        return Math.Max(beside, besideShare * Math.Exp(-Math.Max(0, along - 1) / f.plumeFallTiles) * Math.Exp(-wide * wide));
    }

    /// <summary>
    /// The share of its harvest a farm loses at this dose rate, 0 to 1: nothing below what is safe, all of it from the rate no one could work in, and between them by how
    /// many times ten the rate is, since fallout falls away by tenths.
    /// </summary>
    public static double FarmLoss(double graysPerHour, WorldFalloutFigures f)
    {
        if (graysPerHour <= f.farmsSafeAt || f.farmsSafeAt <= 0f) return 0;
        if (graysPerHour >= f.farmsLostAt) return 1;
        return Math.Log10(graysPerHour / f.farmsSafeAt) / Math.Log10(f.farmsLostAt / f.farmsSafeAt);
    }

    /// <summary>Whether ground at this dose rate still costs a farm some of its harvest: for as long as it does, whoever was struck, or lay under the plume, minds it.</summary>
    public static bool Spoils(double graysPerHour, WorldFalloutFigures f) => FarmLoss(graysPerHour, f) > 0;

    /// <summary>The days until a place where the burst's first-hour rate was this is safe to farm again.</summary>
    public static double DaysUntilSafe(double graysPerHourAtFirstHour, WorldFalloutFigures f) =>
        graysPerHourAtFirstHour <= f.farmsSafeAt ? 0 : FalloutRule.HoursUntil(f.farmsSafeAt, graysPerHourAtFirstHour) / 24;
}
