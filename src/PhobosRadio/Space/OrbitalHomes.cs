using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;

namespace Phobos.Radio.Services;

/// <summary>
/// A home in orbit that circles the planet (Radio 0.261.0; docs/development/radio-from-orbit.md, OH6; the owner's word of 6 Dec 2026: "Setting,
/// on by default, but otherwise configured by the player in the first time setup wizard"). With the setting on, a home of the player's in orbit
/// has an orbit as a satellite has: a great circle through the tile it parked over, at a heading taken from its map's ID, one lap at the
/// satellites' own lap setting, turning from the tick its map was made there, over a planet that turns under it once a day. Moving it makes a
/// new map, so a new orbit. Off, it stays over its tile, as before.
/// <para>
/// Every radio rule asks <see cref="SpacePath.Centre"/> where a place is, so its contacts with the ground become passes by themselves: mail,
/// calls, faction calls and the convoy's reach wait for one. The world map still draws the ship where the game parked it [simplification],
/// and a satellite's crosslink to it is still worked out from its parked tile [simplification].
/// </para>
/// <para>While Hard Burn is active it is held off, whatever the setting says (Radio 0.598.0, HB3; <see cref="HeldSettings"/>).</para>
/// <para>Cost: with the setting off, one flag. On, a tile in orbit is looked up once a tick (a walk over the maps), a few trigonometric
/// functions when it is a circling home; a tile on the ground reads one flag on the layer.</para>
/// </summary>
public static class OrbitalHomes
{
    /// <summary>Whether homes in orbit circle the planet: the setting, unless another mod holds it (<see cref="HeldSettings"/>).</summary>
    public static bool On => HeldSettings.OrbitalHomesCircle.Allows(RadioMod.Settings.orbitalHomesCircle);

    /// <summary>Whether a map is a home that circles now.</summary>
    public static bool Circles(Map? map) => On && map is { IsPlayerHome: true } && SpacePath.InSpace(map.Tile);

    static int keptTick = -1;
    static readonly Dictionary<PlanetTile, Vector3?> kept = new();

    /// <summary>The direction from the planet's centre to a circling home at a tile now, or null: not one, or the setting off.</summary>
    public static Vector3? DirectionOf(PlanetTile tile)
    {
        if (!On || !SpacePath.InSpace(tile) || Current.ProgramState != ProgramState.Playing) return null;
        int now = Find.TickManager.TicksGame;
        if (now != keptTick)
        {
            kept.Clear();
            keptTick = now;
        }
        if (kept.TryGetValue(tile, out Vector3? known)) return known;
        Vector3? found = HomeAt(tile) is { } home ? DirectionAt(home, now) : null;
        kept[tile] = found;
        return found;
    }

    /// <summary>The circling home at a tile, or null.</summary>
    static Map? HomeAt(PlanetTile tile)
    {
        foreach (Map map in Find.Maps)
            if (map.Tile == tile && Circles(map)) return map;
        return null;
    }

    /// <summary>Where a circling home stands at a tick of the game: straight over its tile the tick its map was made, and on round from there.</summary>
    public static Vector3 DirectionAt(Map home, int tick)
    {
        var (u, v) = Plane(home);
        long since = tick - home.generationTick;
        Vec3 d = SatelliteOrbitRule.Direction(u, v, SatelliteOrbitRule.Phase(since, Satellites.LapTicks), SatelliteOrbitRule.TurnRadians(since, GenDate.TicksPerDay));
        return new Vector3((float)d.X, (float)d.Y, (float)d.Z);
    }

    /// <summary>Its orbit's two axes: over its tile, heading a way taken from its map's ID [A: as good as any, and steady across saves].</summary>
    public static (Vec3 U, Vec3 V) Plane(Map home)
    {
        Vector3 over = Find.WorldGrid.GetTileCenter(home.Tile).normalized;
        double heading = (uint)Gen.HashCombineInt(home.uniqueID, 0x0B17) % 3600u / 3600.0 * 2.0 * System.Math.PI;
        return SatelliteOrbitRule.Plane(new Vec3(over.x, over.y, over.z), heading);
    }

