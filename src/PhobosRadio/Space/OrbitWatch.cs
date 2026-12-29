using System;
using System.Collections.Generic;
using System.Linq;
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
/// <para>What another mod puts up there is asked of <see cref="OrbitThings"/> (Radio 0.603.0; docs/development/things-in-orbit.md): one that mod told the
/// player of is never hidden, one its own rules have found counts as found, and one a ship of the player's sees up there counts as covered.</para>
/// <para>What another mod still hides, the same radars find for it once an hour (Radio 0.604.0, TO5), unless the player turned that off in the settings.</para>
/// <para>How a radar sees into orbit: from its tile, an object is above the horizon when the angle between them at the planet's centre is
/// small enough for the orbit's height, and near enough when the straight-line distance is within the radar sum's range for the object's
/// own size (<see cref="SpaceSightRule"/>, <see cref="OrbitThings.Sees(CompRadar, WorldObject, RadioRulesDef)"/>). Rain and clutter are left out [simplification].</para>
/// <para>Cost: with both settings off, one flag read wherever the game asks whether a world object is hidden, and nothing else. With one
/// on: a look every 250 ticks over the orbit's objects (a few dozen) for each surveillance radar (one or two), and two set lookups an
/// object a frame while the world map is open. The hourly look for hidden places runs only where a mod that hides some is in the game and a
/// surveillance radar works: one angle and one fourth root for each of its hidden places (a handful).</para>
/// </summary>
public class GameComponent_PhobosOrbitWatch : GameComponent
{
    /// <summary>The upgrade's figure on a radar: 1 when space surveillance is fitted.</summary>
    public const string SurveillanceFigure = "spaceSurveillance";
    private const int LookTicks = 250;
    /// <summary>How often the finds whose object has ended are dropped, in ticks: an hour.</summary>
    private const int TidyTicks = 2500;
    /// <summary>When in the hour the radars look for what another mod still hides: away from the tidying, and on one of the looks.</summary>
    private const int HiddenLookAt = 2 * LookTicks;

    // Kept by the object's number. Another mod's things that end and come back as new objects are found by that mod's own rules, so none needs a find kept.
    private HashSet<int> discovered = new();
    private readonly HashSet<int> covered = new();
    // The hits places have taken, by their own keys, for the few that take more than one. Kept until the place breaks up: its object may go and come back.
    private Dictionary<string, int> hits = new();
    /// <summary>What each thing's source said at the last look, by its number, asked again at the next; not saved.</summary>
    private readonly Dictionary<int, OrbitFacts> facts = new();
    /// <summary>The sources have been read since this game was started or loaded; not saved.</summary>
    private bool sourcesRead;
    private static GameComponent_PhobosOrbitWatch? current;

    public GameComponent_PhobosOrbitWatch(Game game) => current = this;

    public static GameComponent_PhobosOrbitWatch? Current => current ??= Verse.Current.Game?.GetComponent<GameComponent_PhobosOrbitWatch>();

    /// <summary>Either setting is on. Read first, everywhere, so the feature costs nothing while off.</summary>
    public static bool Active => RadioMod.Settings.orbitFoundOnlyByRadar || RadioMod.Settings.orbitShownOnlyWhileCovered;

    public bool Discovered(WorldObject thing) => discovered.Contains(thing.ID);

    /// <summary>
    /// Whether the player knows of something in orbit (Radio 0.413.0, RS21): always, unless it is found only by radar, no radar has, and the mod
    /// that made it neither told of it nor found it by its own rules (Radio 0.603.0).
    /// </summary>
    public static bool Known(WorldObject thing) => !RadioMod.Settings.orbitFoundOnlyByRadar || Current?.Knows(thing) == true;

    private bool Knows(WorldObject thing) => discovered.Contains(thing.ID) || Facts(thing) is { Told: true } or { FoundByItsOwnRules: true };

    /// <summary>What its source says of it. Asked once a look, since the world map asks for every object at every frame.</summary>
    private OrbitFacts Facts(WorldObject thing)
    {
        if (facts.TryGetValue(thing.ID, out OrbitFacts known)) return known;
        if (!sourcesRead) ReadSources();
        return facts[thing.ID] = OrbitThings.Facts(thing);
    }

    private void ReadSources()
    {
        OrbitThings.LookStarts();
        sourcesRead = true;
    }

    /// <summary>What it watches: what is on Odyssey's orbit, and (Radio 0.413.0, RS21) another faction's satellite of the kit's, which stands on the surface tile beneath it.</summary>
    static bool Watched(WorldObject thing) => thing is WorldObject_PhobosSpaceThing { Ours: false } || OrbitThings.OnOrbitLayer(thing);

    /// <summary>How many missiles have struck a place, by its own key (Radio 0.605.0, TO10).</summary>
    public int HitsOn(string key) => hits.TryGetValue(key, out int taken) ? taken : 0;

    /// <summary>One more missile strikes it; how many have by now.</summary>
    internal int Hit(string key) => hits[key] = HitsOn(key) + 1;

    /// <summary>It has broken up: its hits are dropped.</summary>
    internal void ForgetHits(string key) => hits.Remove(key);

