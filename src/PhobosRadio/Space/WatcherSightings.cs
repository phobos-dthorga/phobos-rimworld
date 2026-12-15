using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Radio.Recon;

/// <summary>What a watcher pictured at a home of the player's (Radio 0.414.0, RS20): when, which map, and the things it saw under the open sky.
/// Kept by D'thorga Framework's knowledge kit since Radio 0.485.0, and made from it when asked; saved by this class only in saves before, so it keeps
/// its name and keys for them.</summary>
public class WatcherSighting : IExposable
{
    public Faction? faction;
    public Map? map;
    public int taken;
    public List<Thing> things = new();

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_References.Look(ref map, "map");
        Scribe_Values.Look(ref taken, "taken");
        Scribe_Collections.Look(ref things, "things", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            things ??= new List<Thing>();
            things.RemoveAll(static thing => thing == null);
        }
    }
}

/// <summary>
/// What others' recon satellites see of the colony, and what a hostile faction does with it (Radio 0.414.0; docs/development/recon-satellites.md,
/// RS20 and RS22; the owner's card of 10 Dec 2026: "Better-aimed raids, a setting, on").
/// <para>A pass over a home in daylight pictures the colony's generators, batteries and turrets that stand under the open sky. What is under a
/// roof, or under thick smoke, is not seen, and nothing is seen in the dark: the camera's own rules (RS1) run the other way (RS22). A raid the
/// storyteller sends from that faction within days of the picture goes first for what was seen then, not for what stands there now: whatever
/// is gone since drops out, and what was hidden was never seen. The raid itself (its size, kind and arrival) stays the storyteller's.</para>
/// <para>Cost: at each pass of another faction's satellite over a home in daylight, one look over the colony's buildings on that map (a list the
/// game keeps) and a roof and smoke read for each that matters. Nothing at other times.</para>
/// </summary>
public static class WatcherSightings
{
    /// <summary>One picture each pass at most: none again from the same satellite of the same home within this many ticks [authored: two hours].</summary>
    const int AgainTicks = 2 * GenDate.TicksPerHour;

    static readonly Dictionary<(int Satellite, int Map), int> lastTaken = new();

    /// <summary>The thing is one a raid would go for, and a camera from orbit could tell apart: a generator, a battery or a turret [authored].</summary>
    internal static bool Matters(Building building) => building is Building_Turret || building.GetComp<CompPowerPlant>() != null || building.GetComp<CompPowerBattery>() != null;

    /// <summary>Whether a camera above sees it now (RS22): not under a roof, and not under smoke thicker than a quarter [authored].</summary>
    internal static bool InSight(Building building)
    {
        Map map = building.Map;
        IntVec3 cell = building.Position;
        if (map.roofGrid.Roofed(cell)) return false;
        return !map.gasGrid.CalculateGasEffects || map.gasGrid.DensityPercentAt(cell, GasType.BlindSmoke) < 0.25f;
    }

