using System;
using System.Collections.Generic;
using HarmonyLib;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.Services;

/// <summary>
/// Orbital surveillance (Radio 0.96.0; docs/development/radar-and-air-defence.md, row RD33; the owner's words of 30 Nov 2026: "you can only
/// DISCOVER orbital objects with the help of RADAR! Maybe even SEE them too! Both of these will be gated behind a setting"). Two settings,
/// both off as the owner chose:
/// <list type="bullet">
/// <item>"Orbital objects are found only by radar": an object in orbit is hidden on the world map until it is discovered.</item>
/// <item>"Orbital objects show only while a radar covers them": a discovered object is shown only while a surveillance radar sees it.</item>
/// </list>
/// An object is discovered when a long-range radar with the space-surveillance upgrade sees it, when a quest points to it (the owner's
/// card: "quests and scanners reveal theirs"; the orbital scanner's finds are quests), or when the player has a map there (the owner's
/// card: flying anywhere stays allowed, and landing discovers the place). The player's own things in orbit are never hidden.
/// <para>How a radar sees into orbit: from its tile, an object is above the horizon when the angle between them at the planet's centre is
/// small enough for the orbit's height, and near enough when the straight-line distance is within the radar sum's range for the object's
/// size (<see cref="SpaceSightRule"/>). Rain and clutter are left out [simplification].</para>
/// <para>Cost: with both settings off, one flag read wherever the game asks whether a world object is hidden, and nothing else. With one
/// on: a look every 250 ticks over the orbit's objects (a few dozen) for each surveillance radar (one or two), and two set lookups an
/// object a frame while the world map is open.</para>
/// </summary>
public class GameComponent_PhobosOrbitWatch : GameComponent
{
    /// <summary>The upgrade's figure on a radar: 1 when space surveillance is fitted.</summary>
    public const string SurveillanceFigure = "spaceSurveillance";
    private const int LookTicks = 250;

    private HashSet<int> discovered = new();
    private readonly HashSet<int> covered = new();
    private static GameComponent_PhobosOrbitWatch? current;

    public GameComponent_PhobosOrbitWatch(Game game) => current = this;

    public static GameComponent_PhobosOrbitWatch? Current => current ??= Verse.Current.Game?.GetComponent<GameComponent_PhobosOrbitWatch>();

    /// <summary>Either setting is on. Read first, everywhere, so the feature costs nothing while off.</summary>
    public static bool Active => RadioMod.Settings.orbitFoundOnlyByRadar || RadioMod.Settings.orbitShownOnlyWhileCovered;

    public bool Discovered(WorldObject thing) => discovered.Contains(thing.ID);

    /// <summary>Whether the player knows of something in orbit (Radio 0.413.0, RS21): always, unless it is found only by radar and no radar has.</summary>
    public static bool Known(WorldObject thing) => !RadioMod.Settings.orbitFoundOnlyByRadar || Current?.discovered.Contains(thing.ID) == true;

    /// <summary>What it watches: what is on Odyssey's orbit, and (Radio 0.413.0, RS21) another faction's satellite of the kit's, which stands on the surface tile beneath it.</summary>
    static bool Watched(WorldObject thing) => thing is WorldObject_PhobosSpaceThing { Ours: false }
        || PlanetLayerDefOf.Orbit != null && thing.Tile.Valid && thing.Tile.LayerDef == PlanetLayerDefOf.Orbit;

    /// <summary>Whether the world map should hide this object now.</summary>
    public static bool Hides(WorldObject thing)
    {
        if (!Active || thing == null || !thing.Tile.Valid || !Watched(thing)) return false;
        if (Current is not { } watch || AlwaysShown(thing)) return false;
        var settings = RadioMod.Settings;
        if (settings.orbitFoundOnlyByRadar && !watch.discovered.Contains(thing.ID)) return true;
        return settings.orbitShownOnlyWhileCovered && !watch.covered.Contains(thing.ID);
    }

