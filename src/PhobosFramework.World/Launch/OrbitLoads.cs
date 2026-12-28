using System;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// A satellite fired from a launch tube (Framework 0.766.0; docs/development/strategic-submarine-tubes.md, TB19, after the small satellites real
/// missile boats have put up). The Framework holds the satellite kit's launch (<see cref="Phobos.Framework.Space.Orbit"/>), but what a satellite
/// is, its call sign and its letter are the mod's that made it: D'thorga Signals and Society sets <see cref="PutUp"/>. Without such a mod no item
/// is a satellite load, and a tube says so.
/// <para>Cost: nothing between launches.</para>
/// </summary>
public static class OrbitLoads
{
    /// <summary>Puts this item in orbit over a tile, fired by the named boat, sending its own letter; true when it went up. Null without a mod
    /// that makes satellites.</summary>
    public static Func<ThingDef, PlanetTile, string, bool>? PutUp;

    /// <summary>The same for a planned launch (Framework 0.846.0; LC13a in docs/development/launch-control.md), on a heading in radians or into a
    /// geostationary slot in degrees. Null where the mod that makes satellites sets only <see cref="PutUp"/>: a tube then serves no mission.</summary>
    public static Func<ThingDef, PlanetTile, string, float, float, bool>? PutUpAimed;

    /// <summary>Why a satellite cannot be fired from this tile now, or null.</summary>
    public static string? Refusal(PlanetTile from)
    {
        if (PutUp == null) return "PhobosTubes_NoOrbit".Translate().Resolve();
        if (!from.Valid || !WorldPlaces.OnSurface(from)) return "PhobosTubes_OrbitNotHere".Translate().Resolve();
        return null;
    }
}