    /// <summary>Called by each watcher once a look: a picture of each home it is over in daylight, once a pass.</summary>
    internal static void Look(WorldObject_PhobosWatcherSatellite satellite)
    {
        if (satellite.Dead || satellite.Faction is not { } faction || PhobosReconWatchersDef.Only is not { } rules) return;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || !SatelliteSky.HomeUnder(map) || !Watchers.OverNow(satellite, map.Tile)) continue;
            int now = Find.TickManager.TicksGame;
            if (lastTaken.TryGetValue((satellite.ID, map.uniqueID), out int last) && now - last < AgainTicks) continue;
            // RS22, darkness: the camera's own least light (RS1).
            if (!ReconRule.Lit(GenCelestial.CelestialSunGlow(map.Tile, Find.TickManager.TicksAbs), rules.leastSunGlow)) continue;
            lastTaken[(satellite.ID, map.uniqueID)] = now;
            // Radio 0.416.0 (RS23): a dazzler of the colony's, powered under the open sky, blinds a known hostile one for this pass: no picture.
            if (satellite.KnownToPlayer && faction.HostileTo(Faction.OfPlayer) && CompSatelliteDazzler.ReadyOn(map) is { } dazzler)
            {
                Messages.Message("PhobosRadioDazzle_Blinded".Translate(dazzler.parent.LabelCap.Named("DAZZLER"), satellite.Label.Named("SATELLITE"),
                    map.Parent.LabelCap.Named("HOME")), dazzler.parent, MessageTypeDefOf.PositiveEvent, historical: false);
                if (Seen.Wants("radio.dazzler-blinded", dazzler.parent)) Seen.Note("radio.dazzler-blinded", dazzler.parent, satellite.Label + " over " + map.Parent.LabelCap);
                continue;
            }
            var seen = new List<Thing>();
            int hidden = 0;
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                if (!Matters(building)) continue;
                if (InSight(building)) seen.Add(building);
                else hidden++;
            }
            GameComponent_PhobosWatchers.Current?.Saw(new WatcherSighting { faction = faction, map = map, taken = now, things = seen });
            if (satellite.KnownToPlayer && faction.HostileTo(Faction.OfPlayer) && RadioMod.Settings.betterAimedRaids)
                Messages.Message("PhobosRadioWatch_Pictured".Translate(satellite.Label.Named("SATELLITE"), map.Parent.LabelCap.Named("HOME"),
                    seen.Count.Named("SEEN"), hidden.Named("HIDDEN")), new GlobalTargetInfo(satellite), MessageTypeDefOf.CautionInput, historical: false);
            string how = hidden > 0 ? "some-hidden" : seen.Count > 0 ? "seen" : "nothing";
            if (Seen.Wants("radio.watcher-picture", null, how)) Seen.Note("radio.watcher-picture", null, satellite.Label + " over " + map.Parent.LabelCap + ": " + seen.Count + " seen, " + hidden + " hidden", how);
        }
    }

    /// <summary>The newest picture a faction took of a map within the days it keeps one for, with something in it still standing; null otherwise.</summary>
    internal static WatcherSighting? Fresh(Faction faction, Map map)
    {
        if (!RadioMod.Settings.betterAimedRaids || GameComponent_PhobosWatchers.Current is not { } watch || PhobosReconWatchersDef.Only is not { } rules) return null;
        int since = Find.TickManager.TicksGame - (int)(rules.freshDays * GenDate.TicksPerDay);
        // One picture a faction a home: a newer takes the older's place (GameComponent_PhobosWatchers.Saw).
        WatcherSighting? newest = watch.PictureOf(faction, map);
        return newest != null && newest.taken >= since && newest.things.Any(static thing => thing is { Spawned: true }) ? newest : null;
    }

    static (IncidentParms Parms, WatcherSighting Sighting)? pending;

    /// <summary>The raid letter's line when the raid's faction pictured the map lately; the picture is held for the raid's lords. Null otherwise, and
    /// when a jammer hunt (which goes first) has already claimed this raid.</summary>
    internal static string? LetterLine(IncidentParms parms)
    {
        if (parms.target is not Map map || parms.faction is not { } faction || !faction.HostileTo(Faction.OfPlayer) || JammerHunters.Claimed(parms)) return null;
        if (Fresh(faction, map) is not { } sighting) return null;
        pending = (parms, sighting);
        int ago = Find.TickManager.TicksGame - sighting.taken;
        List<string> kinds = sighting.things.Where(static thing => thing is { Spawned: true }).Select(static thing => KindWord((Building)thing)).Distinct().ToList();
        return "PhobosRadioWatch_RaidKnew".Translate(faction.Name.Named("FACTION"), kinds.ToCommaList(useAnd: true).Named("WHAT"), ago.ToStringTicksToPeriod().Named("AGO")).Resolve();
    }

    static string KindWord(Building building) => (building is Building_Turret ? "PhobosRadioWatch_KindTurrets"
        : building.GetComp<CompPowerBattery>() != null ? "PhobosRadioWatch_KindBatteries" : "PhobosRadioWatch_KindGenerators").Translate().Resolve();

    /// <summary>After the raid's lords are made: raiders sent to assault the colony go first for what was pictured and still stands, then on with their assault.</summary>
    internal static void AfterRaid(IncidentParms parms)
    {
        if (pending is not { } was || was.Parms != parms) return;
        pending = null;
        if (parms.target is not Map map || parms.faction is not { } faction) return;
        List<Thing> targets = was.Sighting.things.Where(thing => thing is { Spawned: true } && thing.Map == map).ToList();
        if (targets.Count == 0) return;
        var lords = new List<Lord>();
        foreach (Lord lord in map.lordManager.lords)
            if (lord.faction == faction && lord.LordJob is LordJob_AssaultColony && lord.ownedPawns.Count > 0 && lord.ticksInToil < 2) lords.Add(lord);
        foreach (Lord lord in lords)
        {
            var pawns = new List<Pawn>(lord.ownedPawns);
            lord.RemoveAllPawns(interruptPawnJobs: false);
            map.lordManager.RemoveLord(lord);
            LordMaker.MakeNewLord(faction, new LordJob_PhobosForJammer(faction, targets, LordJob_PhobosForJammer.PictureShare), map, pawns);
            if (Seen.Wants("radio.watcher-raid", null)) Seen.Note("radio.watcher-raid", null, faction.Name + ", " + pawns.Count + " raiders for " + targets.Count + " things");
        }
    }
}

/// <summary>One line at the end of the enemy raid's letter when the raiders' satellite pictured the colony lately (Radio 0.414.0, RS20); changes nothing about the raid.</summary>
[HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "GetLetterText")]
[HarmonyPriority(Priority.Low)]
internal static class Patch_IncidentWorker_RaidEnemy_GetLetterText_Watchers
{
    static void Postfix(IncidentParms parms, ref string __result)
    {
        if (__result == null || WatcherSightings.LetterLine(parms) is not { } line) return;
        __result += "\n\n" + line;
    }
}

/// <summary>
/// The raid made, its raiders go first for what the satellite saw (Radio 0.414.0, RS20): after the jammer hunt's postfix (which goes first, and
/// whose raiders then are not sent to assault the colony, so this finds none), and before VehicleRaid Framework's, for the reason the jammer
/// hunt's gives.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_Raid), "TryExecuteWorker")]
[HarmonyBefore("VRF.VehicleRaidFramework")]
[HarmonyPriority(Priority.VeryHigh)]
internal static class Patch_IncidentWorker_Raid_TryExecuteWorker_Watchers
{
    static void Postfix(IncidentParms parms, bool __result)
    {
        if (__result) WatcherSightings.AfterRaid(parms);
    }
}
