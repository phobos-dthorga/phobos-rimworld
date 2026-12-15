using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// Other factions find our jammers (Radio 0.327.0, slice 21; docs/development/radio-jammers.md, "Risk and settings" and "Slice 21 as built"),
/// behind the setting "Other factions find our jammers", on by default; and, since Radio 0.334.0 (RD17 in docs/development/radar-and-air-defence.md,
/// EW15 in electronic-warfare.md), our radars and radio stations too, behind "Enemies hunt our running radars and stations", off by default.
/// A sending emitter is heard, and a hostile faction with a town in reach and the means to listen (industrial or above [A]) takes bearings on it:
/// once a game hour its trail grows by the emitter's loudness, and cools while it is silent (<see cref="JammerHuntRule"/>). At a bearing the player
/// is warned; at a fix the faction knows where it is for some days.
/// <para><b>The storyteller still chooses every raid</b> (the shared C# rule of 6 Dec 2026): nothing is added. A raid the storyteller sends to that
/// map by the faction that fixed it says in its letter that they came for it, and its raiders make for it first (the owner's card
/// jammer-found-raid, 8 Dec 2026: "Their next raid goes for it"); the fix is spent.</para>
/// <para><b>Loudness</b> [A]: a jammer's radiated watts; a radar's peak watts times its duty (it sends short pulses), and a tenth of that in short
/// bursts (<see cref="CompRadar.Bursts"/>); a station's transmitter watts times the share of the hour it talks. Radars and stations have a lower
/// floor than jammers, so a quiet station is found slowly. <b>Reach</b>: the allies' reach (<see cref="RadioRulesDef.jammerAlliesNearTiles"/> on VHF,
/// UHF and the radars' microwave bands, <see cref="RadioRulesDef.jammerAlliesHfTiles"/> on HF), by the bands it sends on. One in orbit is left out [A].
/// Aimed beams are not counted [simplification].</para>
/// <para><b>Cost</b>: once a game hour, while a setting is on, one walk of the jammers, and of each home map's radars and stations; for each of ours
/// sending, one walk of the world's towns. Nothing per tick.</para>
/// </summary>
public static class JammerHunters
{
    /// <summary>What is hunted: the jammers, then (RD17) the radars and the stations.</summary>
    internal enum Kind { Jammer, Radar, Station }

    readonly record struct Hunted(ThingWithComps Thing, EmitterHunt Hunt, Kind Kind, bool Live, double Watts, bool Hf);

    static readonly List<Hunted> hunted = new();

