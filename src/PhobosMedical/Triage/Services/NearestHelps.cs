using System;
using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Medical;
using Phobos.Triage.Defs;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Triage.Services;

/// <summary>What is being done for the patient. Each is waited for apart: a nearer carrier is no nearer doctor.</summary>
public enum HelpKind
{
    Carry,
    Tend,
    /// <summary>Search and Rescue's stages follow from here, in its own order.</summary>
    SearchAndRescue,
}

/// <summary>
/// The nearest goes (Medical 0.42.0; the owner's report of 2 Dec 2026: "Pawns need to try and stop rescuing those in need from the other
/// side of the map"). Neither the game's doctor work nor Search and Rescue compares a helper with anyone nearer who is busy: the first
/// person free takes the patient, however far. Here a helper far from the patient leaves them to someone clearly nearer who does the same
/// work and can come, and in an emergency that person is called off ordinary work. After a short wait anyone may go
/// (<see cref="NearHelpRule"/>, <see cref="LeftToNearer{TKey}"/>). Only ever refuses work; a player's order is never asked about.
/// <para>Cost: nothing for a helper close by (one distance). For a far one, one walk over the player's pawns on the map per patient and
/// kind of help, kept for the rules' look interval; the dear tests (reach, Search and Rescue's own) only on someone nearer than the best
/// so far. One instance per map, held by the triage map component. Derived state: nothing is saved.</para>
/// </summary>
public sealed class NearestHelps
{
    readonly Map map;
    readonly LeftToNearer<(int patient, int kind)> left = new();
    /// <summary>One for every map: a patient's number is the game's own, and the cache is emptied with each game.</summary>
    static readonly TickCache<(int patient, int kind), Pawn?> nearest = new(60);
    readonly List<(Pawn helper, Pawn patient)> calls = new();

    public NearestHelps(Map map)
    {
        this.map = map;
    }

    static TriageSettings Settings => TriageMod.Settings;

    /// <summary>The cheap test first: whether this helper is one of the player's, far from the patient and not already on the way.</summary>
    public static bool WorthAsking(Pawn helper, Pawn patient) =>
        Settings.nearestHelps && helper != patient && helper.Spawned && patient.Spawned && helper.Map == patient.Map
        && helper.Faction == Faction.OfPlayer
        && NearHelpRule.Far(helper.Position.DistanceToSquared(patient.Position), Settings.nearestHelpsCells)
        && helper.CurJob?.AnyTargetIs(patient) != true;

    /// <summary>
    /// Whether this far helper leaves the patient to someone nearer. Ask <see cref="WorthAsking"/> first. <paramref name="does"/> says
    /// whether another of the player's pawns does the same work.
    /// </summary>
    public bool Leaves(Pawn helper, Pawn patient, int kind, Func<Pawn, bool> does)
    {
        PhobosTriageRulesDef rules = PhobosTriageRulesDef.Current;
        int now = Find.TickManager.TicksGame;
        (int, int) key = (patient.thingIDNumber, kind);
        if (NearestTo(patient, key, does, rules) is not { } nearer || nearer == helper) return false;
        if (!NearHelpRule.Leaves(helper.Position.DistanceToSquared(patient.Position), nearer.Position.DistanceToSquared(patient.Position),
                Settings.nearestHelpsCells, rules.nearHelpCloserShare)) return false;
        int wait = NearHelpRule.Wait(rules.nearHelpWaitTicks, HealthUtility.TicksUntilDeathDueToBloodLoss(patient), rules.nearHelpShareOfLife);
        if (!left.StillWaits(key, now, wait, rules.nearHelpForgetTicks)) return false;
        if (Settings.nearestHelpsCallOff && Urgent(patient) && left.CallOnce(key)) calls.Add((nearer, patient));
        if (Seen.Wants("medical.nearest-left", helper)) Seen.Note("medical.nearest-left", helper, patient.LabelShort + " left to " + nearer.LabelShort);
        return true;
    }

