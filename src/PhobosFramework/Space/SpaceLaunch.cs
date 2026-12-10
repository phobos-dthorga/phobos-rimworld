using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.WorldMap;

namespace Phobos.Framework.Space;

/// <summary>
/// What an item puts in orbit when it is launched (D'thorga Framework 0.598.0, the satellite kit's SK8): its kind. A mod's own payload
/// extension may derive from it and add its own fields, as the Radio's does.
/// </summary>
public class PhobosSpacePayload : DefModExtension
{
    /// <summary>The kind it becomes in orbit.</summary>
    public PhobosSpaceKindDef? kind;

    /// <summary>The kind it becomes in orbit: its own; a mod's payload may give a default for none.</summary>
    public virtual PhobosSpaceKindDef? Kind => kind;

    /// <summary>The kind an item becomes in orbit, or null when it is no payload or names none.</summary>
    public static PhobosSpaceKindDef? KindOf(ThingDef? item) => item?.GetModExtension<PhobosSpacePayload>()?.Kind;
}

/// <summary>
/// Putting things in orbit (D'thorga Framework 0.598.0, the satellite kit's SK8 in docs/development/satellite-kit.md). Anything may call
/// <see cref="Launch{T}"/>; a building launches with <see cref="CompPhobosLauncher"/>. The Framework ships no pad: mods ship the buildings.
/// <para>Named <c>Orbit</c> since Framework 0.601.0 (the owner's card of 10 Dec 2026; it was <c>SpaceLaunch</c>): not <c>Space</c>, which Unity's own
/// <c>UnityEngine.Space</c> would make ambiguous in nearly every file. Inside a class derived from <see cref="WorldObject_PhobosSpaceThing"/>, whose
/// <see cref="WorldObject_PhobosSpaceThing.Orbit"/> property shares the name, write <c>Phobos.Framework.Space.Orbit.Launch</c>.</para>
/// </summary>
public static class Orbit
{
    /// <summary>
    /// Makes the kind's world object, lets <paramref name="prepare"/> set it up (whatever decides its orbit first), launches it over
    /// <paramref name="from"/> heading <paramref name="headingRadians"/> (or into its geostationary slot, <paramref name="slotDegrees"/> east), and
    /// adds it to the world. <paramref name="faction"/>: whose it is; none, as the Radio's satellites have always been.
    /// </summary>
    public static T Launch<T>(PhobosSpaceKindDef kind, PlanetTile from, float headingRadians, float slotDegrees = 0f, Faction? faction = null,
        Action<T>? prepare = null) where T : WorldObject_PhobosSpaceThing
    {
        if (kind.worldObject == null) throw new ArgumentException($"space kind {kind.defName} has no worldObject");
        var thing = (T)WorldObjectMaker.MakeWorldObject(kind.worldObject);
        if (faction != null) thing.SetFaction(faction);
        prepare?.Invoke(thing);
        thing.Launch(from, headingRadians, slotDegrees);
        Find.WorldObjects.Add(thing);
        return thing;
    }
}

/// <summary>Why a launcher cannot launch now, in the order it is asked.</summary>
public enum LaunchBlock { None, NoMap, NotOnGround, NotLoaded, NoPower, Roofed }

/// <summary>A launcher's figures (D'thorga Framework 0.598.0, SK8): what rises from it, what it launches when nothing was noted, and the key it saves its load under.</summary>
public class CompProperties_PhobosLauncher : CompProperties
{
    /// <summary>The skyfaller that rises from it as it launches; none: nothing is seen to rise.</summary>
    public ThingDef? rocket;
    /// <summary>The payload launched when a load was not noted (one loaded before the launcher noted loads).</summary>
    public ThingDef? defaultPayload;
    /// <summary>The name its loaded payload is saved under; a mod whose saves already hold another gives that.</summary>
    public string saveKey = "PhobosLauncherLoaded";

    public CompProperties_PhobosLauncher() => compClass = typeof(CompPhobosLauncher);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (!parentDef.comps.Any(c => c is CompProperties_Refuelable)) yield return "a launcher is loaded as fuel, so it needs a CompProperties_Refuelable";
        if (saveKey.NullOrEmpty()) yield return "a launcher needs a saveKey";
    }
}

/// <summary>
/// A part for any building that launches things into orbit (D'thorga Framework 0.598.0, the satellite kit's SK8). Its payload is loaded as its
/// fuel (its refuelable comp), so colonists haul it in like any fuel; the item loaded is noted as it goes in, since the game's refuel keeps only
/// a count. It says why it cannot launch, and launches. Buttons, letters and what a launch means are the mod's: derive from it.
/// </summary>
public class CompPhobosLauncher : ThingComp
{
    ThingDef? loaded;

    public CompProperties_PhobosLauncher Props => (CompProperties_PhobosLauncher)props;