    /// <summary>Whether the world map should hide this object now.</summary>
    public static bool Hides(WorldObject thing)
    {
        if (!Active || thing == null || !thing.Tile.Valid || !Watched(thing)) return false;
        if (Current is not { } watch || AlwaysShown(thing)) return false;
        var settings = RadioMod.Settings;
        if (watch.Facts(thing).Told) return false;
        if (settings.orbitFoundOnlyByRadar && !watch.Knows(thing)) return true;
        return settings.orbitShownOnlyWhileCovered && !watch.covered.Contains(thing.ID) && !watch.Facts(thing).InAShipsSight;
    }

    /// <summary>The player's own things, places the player has a map, anything a quest points to, and our own radar contacts.</summary>
    private static bool AlwaysShown(WorldObject thing) =>
        (thing.Faction != null && thing.Faction.IsPlayer) || thing is MapParent { HasMap: true } || !thing.questTags.NullOrEmpty()
        || thing is WorldObject_PhobosRadarContact;

    public override void GameComponentTick()
    {
        int tick = Find.TickManager.TicksGame;
        if (tick % LookTicks != 0) return;
        if (Active) Look();
        if (tick % TidyTicks == HiddenLookAt && RadioMod.Settings.radarFindsHiddenPlaces && OrbitThings.AnyHides) FindHidden();
    }

    /// <summary>
    /// The colony's surveillance radars find what another mod still hides in orbit (Radio 0.604.0, TO5; the owner's card to-radar-uncovers, 29 Dec
    /// 2026: "Yes, with the upgrade"). That mod shows the place itself; one message for each radar names what it found.
    /// </summary>
    private void FindHidden()
    {
        if (OrbitThings.Eyes() is not { } eyes) return;
        RadioRulesDef rules = RadioRulesDef.Current;
        List<HiddenInOrbit> hidden = OrbitThings.Hidden(rules);
        foreach (CompRadar radar in eyes)
        {
            var found = new List<WorldObject>();
            for (int i = hidden.Count - 1; i >= 0; i--)
            {
                HiddenInOrbit place = hidden[i];
                if (!OrbitThings.Sees(radar, Find.WorldGrid.GetTileCenter(place.Tile), rules.orbitHeightMetres, place.SquareMetres, rules)) continue;
                // Whether that mod shows it or cannot, no other radar need ask this hour.
                hidden.RemoveAt(i);
                if (place.Show() is not { } shown) continue;
                covered.Add(shown.ID);
                found.Add(shown);
            }
            if (found.Count == 0) continue;
            string names = found.Select(x => x.LabelCap).ToCommaList();
            Messages.Message("PhobosOrbit_FoundHidden".Translate(radar.parent.LabelShort.Named("RADAR"), names.Named("WHAT")),
                new LookTargets(found.Select(x => new GlobalTargetInfo(x))), MessageTypeDefOf.PositiveEvent, false);
            // Read back from the world map: it is there, and nothing of ours hides it.
            bool held = found.TrueForAll(x => Find.WorldObjects.Contains(x) && !Hides(x));
            if (Seen.WantsResult("radio.orbit-hidden-found", held, radar.parent)) Seen.Result("radio.orbit-hidden-found", held, radar.parent, names);
        }
    }

    /// <summary>Works out which objects in orbit the colony's surveillance radars see now, and discovers those new to it.</summary>
    private void Look()
    {
        covered.Clear();
        facts.Clear();
        ReadSources();
        if (Find.TickManager.TicksGame % TidyTicks == 0) DropEnded();
        List<CompRadar>? eyes = OrbitThings.Eyes();
        var rules = RadioRulesDef.Current;
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
        {
            if (!thing.Tile.Valid || !Watched(thing)) continue;
            if (AlwaysShown(thing))
            {
                // A place the player has been, or a quest named, stays known afterwards.
                discovered.Add(thing.ID);
                continue;
            }
            NoteKept(thing);
            if (eyes == null) continue;
            // Radio 0.413.0: a satellite of the kit's is seen at its own place and height, not its tile's and the rules' one orbit.
            foreach (CompRadar radar in eyes)
            {
                if (!OrbitThings.Sees(radar, thing, rules)) continue;
                covered.Add(thing.ID);
                // No find of ours to announce where the player was told of it, or its own mod has found it already.
                if (!Knows(thing) && discovered.Add(thing.ID)) Found(thing, radar);
                break;
            }
        }
    }

    /// <summary>Drops the finds whose object is gone, so the saved list holds only what is up there.</summary>
    private void DropEnded()
    {
        if (discovered.Count == 0) return;
        var here = new HashSet<int>();
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects) here.Add(thing.ID);
        discovered.IntersectWith(here);
    }

    /// <summary>Notes for the test list that another mod's thing stays on the map, and why: read back from the map's own question.</summary>
    private void NoteKept(WorldObject thing)
    {
        if (!Seen.On) return;
        OrbitFacts said = Facts(thing);
        if (!said.Told && !said.FoundByItsOwnRules) return;
        string why = said.Told ? "told" : RadioMod.Settings.orbitShownOnlyWhileCovered ? said.InAShipsSight ? "in-a-ships-sight" : "" : "found-by-its-own-rules";
        if (why.Length == 0) return;
        bool held = !Hides(thing);
        if (Seen.WantsResult("radio.orbit-kept", held, null, why)) Seen.Result("radio.orbit-kept", held, null, thing.LabelCap, why);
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
        Scribe_Collections.Look(ref hits, "PhobosOrbit_Hits", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            discovered ??= new HashSet<int>();
            hits ??= new Dictionary<string, int>();
        }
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
