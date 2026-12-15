using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Operations;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Recon;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// One place a raid is aimed (Radio 0.492.0; FA119 in docs/development/faction-attacks.md, slice 3's fourth step). Where a raid's people go first, and
/// the line its letter gains for it, are asked here in one stated order, the first that claims the raid winning:
/// <list type="number">
/// <item>A jammer, radar or station of the colony's that their direction finders fixed by its signal (<see cref="JammerHunters"/>).</item>
/// <item>What their satellite pictured lately (<see cref="WatcherSightings"/>), which stands aside when the hunt has claimed the raid.</item>
/// <item>Since Radio 0.494.0, a planned raid's own aim (FA18; the owner's card fa-plan-aim, "Go for the stores, then assault"): a plan from
/// hunger heads for the food or fuel its people saw, one for a prize for the richest store, then assaults (<see cref="StoreAim"/>).</item>
/// </list>
/// Before this they were two patches, ordered by Harmony priority. Gathered, nothing changes in play: the same order, the same lines, the same
/// lords. A plan's own aim (FA18's "food and fuel where they know it is kept", a prize's stores) joins as the third, here, never as a patch of its
/// own; the code guard <c>raid-aims</c> holds it.
/// <para>Only where the raiders go first changes; the raid itself (its time, kind, size and arrival) stays the storyteller's (src/AGENTS.md).</para>
/// <para>Cost: once per raid letter and once per raid made, the two aims' own looks, as before.</para>
/// </summary>
internal static class RaidAims
{
    /// <summary>The letter's lines for the aims, in order; null for none.</summary>
    internal static string? LetterLines(IncidentParms parms)
    {
        string? lines = null;
        if (JammerHunters.LetterLine(parms) is { } hunted) lines = hunted;
        if (WatcherSightings.LetterLine(parms) is { } pictured) lines = lines == null ? pictured : lines + "\n\n" + pictured;
        if (StoreAim.LetterLine(parms) is { } stores) lines = lines == null ? stores : lines + "\n\n" + stores;
        return lines;
    }

    /// <summary>After the raid's lords are made: each aim, in order, sends the raiders it claimed.</summary>
    internal static void AfterRaid(IncidentParms parms)
    {
        JammerHunters.AfterRaid(parms);
        WatcherSightings.AfterRaid(parms);
        StoreAim.AfterRaid(parms);
    }
}

/// <summary>
/// A planned raid heads first for the stores its people saw (Radio 0.494.0; FA18's aim and FA16's prize in docs/development/faction-attacks.md, the
/// owner's card fa-plan-aim: "Go for the stores, then assault"). Only a raid that was a plan of attack (D'thorga Framework's <see cref="AttackPlans"/>)
/// from hunger or for a prize, whose faction's raiders once got away from this home and carried home where its stores were (<see cref="CarriedHome"/>):
/// from hunger, the largest store of food or fuel they saw; for a prize, the richest. Their raiders go there, then on with their assault.
/// <para><b>Knowledge ages</b> (FA23): they head for where the store was, whether or not it is still there. A save from before Framework 0.716.0
/// holds no store places, so the first raid after it has nothing to aim at.</para>
/// <para>Only where the raiders go first changes; the raid itself (its time, kind, size and arrival) stays the storyteller's (src/AGENTS.md). It stands
/// aside when the jammer hunt or a satellite's picture has claimed the raid.</para>
/// <para>Cost: once per raid letter, a look at the raid's plan and one fact of the knowledge kit; once per raid made, the lords on the map.</para>
/// </summary>
internal static class StoreAim
{
    /// <summary>The reasons that aim at stores, by defName: hunger (Signals and Society's) and a prize (the Framework's).</summary>
    const string Hunger = "PhobosRadio_ReasonHunger", Prize = "PhobosFramework_ReasonPrize";

    static (IncidentParms Parms, IntVec3 Cell, StoreHeld Held)? pending;

    /// <summary>The store a planned raid heads for, held for its lords; the letter's line saying so. Null when it has none.</summary>
    internal static string? LetterLine(IncidentParms parms)
    {
        if (parms.target is not Map map || parms.faction is not { } faction || JammerHunters.Claimed(parms) || WatcherSightings.Claimed(parms)) return null;
        // The plan becomes the raid when its home is asked (FA3); asked here too, in case nothing asked yet.
        if (RaidHomes.For(parms) == null || AttackPlans.Of(parms) is not { } plan || plan.reason != Hunger && plan.reason != Prize) return null;
        if (GameComponent_PhobosKnowledge.Current?.Known(Known.Of(faction), Known.Of(map), KnowledgeDefOf.PhobosFramework_WayCarriedHome) is not { } fact) return null;
        if (StorePlaceRule.Aim(CarriedHome.Stores(fact), hunger: plan.reason == Hunger) is not { } place) return null;
        if (place.Cell < 0 || place.Cell >= map.cellIndices.NumGridCells) return null;
        IntVec3 cell = map.cellIndices.IndexToCell(place.Cell);
        pending = (parms, cell, place.Held);
        return (plan.reason == Hunger ? "PhobosRadioAim_StoresHunger" : "PhobosRadioAim_StoresPrize").Translate(faction.Name.Named("FACTION")).Resolve();
    }

