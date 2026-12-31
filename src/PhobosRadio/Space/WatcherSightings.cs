using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Buildings;
using Phobos.Framework.Knowledge;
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
/// <para>Since Radio 0.567.0 (YD29) it also pictures the colony's great works while they are built (<see cref="NoticedWorks"/>): what its owners then know, by a
/// way of its own. Since Radio 0.581.0 it pictures boats and silos with missiles too (<see cref="KnownArms"/>). Since Radio 0.573.0 a hostile faction's next raid goes for such a work first, for a while (card yd-raid-first; <see cref="GreatWorkAim"/>).</para>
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
            // Radio 0.593.0 (WM18): a treaty partner's, only where the player told the dazzler to, and that breaks the treaty.
            if (satellite.KnownToPlayer && CompSatelliteDazzler.ReadyOn(map, faction) is { } dazzler)
            {
                Messages.Message("PhobosRadioDazzle_Blinded".Translate(dazzler.parent.LabelCap.Named("DAZZLER"), satellite.Label.Named("SATELLITE"),
                    map.Parent.LabelCap.Named("HOME")), dazzler.parent, MessageTypeDefOf.PositiveEvent, historical: false);
                if (Seen.Wants("radio.dazzler-blinded", dazzler.parent)) Seen.Note("radio.dazzler-blinded", dazzler.parent, satellite.Label + " over " + map.Parent.LabelCap);
                Phobos.Framework.WorldMap.LauncherLimits.Blinded(faction, dazzler.parent);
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
            Works(satellite, faction, map);
            Arms(satellite, faction, map, (int)(rules.freshDays * GenDate.TicksPerDay));
            string how = hidden > 0 ? "some-hidden" : seen.Count > 0 ? "seen" : "nothing";
            if (Seen.Wants("radio.watcher-picture", null, how)) Seen.Note("radio.watcher-picture", null, satellite.Label + " over " + map.Parent.LabelCap + ": " + seen.Count + " seen, " + hidden + " hidden", how);
        }
    }

    /// <summary>The great works being built there that lie open to the sky: their owners know of them now, and how far along each was.</summary>
    static void Works(WorldObject_PhobosWatcherSatellite satellite, Faction faction, Map map)
    {
        foreach ((IPhobosNoticedWork work, PhobosNoticedWorkExtension rules) in NoticedWorks.On(map))
        {
            Thing thing = work.Building;
            bool open = NoticedWorks.SeenFromAbove(thing);
            if (open && NoticedWorks.Learn(faction, thing, RadioKnowledgeDefOf.PhobosRadio_WayWorkPictured, work.StagesStanding, told: satellite.KnownToPlayer))
            {
                NamedArgument by = satellite.Label.Named("SATELLITE"), what = thing.LabelShort.Named("WORK"), who = faction.Name.Named("FACTION");
                Messages.Message(rules.raidersGoForIt && FreshSince != null && faction.HostileTo(Faction.OfPlayer) ? "PhobosRadioWork_PicturedHostile".Translate(by, what, who)
                    : "PhobosRadioWork_Pictured".Translate(by, what, who), thing, MessageTypeDefOf.CautionInput, historical: true);
            }
            string how = open ? "seen" : "hidden";
            if (Seen.Wants("radio.watcher-work", thing, how))
                Seen.Note("radio.watcher-work", thing, satellite.Label + " of " + faction.Name, how, new[] { new KeyValuePair<string, double>("stages", work.StagesStanding) });
        }
    }

    /// <summary>
    /// The boats and silos with missiles that lie open to the sky there (Radio 0.581.0; WM2 and WM3 in docs/development/strategic-submarine-world.md): their owners know of
    /// each from now on, and where a boat lies for as long as a picture is of use. The colony is told once for each, and only of a satellite it knows of.
    /// </summary>
    static void Arms(WorldObject_PhobosWatcherSatellite satellite, Faction faction, Map map, int lastsTicks)
    {
        foreach (Thing thing in KnownArms.Pictured(faction, map, lastsTicks, told: satellite.KnownToPlayer))
            Messages.Message("PhobosRadioWork_ArmsPictured".Translate(satellite.Label.Named("SATELLITE"), thing.LabelShort.Named("ARMS"), faction.Name.Named("FACTION")), thing,
                MessageTypeDefOf.CautionInput, historical: true);
    }

    /// <summary>The tick from which a picture still aims a raid; null while the player has their satellites aim none.</summary>
    static int? FreshSince => RadioMod.Settings.betterAimedRaids && PhobosReconWatchersDef.Only is { } rules
        ? Find.TickManager.TicksGame - (int)(rules.freshDays * GenDate.TicksPerDay) : null;

    /// <summary>The great works still being built on a map that a faction pictured within the days it keeps a picture for (Radio 0.573.0), each with when: those raiders go for, not one that others only know of (0.630.1).</summary>
    internal static List<(Thing Work, int Taken)> FreshWorks(Faction faction, Map map)
    {
        var works = new List<(Thing, int)>();
        if (FreshSince is not { } since || GameComponent_PhobosKnowledge.Current is not { } kit) return works;
        foreach ((IPhobosNoticedWork work, PhobosNoticedWorkExtension rules) in NoticedWorks.On(map))
            if (rules.raidersGoForIt && kit.Known(Known.Of(faction), Known.Of(work.Building), RadioKnowledgeDefOf.PhobosRadio_WayWorkPictured) is { } fact && fact.learned >= since)
                works.Add((work.Building, fact.learned));
        return works;
    }

    /// <summary>The newest picture a faction took of a map within the days it keeps one for, with something in it still standing; null otherwise.</summary>
    internal static WatcherSighting? Fresh(Faction faction, Map map)
    {
        if (FreshSince is not { } since || GameComponent_PhobosWatchers.Current is not { } watch) return null;
        // One picture a faction a home: a newer takes the older's place (GameComponent_PhobosWatchers.Saw).
        WatcherSighting? newest = watch.PictureOf(faction, map);
        return newest != null && newest.taken >= since && newest.things.Any(static thing => thing is { Spawned: true }) ? newest : null;
    }

    static (IncidentParms Parms, WatcherSighting Sighting)? pending;

    /// <summary>Whether a satellite's picture has claimed this raid (Radio 0.494.0): a plan's own aim, after it in the one aiming step, leaves it be.</summary>
    internal static bool Claimed(IncidentParms parms) => pending is { } was && was.Parms == parms;

    /// <summary>The raid letter's line when the raid's faction pictured the map lately; the picture is held for the raid's lords. Null otherwise, and
    /// when a jammer hunt (which goes first) has already claimed this raid.</summary>
    internal static string? LetterLine(IncidentParms parms)
    {
        if (parms.target is not Map map || parms.faction is not { } faction || !faction.HostileTo(Faction.OfPlayer) || JammerHunters.Claimed(parms)
            || !AimedLords.StrategyLetsAim(parms)) return null;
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
        AimedLords.Send(map, faction, assault => new LordJob_PhobosForJammer(faction, targets, LordJob_PhobosForJammer.PictureShare, assault), raiders =>
        {
            if (Seen.Wants("radio.watcher-raid", null)) Seen.Note("radio.watcher-raid", null, faction.Name + ", " + raiders + " raiders for " + targets.Count + " things");
        });
    }

    internal static void Forget() => pending = null;
}