    /// <summary>The hourly look, from the jammed allies' tally (it already ticks once an hour).</summary>
    internal static void Hourly(IReadOnlyList<CompJammer> jammers)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        if (!Gather(jammers, rules)) return;
        int now = Find.TickManager.TicksGame;
        foreach (Hunted one in hunted) Look(one, rules, now);
    }

    /// <summary>Fills the list of what is hunted, by the settings; false when both are off.</summary>
    static bool Gather(IReadOnlyList<CompJammer> jammers, RadioRulesDef rules)
    {
        hunted.Clear();
        bool jammersFound = RadioMod.Settings.jammersCanBeFound, othersFound = RadioMod.Settings.emittersCanBeFound;
        if (!jammersFound && !othersFound) return false;
        if (jammersFound)
            for (int i = 0; i < jammers.Count; i++)
            {
                CompJammer jammer = jammers[i];
                bool hf = false;
                foreach (BandDef band in Jammers.Covered(jammer)) hf |= band.path == BandPath.Hf;
                hunted.Add(new Hunted(jammer.parent, jammer.Hunt, Kind.Jammer, jammer.Live, jammer.Watts, hf));
            }
        if (othersFound)
            foreach (Map map in Find.Maps)
            {
                if (!map.IsPlayerHome) continue;
                foreach (CompRadar radar in MapComponent_PhobosRadar.For(map).Radars)
                    hunted.Add(new Hunted(radar.parent, radar.Hunt, Kind.Radar, radar.Radiating,
                        radar.Props.peakPowerWatts * rules.radarFoundDuty * (radar.Bursts ? CompRadar.BurstShare : 1f), false));
                foreach (CompRadio station in RadioNet.For(map).Stations)
                {
                    if (!station.Props.isStation || station.parent.Faction != Faction.OfPlayer) continue;
                    bool hf = false;
                    foreach (BandDef band in station.Bands) hf |= band.path == BandPath.Hf;
                    bool on = station.parent.TryGetComp<CompPowerTrader>() is not { } power || power.PowerOn;
                    hunted.Add(new Hunted(station.parent, station.Hunt, Kind.Station, on && !station.parent.IsBrokenDown(),
                        station.Props.transmitPowerWatts * rules.stationFoundTalkShare * (RadioUpgrades.Hops(station.parent) ? rules.hopFoundFactor : 1f), hf));
                }
            }
        return true;
    }

    static void Look(Hunted one, RadioRulesDef rules, int now)
    {
        EmitterHunt hunt = one.Hunt;
        ThingWithComps thing = one.Thing;
        if (thing.Faction != Faction.OfPlayer || thing.Map is not { IsPlayerHome: true } map || !map.Tile.Valid) return;
        int fixedUntil = hunt.FixedUntil(thing);
        if (fixedUntil > 0 && now >= fixedUntil)
        {
            hunt.Forget(thing);
            fixedUntil = 0;
        }
        if (fixedUntil > 0) return;
        bool live = one.Live && !SpacePath.InSpace(map.Tile);
        Faction? listener = live ? Nearest(map, one.Hf, rules) : null;
        if (listener != null && listener != hunt.hunter)
        {
            hunt.hunter = listener;
            hunt.trail = 0f;
            hunt.told = false;
        }
        double loud = JammerHuntRule.Loudness(one.Watts, rules.jammerFoundReferenceWatts,
            one.Kind == Kind.Jammer ? rules.jammerFoundLeast : rules.emitterFoundLeast, rules.jammerFoundMost);
        hunt.trail = (float)JammerHuntRule.Step(hunt.trail, listener != null, loud, rules.jammerFoundCoolPerHour);
        if (hunt.trail <= 0f) hunt.told = false;
        if (hunt.hunter is not { } hunter) return;
        switch (JammerHuntRule.Stage(hunt.trail, rules.jammerFoundBearingHours, rules.jammerFoundFixHours))
        {
            case JammerHunt.Bearing when !hunt.told:
                hunt.told = true;
                string bearing = one.Kind == Kind.Jammer
                    ? "PhobosJammer_HuntBearing".Translate(hunter.Name.Named("FACTION"), thing.LabelShort.Named("JAMMER")).Resolve()
                    : "PhobosEmitter_HuntBearing".Translate(hunter.Name.Named("FACTION"), thing.LabelShort.Named("THING")).Resolve();
                Messages.Message(bearing, thing, MessageTypeDefOf.CautionInput, historical: true);
                Note(one, hunter, "bearing");
                break;
            case JammerHunt.Fixed:
                hunt.Fix(thing, now + (int)(rules.jammerFoundKnownDays * GenDate.TicksPerDay));
                if (one.Kind == Kind.Jammer)
                    Find.LetterStack.ReceiveLetter("PhobosJammer_HuntFixedLabel".Translate(),
                        "PhobosJammer_HuntFixed".Translate(hunter.Name.Named("FACTION"), thing.LabelShort.Named("JAMMER"),
                            rules.jammerFoundKnownDays.Named("DAYS")), LetterDefOf.ThreatSmall, thing);
                else
                    Find.LetterStack.ReceiveLetter("PhobosEmitter_HuntFixedLabel".Translate(thing.LabelShort.Named("THING")),
                        "PhobosEmitter_HuntFixed".Translate(hunter.Name.Named("FACTION"), thing.LabelShort.Named("THING"),
                            rules.jammerFoundKnownDays.Named("DAYS")), LetterDefOf.ThreatSmall, thing);
                Note(one, hunter, "fixed");
                break;
        }
    }

    /// <summary>The seen-in-play note: jammers under their own key, as since slice 21; radars and stations under RD17's, the kind in its detail.</summary>
    static void Note(Hunted one, Faction hunter, string stage)
    {
        if (one.Kind == Kind.Jammer)
        {
            if (Seen.Wants("radio.jammer-hunted", one.Thing, stage)) Seen.Note("radio.jammer-hunted", one.Thing, hunter.Name, stage);
        }
        else if (Seen.Wants("radio.emitter-hunted", one.Thing, stage))
            Seen.Note("radio.emitter-hunted", one.Thing, one.Kind + ": " + hunter.Name, stage);
    }

    /// <summary>The nearest hostile faction with a town in reach of the bands sent on, and the means to listen; null when none.</summary>
    static Faction? Nearest(Map map, bool hf, RadioRulesDef rules)
    {
        float reach = hf ? System.Math.Max(rules.jammerAlliesHfTiles, rules.jammerAlliesNearTiles) : rules.jammerAlliesNearTiles;
        Faction? best = null;
        float bestTiles = float.MaxValue;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { } faction || faction.IsPlayer || faction.Hidden || !faction.HostileTo(Faction.OfPlayer)) continue;
            if (faction.def.techLevel < rules.jammerFoundLeastTech) continue;
            float tiles = WorldPlaces.TilesApart(map.Tile, town.Tile);
            if (tiles > reach || tiles >= bestTiles) continue;
            best = faction;
            bestTiles = tiles;
        }
        return best;
    }

    /// <summary>
    /// The raid letter's line when a raid the storyteller sends to a map comes from a faction that has fixed one of our emitters there; the fix is
    /// spent. Null for every other raid, and with both settings off.
    /// </summary>
    internal static string? LetterLine(IncidentParms parms)
    {
        if (parms.target is not Map map || parms.faction is not { } faction || !Gather(Jammers.All, RadioRulesDef.Current)) return null;
        foreach (Hunted one in hunted)
        {
            if (one.Thing.Map != map || one.Hunt.hunter != faction || one.Hunt.FixedUntil(one.Thing) <= 0) continue;
            string line = one.Kind == Kind.Jammer
                ? "PhobosJammer_HuntRaid".Translate(faction.Name.Named("FACTION"), one.Thing.LabelShort.Named("JAMMER")).Resolve()
                : "PhobosEmitter_HuntRaid".Translate(faction.Name.Named("FACTION"), one.Thing.LabelShort.Named("THING")).Resolve();
            Note(one, faction, "raid");
            // Radio 0.330.0 (the owner's card jammer-found-raid, 8 Dec 2026: "Their next raid goes for it"): the raid makes for it once its lords
            // are made, just after this letter.
            pending = (parms, one.Thing, one.Kind);
            one.Hunt.Forget(one.Thing);
            return line;
        }
        return null;
    }

    static (IncidentParms Parms, Thing Target, Kind Kind)? pending;

    /// <summary>Whether a jammer hunt has claimed this raid (Radio 0.414.0): its raiders go for the jammer, so a satellite's picture (RS20) leaves it be.</summary>
    internal static bool Claimed(IncidentParms parms) => pending is { } was && was.Parms == parms;

    /// <summary>
    /// After a raid this letter named one of our emitters for is made: its raiders, if they were sent to assault the colony, make for it first and
    /// then go on with their assault (<see cref="LordJob_PhobosForJammer"/>). A siege, a kidnapping or any other plan keeps its own: the
    /// storyteller's choice of raid stays as it was; only where its raiders go first changes.
    /// </summary>
    internal static void AfterRaid(IncidentParms parms)
    {
        if (pending is not { } was || was.Parms != parms) return;
        pending = null;
        if (parms.target is not Map map || was.Target is not { Spawned: true } target || target.Map != map || parms.faction is not { } faction) return;
        var lords = new List<Lord>();
        foreach (Lord lord in map.lordManager.lords)
            if (lord.faction == faction && lord.LordJob is LordJob_AssaultColony && lord.ownedPawns.Count > 0 && lord.ticksInToil < 2) lords.Add(lord);
        foreach (Lord lord in lords)
        {
            var pawns = new List<Pawn>(lord.ownedPawns);
            lord.RemoveAllPawns(interruptPawnJobs: false);
            map.lordManager.RemoveLord(lord);
            LordMaker.MakeNewLord(faction, new LordJob_PhobosForJammer(faction, target), map, pawns);
            string who = faction.Name + ", " + pawns.Count + " raiders";
            if (was.Kind == Kind.Jammer)
            {
                if (Seen.Wants("radio.jammer-hunted", target, "goes-for")) Seen.Note("radio.jammer-hunted", target, who, "goes-for");
            }
            else if (Seen.Wants("radio.emitter-hunted", target, "goes-for")) Seen.Note("radio.emitter-hunted", target, was.Kind + ": " + who, "goes-for");
        }
    }

    /// <summary>The inspect pane's line for any hunted emitter: who has a bearing or a fix on it. Null when nobody has, or its setting is off.</summary>
    internal static string? InspectLine(EmitterHunt hunt, Thing emitter, bool jammer)
    {
        if (!(jammer ? RadioMod.Settings.jammersCanBeFound : RadioMod.Settings.emittersCanBeFound) || hunt.hunter is not { } hunter) return null;
        if (hunt.FixedUntil(emitter) > 0) return "PhobosJammer_HuntKnown".Translate(hunter.Name.Named("FACTION")).Resolve();
        return hunt.told ? "PhobosJammer_HuntBearingNow".Translate(hunter.Name.Named("FACTION")).Resolve() : null;
    }
}

