using System;
using Phobos.Framework.Space;
using RimWorld;
using Verse;

namespace DthorgaSatelliteExample;

/// <summary>
/// The beacon in orbit: a thing in a real orbit, on the satellite kit's base. The base keeps the orbit, works out where it is from the clock,
/// walks it to the tile beneath it every 250 ticks, and saves it under the kit's own names. This class gives only its kind, height and lap.
/// </summary>
public class WorldObject_Beacon : WorldObject_PhobosSpaceThing
{
    // The planet's radius and its gravity (GM), taken as Earth's: an approximation.
    const double PlanetRadiusMetres = 6_371_000, PlanetGm = 3.986e14;

    static int lapTicks;

    /// <summary>Its kind, which says how high it flies and how the planner draws it.</summary>
    public override PhobosSpaceKindDef? Kind => BeaconDefOf.DthorgaSatelliteExample_BeaconKind;

    /// <summary>Its height above the ground: its kind's.</summary>
    public override double HeightMetres => Kind!.heightMetres;

    /// <summary>One lap round the planet, in ticks, by Kepler's third law: at 500 km about 95 minutes, about 3,950 ticks (2,500 an hour).</summary>
    public override int LapTicks => lapTicks > 0 ? lapTicks : lapTicks = Math.Max(1, (int)Math.Round(
        2 * Math.PI * Math.Sqrt(Math.Pow(PlanetRadiusMetres + HeightMetres, 3) / PlanetGm) / 3600 * GenDate.TicksPerHour));
}

/// <summary>The example's Defs that its code names.</summary>
[DefOf]
public static class BeaconDefOf
{
    public static PhobosSpaceKindDef DthorgaSatelliteExample_BeaconKind = null!;

    static BeaconDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(BeaconDefOf));
}
