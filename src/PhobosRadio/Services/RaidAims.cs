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
/// <b>In front of all three</b>, since Radio 0.573.0 (the owner's card yd-raid-first, 28 Dec 2026: "Her first, for a while"): a great work of the colony's that
/// their satellite pictured lately while it was built (<see cref="GreatWorkAim"/>). It claims no raid from the others: its raiders spend up to three hours on
/// the work, then do whatever the raid would have done without it, so it is asked last and put first.
/// <para/>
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
        if (GreatWorkAim.LetterLine(parms, others: lines != null) is { } work) lines = lines == null ? work : lines + "\n\n" + work;
        return lines;
    }

    /// <summary>After the raid's lords are made: each aim, in order, sends the raiders it claimed.</summary>
    internal static void AfterRaid(IncidentParms parms)
    {
        JammerHunters.AfterRaid(parms);
        WatcherSightings.AfterRaid(parms);
        StoreAim.AfterRaid(parms);
        GreatWorkAim.AfterRaid(parms);
        MailEyes.AfterRaid(parms);
        // Whatever this raid was, no earlier letter's aim can still be waiting for its lords (fault-read of 16 Dec 2026, E11): a letter written
        // for a raid that never came would otherwise hold its raid, and the raid's map, until a raid with the same parameters came.
        Forget();
    }

    /// <summary>Drops every aim still waiting for its raid's lords: after each raid, and when a game is made or loaded (E11).</summary>
    internal static void Forget()
    {
        JammerHunters.Forget();
        WatcherSightings.Forget();
        StoreAim.Forget();
        GreatWorkAim.Forget();
        MailEyes.ForgetTold();
    }
}

/// <summary>
/// The raid's assault lords an aim may send somewhere first, the same for every aim (fault-read of 16 Dec 2026, E2). <b>The storyteller's choice of
/// raid strategy stands</b> (src/AGENTS.md): a sapper or breaching raid is left alone, as its way in is the raid's kind, and every other assault keeps
/// its own lord job, whole, for what comes after the aim, so a smart raid still avoids traps and a raid sent not to flee or kidnap still does not.
/// Before this each aim made a new assault with the game's default arguments, which turned every planned, hunted or pictured raid into a plain one.
/// </summary>
internal static class AimedLords
{
    static readonly AccessTools.FieldRef<LordJob_AssaultColony, bool> Sappers = AccessTools.FieldRefAccess<LordJob_AssaultColony, bool>("sappers");
    static readonly AccessTools.FieldRef<LordJob_AssaultColony, bool> Breachers = AccessTools.FieldRefAccess<LordJob_AssaultColony, bool>("breachers");

    /// <summary>
    /// Whether a raid's strategy lets an aim send its raiders somewhere first: not the game's sapper or breaching raids (smart breaching is one), nor, since
    /// Radio 0.573.0, those that do not assault at once: a siege, a psychic ritual's, one that gathers before it attacks, or shamblers.
    /// Asked by each aim's letter line, which is written before the lords are made, so the letter never promises what the raid will not do.
    /// A modded strategy that makes sappers is still left alone when its lords are made (<see cref="Send"/>).
    /// </summary>
    internal static bool StrategyLetsAim(IncidentParms parms) =>
        parms.raidStrategy?.Worker is not (RaidStrategyWorker_ImmediateAttackSappers or RaidStrategyWorker_ImmediateAttackBreaching or RaidStrategyWorker_Siege
            or RaidStrategyWorker_PsychicRitualSiege or RaidStrategyWorker_StageThenAttack or RaidStrategyWorker_ShamblerAssault);

    /// <summary>
    /// Each of the faction's newly made assault lords on the map, except sappers and breachers, is replaced by the one <paramref name="aim"/> makes
    /// from its own assault; <paramref name="sent"/> is told how many raiders each new lord took.
    /// </summary>
    internal static void Send(Map map, Faction faction, System.Func<LordJob_AssaultColony, LordJob> aim, System.Action<int> sent) =>
        Replace(map, faction, Plain, job => aim((LordJob_AssaultColony)job), sent);

    /// <summary>
    /// Each of the faction's newly made lords that assaults the colony, or that an aim has just sent somewhere first, is replaced by the one
    /// <paramref name="first"/> makes, which does something of its own and then what the lord was about to do.
    /// </summary>
    internal static void PutFirst(Map map, Faction faction, System.Func<LordJob, LordJob> first, System.Action<int> sent) =>
        Replace(map, faction, static job => job is LordJob_PhobosForJammer or LordJob_PhobosForStores || Plain(job), first, sent);

    static bool Plain(LordJob job) => job is LordJob_AssaultColony assault && !Sappers(assault) && !Breachers(assault);