/// <summary>
/// One line at the end of the enemy raid's letter when the raiders came for a jammer they found (Radio 0.327.0, slice 21). A postfix that adds a line
/// and changes nothing about the raid; the letter has no extension point for it, as the Framework's raid-home line (LM1) found.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "GetLetterText")]
internal static class Patch_IncidentWorker_RaidEnemy_GetLetterText_JammerHunters
{
    static void Postfix(IncidentParms parms, ref string __result)
    {
        if (__result == null || JammerHunters.LetterLine(parms) is not { } line) return;
        __result += "\n\n" + line;
    }
}

/// <summary>
/// The raid made, its raiders make for a jammer they found (Radio 0.330.0): a postfix on the raid's execution, after its lords are made. It changes
/// where they go first, never which raid came; the raid's own method has no extension point after its lords.
/// <para><b>Before VehicleRaid Framework's own postfix</b> here (Harmony id "VRF.VehicleRaidFramework"; found by the session planning its town tie-in,
/// 8 Dec 2026, read in its decompile, not seen in play): it gives a raid's vehicles a parent lord, and sends them home when that lord leaves the
/// map. Running first, ours is the lord it finds, and it stays for the whole raid.</para>
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_Raid), "TryExecuteWorker")]
[HarmonyBefore("VRF.VehicleRaidFramework")]
[HarmonyPriority(Priority.First)]
internal static class Patch_IncidentWorker_Raid_TryExecuteWorker_JammerHunters
{
    static void Postfix(IncidentParms parms, bool __result)
    {
        if (__result) JammerHunters.AfterRaid(parms);
    }
}