    /// <summary>Its passes over a place on the ground, as a satellite's, found once a day and kept (SPL3); times in ticks since its map was made.</summary>
    static readonly TickCache<(Map Home, PlanetTile Ground, int Lap), SkyTrack?> passes = new(GenDate.TicksPerDay, 64);

    public static SkyTrack? Over(Map home, PlanetTile ground) => passes.Get((home, ground, Satellites.LapTicks), static key =>
    {
        var (u, v) = Plane(key.Home);
        return SatelliteSky.TrackFor(key.Ground, false, Vector3.zero, u, v, RadioRulesDef.Current.orbitHeightMetres, 0.0, key.Lap);
    });

    /// <summary>How far a held home may stand from straight over its tile, as the cosine of the angle: rounding, and no more.</summary>
    const float OverItsTile = 0.99999f;

    /// <summary>For the test list: a home in orbit whose circling is held stands straight over its tile, as every radio rule asks where it is.</summary>
    internal static void NoteHeld(MapParent parent)
    {
        if (!parent.HasMap || !parent.Map.IsPlayerHome || !SpacePath.InSpace(parent.Tile)) return;
        float cosine = Vector3.Dot(SpacePath.Centre(parent.Tile).normalized, Find.WorldGrid.GetTileCenter(parent.Tile).normalized);
        bool held = cosine >= OverItsTile;
        string chosen = RadioMod.Settings.orbitalHomesCircle ? "setting on" : "setting off";
        if (Seen.WantsResult("radio.orbital-home-held", held, null, chosen))
            Seen.Result("radio.orbital-home-held", held, null, parent.LabelCap, chosen);
    }

    /// <summary>
    /// The lines for its inspect pane: what it is over now, and its pass over the colony's first home on the ground, now or next. Null when it
    /// does not circle.
    /// </summary>
    public static string? InspectText(MapParent parent)
    {
        if (!parent.HasMap || !Circles(parent.Map)) return null;
        Map home = parent.Map;
        string text = "PhobosRadioOrbit_Circling".Translate(WorldDistance.Where(home.Tile).Named("WHERE")).Resolve();
        Map? ground = Find.Maps.FirstOrDefault(static map => map.IsPlayerHome && WorldPlaces.OnSurface(map.Tile));
        if (ground?.Parent == null || Over(home, ground.Tile) is not { } track) return text;
        double since = Find.TickManager.TicksGame - home.generationTick;
        var (rises, sets) = track.PassAt(since);
        NamedArgument place = ground.Parent.LabelCap.Named("HOME");
        return text + "\n" + (rises <= since
            ? "PhobosRadioOrbit_PassNow".Translate(place, ((int)(sets - since)).ToStringTicksToPeriod().Named("TIME"))
            : "PhobosRadioOrbit_PassNext".Translate(place, ((int)(rises - since)).ToStringTicksToPeriod().Named("TIME"),
                ((int)(sets - rises)).ToStringTicksToPeriod().Named("LENGTH"))).Resolve();
    }
}

/// <summary>
/// A circling home's inspect pane says what it is over and its next pass (Radio 0.261.0, OH6). With the setting off it reads one flag. Another people's town
/// says what it is building, and why (Radio 0.543.0, world industry IN5), while a mod keeps towns' halls.
/// </summary>
[HarmonyPatch(typeof(MapParent), nameof(MapParent.GetInspectString))]
internal static class Patch_MapParent_GetInspectString_OrbitalHomes
{
    public static void Postfix(MapParent __instance, ref string __result)
    {
        if (__instance is Settlement town && Services.WorldIndustry.MapLine(town) is { } works)
        {
            __result = __result.NullOrEmpty() ? works : __result + "\n" + works;
            return;
        }
        if (HeldSettings.OrbitalHomesCircle.Held && Seen.OnThisFrame) OrbitalHomes.NoteHeld(__instance);
        if (!OrbitalHomes.On || OrbitalHomes.InspectText(__instance) is not { } line) return;
        __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
    }
}