    static void Replace(Map map, Faction faction, System.Predicate<LordJob> which, System.Func<LordJob, LordJob> with, System.Action<int> sent)
    {
        var lords = new List<Lord>();
        foreach (Lord lord in map.lordManager.lords)
            if (lord.faction == faction && which(lord.LordJob) && lord.ownedPawns.Count > 0 && lord.ticksInToil < 2) lords.Add(lord);
        foreach (Lord lord in lords)
        {
            LordJob job = lord.LordJob;
            var pawns = new List<Pawn>(lord.ownedPawns);
            lord.RemoveAllPawns(interruptPawnJobs: false);
            map.lordManager.RemoveLord(lord);
            LordMaker.MakeNewLord(faction, with(job), map, pawns);
            sent(pawns.Count);
        }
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
        if (parms.target is not Map map || parms.faction is not { } faction || JammerHunters.Claimed(parms) || WatcherSightings.Claimed(parms)
            || !AimedLords.StrategyLetsAim(parms)) return null;
        // The plan becomes the raid when its home is asked (FA3); asked here too, in case nothing asked yet.
        if (RaidHomes.For(parms) == null || AttackPlans.Of(parms) is not { } plan || plan.reason != Hunger && plan.reason != Prize) return null;
        if (GameComponent_PhobosKnowledge.Current?.Known(Known.Of(faction), Known.Of(map), KnowledgeDefOf.PhobosFramework_WayCarriedHome) is not { } fact) return null;
        if (StorePlaceRule.Aim(CarriedHome.Stores(fact), hunger: plan.reason == Hunger) is not { } place) return null;
        if (place.Cell < 0 || place.Cell >= map.cellIndices.NumGridCells) return null;
        IntVec3 cell = map.cellIndices.IndexToCell(place.Cell);
        pending = (parms, cell, place.Held);
        return (plan.reason == Hunger ? "PhobosRadioAim_StoresHunger" : "PhobosRadioAim_StoresPrize").Translate(faction.Name.Named("FACTION")).Resolve();
    }

    /// <summary>After the raid's lords are made: raiders sent to assault the colony go first to the store, then on with their own assault.</summary>
    internal static void AfterRaid(IncidentParms parms)
    {
        if (pending is not { } was || was.Parms != parms) return;
        pending = null;
        if (parms.target is not Map map || parms.faction is not { } faction) return;
        string variant = (was.Held & (StoreHeld.Food | StoreHeld.Fuel)) != 0 ? "food or fuel" : "riches";
        AimedLords.Send(map, faction, assault => new LordJob_PhobosForStores(faction, was.Cell, was.Held, assault), raiders =>
        {
            if (Seen.Wants("radio.raid-for-stores", null, variant)) Seen.Note("radio.raid-for-stores", null, faction.Name + ", " + raiders + " raiders for " + was.Cell, variant);
        });
    }

    internal static void Forget() => pending = null;
}

/// <summary>
/// Raiders who make first for a store their people saw (Radio 0.494.0; FA18's aim): they travel to it, then assault the colony as their raid was
/// sent to, with the whole of the game's own assault (giving up, kidnapping and fleeing as any raid). Under fire on the way, or once two hours have
/// passed, they give up the store and assault at once [A]: raiders walking on through a killing ground would be no raid at all. Saved with the
/// map as any lord is; its keys are pinned by tests/test_raid_aim_save_keys.py.
/// <para>Since the fault-read of 16 Dec 2026 (E2) the assault after the store is the raid's own, kept whole and saved with it (<see cref="AimedLords"/>);
/// a lord saved before has none, and assaults with the game's defaults as it did.</para>
/// </summary>
public class LordJob_PhobosForStores : LordJob, ILordAvoidTraps
{
    /// <summary>How long they keep to the way to the store before they assault anyway [A]: two game hours.</summary>
    const int GiveUpTicks = 2 * GenDate.TicksPerHour;

    Faction? faction;
    IntVec3 cell = IntVec3.Invalid;
    StoreHeld held;
    LordJob_AssaultColony? assault;

    public LordJob_PhobosForStores() { }

    public LordJob_PhobosForStores(Faction faction, IntVec3 cell, StoreHeld held, LordJob_AssaultColony? assault = null)
    {
        this.faction = faction;
        this.cell = cell;
        this.held = held;
        this.assault = assault;
    }

    /// <summary>The raid's own assault is the game's raid that is the guilty party when downed, as the game's assault says.</summary>
    public override bool GuiltyOnDowned => true;

    /// <summary>A smart raid keeps away from traps on the way to the store too, as its own assault would.</summary>
    public float AvoidTrapRatio => assault?.AvoidTrapRatio ?? 0f;

    public override StateGraph CreateGraph()
    {
        var graph = new StateGraph();
        var toStores = new LordToil_Travel(cell);
        graph.AddToil(toStores);
        StateGraph then = graph.AttachSubgraph((assault ?? new LordJob_AssaultColony(faction)).CreateGraph());
        var there = new Transition(toStores, then.StartingToil);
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
        Scribe_Deep.Look(ref assault, "PhobosAssault");
    }
}

/// <summary>
/// How they knew of this home from its own mail (<see cref="MailEyes.LetterLine"/>, Radio 0.616.0), then the aims' lines, at the end of the enemy raid's letter (Radio 0.492.0,
/// gathering Radio 0.327.0's and 0.414.0's): a postfix that adds lines and changes nothing about the raid; the letter has no extension point for it, as the Framework's raid-home line (LM1) found. Low priority, after the
/// Framework's lines, as the satellite's line always was.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "GetLetterText")]
[HarmonyPriority(Priority.Low)]
internal static class Patch_IncidentWorker_RaidEnemy_GetLetterText_RaidAims
{
    static void Postfix(IncidentParms parms, ref string __result)
    {
        if (__result == null) return;
        if (MailEyes.LetterLine(parms) is { } knew) __result += "\n\n" + knew;
        if (RaidAims.LetterLines(parms) is { } lines) __result += "\n\n" + lines;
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