/// <summary>
/// Raiders who came for a jammer they found by its signal (Radio 0.330.0; the owner's card jammer-found-raid), or since Radio 0.334.0 a radar or
/// station of ours (RD17): they assault it, and once it is wrecked, or gone, they assault the colony as their raid was sent to. Built from the game's own toils (<see cref="LordToil_AssaultThings"/>, then the whole
/// <see cref="LordJob_AssaultColony"/> graph, as the game's siege attaches it), so after the jammer they give up, kidnap and flee as any raid does.
/// <b>Simplification</b>: on the way to the jammer they do not give up yet. Saved with the map as any lord is.
/// </summary>
public class LordJob_PhobosForJammer : LordJob
{
    /// <summary>For things a satellite pictured (Radio 0.414.0, RS20): the share of their health, together, before the raiders move on [authored: half].</summary>
    public const float PictureShare = 0.5f;

    Faction? faction;
    List<Thing> things = new();
    float share = 1f;

    public LordJob_PhobosForJammer() { }

    /// <summary>Several things at once (Radio 0.414.0, RS20): they go on with their assault once these are wrecked to <paramref name="share"/> of
    /// their health together, or gone.</summary>
    public LordJob_PhobosForJammer(Faction faction, List<Thing> things, float share)
    {
        this.faction = faction;
        this.things = new List<Thing>(things);
        this.share = share;
    }

    public LordJob_PhobosForJammer(Faction faction, Thing jammer)
    {
        this.faction = faction;
        things = new List<Thing> { jammer };
    }

    public override StateGraph CreateGraph()
    {
        var graph = new StateGraph();
        var forJammer = new LordToil_AssaultThings(things);
        graph.AddToil(forJammer);
        // Then the game's own assault, whole, as its siege attaches it: giving up, kidnapping and fleeing as any raid.
        StateGraph assault = graph.AttachSubgraph(new LordJob_AssaultColony(faction).CreateGraph());
        var done = new Transition(forJammer, assault.StartingToil);
        done.AddTrigger(new Trigger_ThingsDamageTaken(things, share));
        graph.AddTransition(done);
        return graph;
    }

    public override void ExposeData()
    {
        Scribe_References.Look(ref faction, "PhobosFaction");
        Scribe_Collections.Look(ref things, "PhobosThings", LookMode.Reference);
        Scribe_Values.Look(ref share, "PhobosShare", 1f);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            things ??= new List<Thing>();
            things.RemoveAll(static thing => thing == null);
        }
    }
}