    /// <summary>The player's own things, places the player has a map, anything a quest points to, and our own radar contacts.</summary>
    private static bool AlwaysShown(WorldObject thing) =>
        (thing.Faction != null && thing.Faction.IsPlayer) || thing is MapParent { HasMap: true } || !thing.questTags.NullOrEmpty()
        || thing is WorldObject_PhobosRadarContact;

    public override void GameComponentTick()
    {
        if (!Active || Find.TickManager.TicksGame % LookTicks != 0) return;
        Look();
    }

    /// <summary>Works out which objects in orbit the colony's surveillance radars see now, and discovers those new to it.</summary>
    private void Look()
    {
        covered.Clear();
        List<CompRadar>? eyes = null;
        foreach (Map map in Find.Maps)
        {
            if (map.GetComponent<MapComponent_PhobosRadar>() is not { } picture) continue;
            foreach (CompRadar radar in picture.Radars)
            {
                if (radar.Working && radar.parent.Faction == Faction.OfPlayer && RadioUpgrades.Figure(radar.parent, SurveillanceFigure, 0f) >= 1f)
                    (eyes ??= new List<CompRadar>()).Add(radar);
            }
        }
        var rules = RadioRulesDef.Current;
        WorldGrid grid = Find.WorldGrid;
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
        {
            if (!thing.Tile.Valid || !Watched(thing)) continue;
            if (AlwaysShown(thing))
            {
                // A place the player has been, or a quest named, stays known afterwards.
                discovered.Add(thing.ID);
                continue;
            }
            if (eyes == null) continue;
            // Radio 0.413.0: a satellite of the kit's is seen at its own place and height, not its tile's and the rules' one orbit.
            Vector3 there = thing is WorldObject_PhobosSpaceThing up ? up.Direction : grid.GetTileCenter(thing.Tile);
            double height = thing is WorldObject_PhobosSpaceThing high ? high.HeightMetres : rules.orbitHeightMetres;
            foreach (CompRadar radar in eyes)
            {
                PlanetTile home = radar.parent.Map.Tile;
                if (!home.Valid) continue;
                double angle = Vector3.Angle(grid.GetTileCenter(home), there) * Mathf.Deg2Rad;
                if (!SpaceSightRule.Sees(angle, rules.orbitPlanetRadiusMetres, height, radar.ClearRangeMetres(rules.orbitObjectSquareMetres))) continue;
                covered.Add(thing.ID);
                if (discovered.Add(thing.ID)) Found(thing, radar);
                break;
            }
        }
    }

    private static void Found(WorldObject thing, CompRadar radar)
    {
        if (RadioMod.Settings.orbitFoundOnlyByRadar)
            Messages.Message("PhobosOrbit_Found".Translate(radar.parent.LabelShort.Named("RADAR"), thing.LabelCap.Named("WHAT")),
                new LookTargets(new GlobalTargetInfo(thing)), MessageTypeDefOf.PositiveEvent, false);
        if (Seen.Wants("radio.orbit-found", radar.parent)) Seen.Note("radio.orbit-found", radar.parent, thing.LabelCap);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref discovered, "PhobosOrbit_Discovered", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) discovered ??= new HashSet<int>();
        current = this;
    }
}

/// <summary>
/// The one place the world map asks whether to show an object (Radio 0.96.0, RD33): its expanding icon, the click and the box selection all
/// go through <c>WorldObjectSelectionUtility.HiddenBehindTerrainNow</c>, and the game draws nothing else for an object in space. A postfix:
/// an object orbital surveillance hides counts as hidden. With both settings off it reads one flag and changes nothing.
/// </summary>
[HarmonyPatch(typeof(WorldObjectSelectionUtility), nameof(WorldObjectSelectionUtility.HiddenBehindTerrainNow), new[] { typeof(WorldObject) })]
internal static class Patch_HiddenBehindTerrainNow_OrbitWatch
{
    public static void Postfix(WorldObject o, ref bool __result)
    {
        if (__result || !GameComponent_PhobosOrbitWatch.Active) return;
        if (GameComponent_PhobosOrbitWatch.Hides(o)) __result = true;
    }
}
