using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;
using Verse.AI;
using RimWorld.Planet;
using Verse.AI.Group;

namespace Phobos.Framework.Plants;

[DefOf]
public static class KeptDefOf
{
    public static DutyDef PhobosFramework_KeptAtWork = null!;
    public static ThoughtDef PhobosFramework_MadeToWork = null!, PhobosFramework_SawPoisonedPrisoner = null!;
    public static HistoryEventDef PhobosFramework_PoisonedOurPeople = null!;

    static KeptDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(KeptDefOf));
}

/// <summary>
/// A prisoner taken to a machine and kept at it (Framework 0.1056.0; docs/development/machines-and-chemistry/cell-hall.md, HM172, the owner's card "Slaves and prisoners now"). The game
/// already lets a group's orders open doors for a prisoner and keep them from running, as its rituals need; this is such a group of one. It ends by
/// <see cref="PlantKeeper"/>, which looks at it every 250 ticks: back in the cell, or left unwatched too long.
/// <para><b>Saved</b> with the map while a prisoner is out: never rename the class or its keys.</para>
/// </summary>
public class LordJob_PhobosKeptAtWork : LordJob
{
    ThingWithComps? machine;
    /// <summary>Ticks since somebody of the colony was last near.</summary>
    public int unwatched;
    /// <summary>They have done something at it since they came out.</summary>
    public bool worked;

    public LordJob_PhobosKeptAtWork() { }
    public LordJob_PhobosKeptAtWork(ThingWithComps machine) => this.machine = machine;

    public CompPhobosPlant? Plant => machine is { Spawned: true } ? machine.GetComp<CompPhobosPlant>() : null;

    public override bool AddFleeToil => false;
    public override bool CanOpenAnyDoor(Pawn p) => true;
    public override bool PrisonerSecure(Pawn pawn) => true;
    public override string? GetReport(Pawn pawn) => machine == null ? null : "PhobosKept_Report".Translate(machine.LabelShort.Named("MACHINE")).Resolve();

    public override StateGraph CreateGraph()
    {
        var graph = new StateGraph();
        graph.AddToil(new LordToil_PhobosKeptAtWork());
        return graph;
    }

    public override void ExposeData()
    {
        Scribe_References.Look(ref machine, "machine");
        Scribe_Values.Look(ref unwatched, "unwatched");
        Scribe_Values.Look(ref worked, "worked");
    }
}

public class LordToil_PhobosKeptAtWork : LordToil
{
    public override void UpdateAllDuties()
    {
        foreach (Pawn pawn in lord.ownedPawns) pawn.mindState.duty = new PawnDuty(KeptDefOf.PhobosFramework_KeptAtWork);
    }
}

/// <summary>What a prisoner kept at a machine does next: its work while there is any and they can stand, then back to their cell.</summary>
public class JobGiver_PhobosKeptAtWork : ThinkNode_JobGiver
{
    protected override Job? TryGiveJob(Pawn pawn)
    {
        if (pawn.GetLord()?.LordJob is not LordJob_PhobosKeptAtWork kept) return null;
        if (kept.Plant is { } plant && PlantKeeper.CanStand(pawn) && PlantKeeper.WorkFor(pawn, plant) is { } work)
        {
            kept.worked = true;
            return work;
        }
        if (PlantKeeper.InCell(pawn) || PlantKeeper.CellFor(pawn) is not { } cell) return null;
        Job home = JobMaker.MakeJob(JobDefOf.Goto, cell);
        home.locomotionUrgency = LocomotionUrgency.Walk;
        home.expiryInterval = GenDate.TicksPerHour;
        home.checkOverrideOnExpire = true;
        return home;
    }
}

/// <summary>Somebody who was kept at a machine that made them ill, and goes home alive: then their own people hear of it. <b>Saved</b>: never rename its keys.</summary>
public class KeptWitness : IExposable
{
    public Pawn? pawn;
    public Faction? faction;

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "pawn", true);
        Scribe_References.Look(ref faction, "faction");
    }
}

/// <summary>
/// Who was made ill at a machine they were kept at, until they are home, dead or one of the colony's own (HM172: known only by who really saw it). No faction finds out by itself.
/// <para>Cost: a short list, once a game hour; in most games it is empty.</para>
/// </summary>
public class GameComponent_PhobosKeptAtWork : GameComponent
{
    /// <summary>What their people hold against the colony for it. Authored: about what a released prisoner of theirs is worth.</summary>
    const int Goodwill = -15;

    List<KeptWitness> witnesses = new();

    public GameComponent_PhobosKeptAtWork(Game game) { }

    public static void Harmed(Pawn pawn)
    {
        if (pawn.Faction is not { IsPlayer: false, Hidden: false } faction || Current.Game.GetComponent<GameComponent_PhobosKeptAtWork>() is not { } book) return;
        if (!book.witnesses.Exists(each => each.pawn == pawn)) book.witnesses.Add(new KeptWitness { pawn = pawn, faction = faction });
    }

    public override void GameComponentTick()
    {
        if (witnesses.Count == 0 || Find.TickManager.TicksGame % GenDate.TicksPerHour != 0) return;
        for (int i = witnesses.Count - 1; i >= 0; i--)
        {
            KeptWitness each = witnesses[i];
            bool never = each.pawn is not { Dead: false } pawn || each.faction is not { defeated: false } || pawn.Faction != each.faction || pawn.IsKidnapped();
            // Here still, carried off in a caravan of the colony's, or on their way.
            if (!never && (each.pawn!.MapHeld != null || each.pawn.IsPrisoner || each.pawn.GetCaravan() != null)) continue;
            witnesses.RemoveAt(i);
            if (never) continue;
            each.faction!.TryAffectGoodwillWith(Faction.OfPlayer, Goodwill, canSendMessage: true, canSendHostilityLetter: true, KeptDefOf.PhobosFramework_PoisonedOurPeople);
            if (Seen.Wants("chemistry.kept-told", null)) Seen.Note("chemistry.kept-told", null, each.pawn!.LabelShort + " of " + each.faction.Name);
        }
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref witnesses, "PhobosKept_witnesses", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        witnesses ??= new List<KeptWitness>();
        witnesses.RemoveAll(static each => each?.pawn == null);
    }
}