    /// <summary>Notes the item a colonist loads.</summary>
    public void NoteLoaded(ThingDef item) => loaded = item;

    /// <summary>The item loaded and noted, or null.</summary>
    protected ThingDef? Noted => loaded;

    /// <summary>The payload loaded now, the default where none was noted; null when nothing is loaded.</summary>
    public ThingDef? LoadedPayload => parent.TryGetComp<CompRefuelable>() is { Fuel: >= 1f } ? loaded ?? Props.defaultPayload : null;

    /// <summary>The payload noted, taken out as it is launched.</summary>
    public ThingDef? TakeLoaded()
    {
        ThingDef? item = loaded;
        loaded = null;
        return item;
    }

    /// <summary>Why it cannot launch now, as a reason; <see cref="LaunchBlock.None"/>: it can.</summary>
    public LaunchBlock Block()
    {
        if (parent.Map is not { } map) return LaunchBlock.NoMap;
        if (!WorldPlaces.OnSurface(map.Tile)) return LaunchBlock.NotOnGround;
        if (parent.TryGetComp<CompRefuelable>() is not { } load || load.Fuel < 1f) return LaunchBlock.NotLoaded;
        if (parent.TryGetComp<CompPowerTrader>() is { PowerOn: false }) return LaunchBlock.NoPower;
        if (parent.OccupiedRect().Cells.Any(c => c.Roofed(map))) return LaunchBlock.Roofed;
        return LaunchBlock.None;
    }

    /// <summary>Why it cannot launch now, in words, or null. A mod gives its own words by overriding <see cref="Says"/>.</summary>
    public string? Refusal() => Block() is var block and not LaunchBlock.None ? Says(block) : null;

    /// <summary>A reason in words: the kit's own plain ones by default.</summary>
    protected virtual string Says(LaunchBlock block) => block switch
    {
        LaunchBlock.NoMap => "PhobosSpace_NoMap".Translate().Resolve(),
        LaunchBlock.NotOnGround => "PhobosSpace_NotOnGround".Translate().Resolve(),
        LaunchBlock.NotLoaded => "PhobosSpace_NotLoaded".Translate().Resolve(),
        LaunchBlock.NoPower => "PhobosSpace_NoPower".Translate().Resolve(),
        LaunchBlock.Roofed => "PhobosSpace_Roofed".Translate().Resolve(),
        _ => "",
    };

    /// <summary>
    /// Launches what is loaded: it is spent from the launcher, goes up as its kind's world object over the launcher's tile, and the rocket rises
    /// with smoke. Null, and nothing spent, when it cannot (<see cref="Refusal"/> says why) or the payload names no kind. Messages and letters
    /// are the caller's.
    /// </summary>
    public T? Launch<T>(float headingRadians, float slotDegrees = 0f, Action<T, ThingDef>? prepare = null) where T : WorldObject_PhobosSpaceThing
    {
        if (Block() != LaunchBlock.None) return null;
        ThingDef? payload = loaded ?? Props.defaultPayload;
        if (PhobosSpacePayload.KindOf(payload) is not { } kind) return null;
        Map map = parent.Map;
        parent.TryGetComp<CompRefuelable>().ConsumeFuel(1f);
        TakeLoaded();
        T thing = Orbit.Launch<T>(kind, map.Tile, headingRadians, slotDegrees, prepare: one => prepare?.Invoke(one, payload!));
        if (Props.rocket != null) SkyfallerMaker.SpawnSkyfaller(Props.rocket, parent.Position, map);
        for (int i = 0; i < 12; i++) FleckMaker.ThrowSmoke(parent.TrueCenter() + new Vector3(Rand.Range(-1.5f, 1.5f), 0f, Rand.Range(-1.5f, 1.5f)), map, 2.5f);
        FleckMaker.ThrowLightningGlow(parent.TrueCenter(), map, 3f);
        return thing;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Defs.Look(ref loaded, Props.saveKey);
    }
}

/// <summary>
/// Notes which item a colonist loads into a launcher (Radio 0.106.0; in the satellite kit since Framework 0.598.0, SK8). A launcher takes its
/// payload as fuel, and the game's refuel keeps only a count, so a prefix (before the items are used up) tells the launcher the item. Nothing
/// else is changed; any other refuelable is left alone at the cost of one comp lookup.
/// </summary>
[HarmonyPatch(typeof(CompRefuelable), nameof(CompRefuelable.Refuel), new[] { typeof(List<Thing>) })]
public static class LauncherLoadPatch
{
    public static void Prefix(CompRefuelable __instance, List<Thing> fuelThings)
    {
        if (fuelThings is not { Count: > 0 } || __instance.parent.TryGetComp<CompPhobosLauncher>() is not { } launcher) return;
        launcher.NoteLoaded(fuelThings[0].def);
    }
}