    /// <summary>After the raid's lords are made: raiders sent to assault the colony go first to the store, then on with their assault.</summary>
    internal static void AfterRaid(IncidentParms parms)
    {
        if (pending is not { } was || was.Parms != parms) return;
        pending = null;
        if (parms.target is not Map map || parms.faction is not { } faction) return;
        var lords = new List<Lord>();
        foreach (Lord lord in map.lordManager.lords)
            if (lord.faction == faction && lord.LordJob is LordJob_AssaultColony && lord.ownedPawns.Count > 0 && lord.ticksInToil < 2) lords.Add(lord);
        foreach (Lord lord in lords)
        {
            var pawns = new List<Pawn>(lord.ownedPawns);
            lord.RemoveAllPawns(interruptPawnJobs: false);
            map.lordManager.RemoveLord(lord);
            LordMaker.MakeNewLord(faction, new LordJob_PhobosForStores(faction, was.Cell, was.Held), map, pawns);
            string variant = (was.Held & (StoreHeld.Food | StoreHeld.Fuel)) != 0 ? "food or fuel" : "riches";
            if (Seen.Wants("radio.raid-for-stores", null, variant)) Seen.Note("radio.raid-for-stores", null, faction.Name + ", " + pawns.Count + " raiders for " + was.Cell, variant);
        }
    }
}

/// <summary>
/// Raiders who make first for a store their people saw (Radio 0.494.0; FA18's aim): they travel to it, then assault the colony as their raid was
/// sent to, with the whole of the game's own assault (giving up, kidnapping and fleeing as any raid). Under fire on the way, or once two hours have
/// passed, they give up the store and assault at once [A]: raiders walking on through a killing ground would be no raid at all. Saved with the
/// map as any lord is; its keys are pinned by tests/test_raid_aim_save_keys.py.
/// </summary>
public class LordJob_PhobosForStores : LordJob
{
    /// <summary>How long they keep to the way to the store before they assault anyway [A]: two game hours.</summary>
    const int GiveUpTicks = 2 * GenDate.TicksPerHour;

    Faction? faction;
    IntVec3 cell = IntVec3.Invalid;
    StoreHeld held;

    public LordJob_PhobosForStores() { }

    public LordJob_PhobosForStores(Faction faction, IntVec3 cell, StoreHeld held)
    {
        this.faction = faction;
        this.cell = cell;
        this.held = held;
    }

    public override StateGraph CreateGraph()
    {
        var graph = new StateGraph();
        var toStores = new LordToil_Travel(cell);
        graph.AddToil(toStores);
        StateGraph assault = graph.AttachSubgraph(new LordJob_AssaultColony(faction).CreateGraph());
        var there = new Transition(toStores, assault.StartingToil);
        there.AddTrigger(new Trigger_Memo("TravelArrived"));
        there.AddTrigger(new Trigger_PawnHarmed());
        there.AddTrigger(new Trigger_TicksPassed(GiveUpTicks));
        graph.AddTransition(there);
        return graph;
    }

    public override void ExposeData()
    {
        Scribe_References.Look(ref faction, "PhobosFaction");
        Scribe_Values.Look(ref cell, "PhobosCell", IntVec3.Invalid);
        Scribe_Values.Look(ref held, "PhobosHeld", StoreHeld.None);
    }
}

/// <summary>
/// The aims' lines at the end of the enemy raid's letter (Radio 0.492.0, gathering Radio 0.327.0's and 0.414.0's): a postfix that adds lines and
/// changes nothing about the raid; the letter has no extension point for it, as the Framework's raid-home line (LM1) found. Low priority, after the
/// Framework's lines, as the satellite's line always was.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "GetLetterText")]
[HarmonyPriority(Priority.Low)]
internal static class Patch_IncidentWorker_RaidEnemy_GetLetterText_RaidAims
{
    static void Postfix(IncidentParms parms, ref string __result)
    {
        if (__result == null || RaidAims.LetterLines(parms) is not { } lines) return;
        __result += "\n\n" + lines;
    }
}

/// <summary>
/// The raid made, its raiders go first where an aim sends them (Radio 0.492.0, gathering Radio 0.330.0's and 0.414.0's): a postfix on the raid's
/// execution, after its lords are made. It changes where they go first, never which raid came; the raid's own method has no extension point after
/// its lords.
/// <para><b>Before VehicleRaid Framework's own postfix</b> here (Harmony id "VRF.VehicleRaidFramework"; found by the session planning its town tie-in,
/// 8 Dec 2026, read in its decompile, not seen in play): it gives a raid's vehicles a parent lord, and sends them home when that lord leaves the
/// map. Running first, ours is the lord it finds, and it stays for the whole raid.</para>
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_Raid), "TryExecuteWorker")]
[HarmonyBefore("VRF.VehicleRaidFramework")]
[HarmonyPriority(Priority.First)]
internal static class Patch_IncidentWorker_Raid_TryExecuteWorker_RaidAims
{
    static void Postfix(IncidentParms parms, bool __result)
    {
        if (__result) RaidAims.AfterRaid(parms);
    }
}
