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
/// behind the setting "Other factions find our jammers", on by default. A sending jammer is an emitter, and a hostile faction with a town in reach
/// and the means to listen (industrial or above [A]) takes bearings on it: once a game hour its trail grows by the jammer's loudness, and cools
/// while it is silent (<see cref="JammerHuntRule"/>). At a bearing the player is warned; at a fix the faction knows where it is for some days.
/// <para><b>The storyteller still chooses every raid</b> (the shared C# rule of 6 Dec 2026): nothing is added. A raid the storyteller sends to that
/// map by the faction that fixed it says in its letter that they came for the jammer, and the fix is spent. Bringing a raid of its own waits on the
/// owner's word (the decision card <c>jammer-found-raid</c>).</para>
/// <para><b>Reach</b>: the allies' reach (<see cref="RadioRulesDef.jammerAlliesNearTiles"/> on VHF and UHF, <see cref="RadioRulesDef.jammerAlliesHfTiles"/>
/// on HF), by the bands the jammer covers. A jammer in orbit is left out [A]. The aimed array's beam is not counted [simplification].</para>
/// <para><b>Cost</b>: once a game hour, while the setting is on, one walk of the jammers; for each of ours sending at home, one walk of the world's
/// towns. Nothing per tick.</para>
/// </summary>
public static class JammerHunters
{
    /// <summary>The hourly look, from the jammed allies' tally (it already ticks once an hour).</summary>
    internal static void Hourly(IReadOnlyList<CompJammer> jammers)
    {
        if (!RadioMod.Settings.jammersCanBeFound) return;
        RadioRulesDef rules = RadioRulesDef.Current;
        int now = Find.TickManager.TicksGame;
        for (int i = 0; i < jammers.Count; i++)
        {
            CompJammer jammer = jammers[i];
            if (jammer.parent.Faction != Faction.OfPlayer || jammer.parent.Map is not { IsPlayerHome: true } map || !map.Tile.Valid) continue;
            if (jammer.HuntFixedUntil > 0 && now >= jammer.HuntFixedUntil) Forget(jammer);
            if (jammer.HuntFixedUntil > 0) continue;
            bool live = jammer.Live && !SpacePath.InSpace(map.Tile);
            Faction? listener = live ? Nearest(jammer, map, rules) : null;
            if (listener != null && listener != jammer.Hunter)
            {
                jammer.Hunter = listener;
                jammer.HuntTrail = 0f;
                jammer.HuntTold = false;
            }
            double loud = JammerHuntRule.Loudness(jammer.Watts, rules.jammerFoundReferenceWatts, rules.jammerFoundLeast, rules.jammerFoundMost);
            jammer.HuntTrail = (float)JammerHuntRule.Step(jammer.HuntTrail, listener != null, loud, rules.jammerFoundCoolPerHour);
            if (jammer.HuntTrail <= 0f) jammer.HuntTold = false;
            if (jammer.Hunter is not { } hunter) continue;
            switch (JammerHuntRule.Stage(jammer.HuntTrail, rules.jammerFoundBearingHours, rules.jammerFoundFixHours))
            {
                case JammerHunt.Bearing when !jammer.HuntTold:
                    jammer.HuntTold = true;
                    Messages.Message("PhobosJammer_HuntBearing".Translate(hunter.Name.Named("FACTION"), jammer.parent.LabelShort.Named("JAMMER")).Resolve(),
                        jammer.parent, MessageTypeDefOf.CautionInput, historical: true);
                    if (Seen.Wants("radio.jammer-hunted", jammer.parent, "bearing")) Seen.Note("radio.jammer-hunted", jammer.parent, hunter.Name, "bearing");
                    break;
                case JammerHunt.Fixed:
                    jammer.HuntFixedUntil = now + (int)(rules.jammerFoundKnownDays * GenDate.TicksPerDay);
                    Find.LetterStack.ReceiveLetter("PhobosJammer_HuntFixedLabel".Translate(),
                        "PhobosJammer_HuntFixed".Translate(hunter.Name.Named("FACTION"), jammer.parent.LabelShort.Named("JAMMER"),
                            rules.jammerFoundKnownDays.Named("DAYS")), LetterDefOf.ThreatSmall, jammer.parent);
                    if (Seen.Wants("radio.jammer-hunted", jammer.parent, "fixed")) Seen.Note("radio.jammer-hunted", jammer.parent, hunter.Name, "fixed");
                    break;
            }
        }
    }