    /// <summary>Calls wait for the map's own tick: the asking happens inside another pawn's search for work, where ending a job is not safe.</summary>
    public void Tick()
    {
        if (calls.Count == 0) return;
        for (int i = 0; i < calls.Count; i++) Call(calls[i].helper, calls[i].patient);
        calls.Clear();
    }

    /// <summary>Forgets what is no longer asked about; on the planner's interval.</summary>
    public void Prune() => left.Prune(Find.TickManager.TicksGame, PhobosTriageRulesDef.Current.nearHelpForgetTicks);

    /// <summary>Puts aside ordinary work so the helper looks for emergencies first, as the game has everyone do between jobs.</summary>
    static void Call(Pawn helper, Pawn patient)
    {
        if (!patient.Spawned || !CanCome(helper, patient) || !helper.jobs.IsCurrentJobPlayerInterruptible()) return;
        if (helper.CurJobDef == JobDefOf.Ingest || patient.Map.reservationManager.IsReservedByAnyoneOf(patient, Faction.OfPlayer)) return;
        if (Seen.Wants("medical.nearest-called", helper)) Seen.Note("medical.nearest-called", helper, "for " + patient.LabelShort);
        helper.jobs.EndCurrentJob(JobCondition.InterruptForced);
    }

    /// <summary>Help that cannot wait for a job to end: someone down outside a bed, or bleeding by the game's own urgent test.</summary>
    static bool Urgent(Pawn patient) => Patients.OnTheGround(patient) || HealthAIUtility.ShouldBeTendedNowByPlayerUrgent(patient);

    Pawn? NearestTo(Pawn patient, (int, int) key, Func<Pawn, bool> does, PhobosTriageRulesDef rules)
    {
        if (nearest.TryGet(key, out Pawn? kept, rules.nearHelpLookTicks) && (kept == null || (kept.Spawned && kept.Map == map))) return kept;
        Pawn? best = null;
        int bestDistance = int.MaxValue;
        List<Pawn> pawns = map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            if (pawn == patient || pawn.workSettings == null) continue;
            int distance = pawn.Position.DistanceToSquared(patient.Position);
            if (distance >= bestDistance || !CanCome(pawn, patient) || !does(pawn)) continue;
            best = pawn;
            bestDistance = distance;
        }
        nearest.Set(key, best);
        return best;
    }

    /// <summary>Up, awake, free of orders, emergencies and other patients, and able to get there by the player's own areas.</summary>
    static bool CanCome(Pawn pawn, Pawn patient)
    {
        if (!pawn.Spawned || pawn.Map != patient.Map || pawn.Downed || pawn.Drafted || pawn.InMentalState || pawn.InBed() || !pawn.Awake()) return false;
        if (pawn.RaceProps.IsMechanoid && pawn.GetMechWorkMode() is { } mode && mode != MechWorkModeDefOf.Work) return false;
        if (pawn.jobs == null || pawn.jobs.jobQueue.AnyPlayerForced || pawn.mindState?.priorityWork?.IsPrioritized == true || pawn.mindState?.duty != null) return false;
        if (pawn.CurJob is { } job && (job.playerForced || job.workGiverDef is { emergency: true }
            || WithAnother(job.targetA, pawn, patient) || WithAnother(job.targetB, pawn, patient))) return false;
        return pawn.carryTracker?.CarriedThing is not Pawn && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)
            && !patient.IsForbidden(pawn) && pawn.CanReach(patient, PathEndMode.ClosestTouch, Danger.Deadly);
    }

    /// <summary>Busy with another patient: tending, carrying, operating on or feeding someone down or in a bed.</summary>
    static bool WithAnother(LocalTargetInfo target, Pawn pawn, Pawn patient) =>
        target.Thing is Pawn other && other != pawn && other != patient && Patients.IsLyingDown(other);
}