    /// <summary>The nearest hostile faction with a town in reach of what this jammer covers and the means to listen; null when none.</summary>
    static Faction? Nearest(CompJammer jammer, Map map, RadioRulesDef rules)
    {
        bool hf = false, near = false;
        foreach (BandDef band in Jammers.Covered(jammer))
        {
            if (band.path == BandPath.Hf) hf = true;
            else near = true;
        }
        float reach = hf ? System.Math.Max(rules.jammerAlliesHfTiles, rules.jammerAlliesNearTiles) : near ? rules.jammerAlliesNearTiles : 0f;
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

    static void Forget(CompJammer jammer)
    {
        jammer.HuntFixedUntil = 0;
        jammer.HuntTrail = 0f;
        jammer.HuntTold = false;
        jammer.Hunter = null;
    }

    /// <summary>
    /// The raid letter's line when a raid the storyteller sends to a map comes from a faction that has fixed a jammer there; the fix is spent.
    /// Null for every other raid.
    /// </summary>
    internal static string? LetterLine(IncidentParms parms)
    {
        if (!RadioMod.Settings.jammersCanBeFound || parms.target is not Map map || parms.faction is not { } faction) return null;
        foreach (CompJammer jammer in Jammers.All)
        {
            if (jammer.parent.Map != map || jammer.Hunter != faction || jammer.HuntFixedUntil <= 0) continue;
            string line = "PhobosJammer_HuntRaid".Translate(faction.Name.Named("FACTION"), jammer.parent.LabelShort.Named("JAMMER")).Resolve();
            if (Seen.Wants("radio.jammer-hunted", jammer.parent, "raid")) Seen.Note("radio.jammer-hunted", jammer.parent, faction.Name, "raid");
            // Radio 0.330.0 (the owner's card jammer-found-raid, 8 Dec 2026: "Their next raid goes for it"): the raid makes for the jammer once its
            // lords are made, just after this letter.
            pending = (parms, jammer.parent);
            Forget(jammer);
            return line;
        }
        return null;
    }

    static (IncidentParms Parms, Thing Jammer)? pending;

    /// <summary>
    /// After a raid this letter named a jammer for is made: its raiders, if they were sent to assault the colony, make for the jammer first and then
    /// go on with their assault (<see cref="LordJob_PhobosForJammer"/>). A siege, a kidnapping or any other plan keeps its own: the storyteller's
    /// choice of raid stays as it was; only where its raiders go first changes.
    /// </summary>
    internal static void AfterRaid(IncidentParms parms)
    {
        if (pending is not { } was || was.Parms != parms) return;
        pending = null;
        if (parms.target is not Map map || was.Jammer is not { Spawned: true } jammer || jammer.Map != map || parms.faction is not { } faction) return;
        var lords = new List<Lord>();
        foreach (Lord lord in map.lordManager.lords)
            if (lord.faction == faction && lord.LordJob is LordJob_AssaultColony && lord.ownedPawns.Count > 0 && lord.ticksInToil < 2) lords.Add(lord);
        foreach (Lord lord in lords)
        {
            var pawns = new List<Pawn>(lord.ownedPawns);
            lord.RemoveAllPawns(interruptPawnJobs: false);
            map.lordManager.RemoveLord(lord);
            LordMaker.MakeNewLord(faction, new LordJob_PhobosForJammer(faction, jammer), map, pawns);
            if (Seen.Wants("radio.jammer-hunted", jammer, "goes-for")) Seen.Note("radio.jammer-hunted", jammer, faction.Name + ", " + pawns.Count + " raiders", "goes-for");
        }
    }

    /// <summary>The inspect pane's line: who has a bearing or a fix on it. Null when nobody has.</summary>
    internal static string? InspectLine(CompJammer jammer)
    {
        if (!RadioMod.Settings.jammersCanBeFound || jammer.Hunter is not { } hunter) return null;
        if (jammer.HuntFixedUntil > 0) return "PhobosJammer_HuntKnown".Translate(hunter.Name.Named("FACTION")).Resolve();
        return jammer.HuntTold ? "PhobosJammer_HuntBearingNow".Translate(hunter.Name.Named("FACTION")).Resolve() : null;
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
/// Raiders who came for a jammer they found by its signal (Radio 0.330.0; the owner's card jammer-found-raid): they assault the jammer, and once it is
/// wrecked, or gone, they assault the colony as their raid was sent to. Built from the game's own toils (<see cref="LordToil_AssaultThings"/>, then the whole
/// <see cref="LordJob_AssaultColony"/> graph, as the game's siege attaches it), so after the jammer they give up, kidnap and flee as any raid does.
/// <b>Simplification</b>: on the way to the jammer they do not give up yet. Saved with the map as any lord is.
/// </summary>
public class LordJob_PhobosForJammer : LordJob
{
    Faction? faction;
    List<Thing> things = new();

    public LordJob_PhobosForJammer() { }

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
        done.AddTrigger(new Trigger_ThingsDamageTaken(things, 1f));
        graph.AddTransition(done);
        return graph;
    }

    public override void ExposeData()
    {
        Scribe_References.Look(ref faction, "PhobosFaction");
        Scribe_Collections.Look(ref things, "PhobosThings", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            things ??= new List<Thing>();
            things.RemoveAll(static thing => thing == null);
        }
    }
}
