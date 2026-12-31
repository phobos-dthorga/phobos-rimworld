using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

// Bets and the betting habit (Radio 0.631.0; docs/development/world/stock-market.md, SX33 to SX36). All are the game's own recreation, care and
// breaks, so they cost nothing until somebody looks for one.

/// <summary>Recreation in the five days a book is open (the owner's card of 1 Jan 2027, "Both"): at a betting board, else at any table people gather at.</summary>
public class JoyGiver_PhobosFillSlip : JoyGiver
{
    // Somebody with a habit comes to it sooner.
    public override float GetChance(Pawn pawn) => base.GetChance(pawn) * (1f + 1.5f * Betting.Stage(pawn));

    public override Job? TryGiveJob(Pawn pawn)
    {
        if (!pawn.Spawned || !Betting.WouldBet(pawn)) return null;
        Map map = pawn.Map;
        foreach (Thing board in map.listerThings.ThingsOfDef(BettingDefOf.PhobosRadio_BettingBoard).OrderBy(each => each.Position.DistanceToSquared(pawn.Position)))
        {
            if (board.IsForbidden(pawn) || !board.IsSociallyProper(pawn)) continue;
            foreach (IntVec3 cell in Before(board))
                if (cell.InBounds(map) && cell.Standable(map) && !cell.IsForbidden(pawn) && pawn.CanReserveAndReach(cell, PathEndMode.OnCell, Danger.None)) return JobMaker.MakeJob(def.jobDef, board, cell);
        }
        foreach (CompGatherSpot spot in map.gatherSpotLister.activeSpots.OrderBy(each => each.parent.Position.DistanceToSquared(pawn.Position)))
        {
            Thing table = spot.parent;
            if (table.def.surfaceType != SurfaceType.Eat || table.IsForbidden(pawn) || table.Position.Fogged(map) || !table.IsSociallyProper(pawn)) continue;
            foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(table))
                if (cell.InBounds(map) && cell.GetEdifice(map) is { } chair && chair.def.building is { isSittable: true } && !chair.IsForbidden(pawn) && pawn.CanReserveSittableOrSpot(cell) && pawn.CanReach(chair, PathEndMode.OnCell, Danger.None))
                    return JobMaker.MakeJob(def.jobDef, table, chair);
        }
        return null;
    }

    /// <summary>The two rows of cells before a board, the nearer first: it always faces south.</summary>
    static IEnumerable<IntVec3> Before(Thing board)
    {
        CellRect at = board.OccupiedRect();
        for (int z = 1; z <= 2; z++)
            for (int x = at.minX - (z - 1); x <= at.maxX + (z - 1); x++) yield return new IntVec3(x, 0, at.minZ - z);
    }
}

/// <summary>Looking over the questions and filling a slip; talking about it with whoever else is there.</summary>
public class JobDriver_PhobosFillSlip : JobDriver
{
    bool AtBoard => job.targetA.Thing?.def == BettingDefOf.PhobosRadio_BettingBoard;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => job.targetB.HasThing ? pawn.ReserveSittableOrSpot(job.targetB.Cell, job, errorOnFailed) : pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        if (job.targetB.HasThing) this.FailOnDespawnedNullOrForbidden(TargetIndex.B);
        yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
        Toil look = ToilMaker.MakeToil("PhobosRadio_FillSlip");
        look.handlingFacing = true;
        look.tickIntervalAction = delta =>
        {
            pawn.rotationTracker.FaceTarget(job.targetA);
            JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.GoToNextToil, job.targetA.Thing?.GetStatValue(StatDefOf.JoyGainFactor) ?? 1f);
        };
        look.defaultCompleteMode = ToilCompleteMode.Delay;
        look.defaultDuration = job.def.joyDuration;
        look.socialMode = RandomSocialMode.SuperActive;
        yield return look;
        yield return Toils_General.Do(() => Betting.FillSlip(pawn, AtBoard));
    }
}

/// <summary>Somebody sits with one who has a betting habit (SX36): any doctor, and friends among their hauling.</summary>
public class WorkGiver_PhobosTalkBetting : WorkGiver_PhobosCareFor
{
    protected override int Count => Betting.People.Count == 0 || !Betting.ToTalkTo.Any() ? 0 : 1;
    protected override IEnumerable<Pawn?> Patients => Betting.ToTalkTo;
    protected override Job? JobFor(Pawn pawn, Pawn patient, bool friendsOnly, bool forced) => Betting.TalkJob(pawn, patient, friendsOnly, forced);
}

/// <summary>A quiet talk of about twenty minutes: they stop what they were at and listen.</summary>
public class JobDriver_PhobosTalkBetting : JobDriver
{
    const int TalkTicks = 900;

    Pawn Patient => (Pawn)job.targetA.Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => Patient.InMentalState || Patient.Drafted || Patient.Dead || !Patient.Awake());
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil talk = ToilMaker.MakeToil("PhobosRadio_TalkBetting");
        talk.initAction = () =>
        {
            if (Patient.CurJob?.def is { suspendable: true } or null) PawnUtility.ForceWait(Patient, TalkTicks, pawn, maintainPosture: true);
            pawn.interactions?.TryInteractWith(Patient, InteractionDefOf.DeepTalk);
        };
        talk.handlingFacing = true;
        talk.tickAction = () => pawn.rotationTracker.FaceTarget(Patient);
        talk.defaultCompleteMode = ToilCompleteMode.Delay;
        talk.defaultDuration = TalkTicks;
        talk.socialMode = RandomSocialMode.Off;
        talk.WithProgressBarToilDelay(TargetIndex.A);
        talk.activeSkill = static () => SkillDefOf.Social;
        yield return talk;
        yield return Toils_General.Do(() => Betting.Talked(pawn, Patient));
    }
}

/// <summary>One more kind of the game's own major breaks (SX35): only for somebody whose habit shows, with silver lying where they can get at it.</summary>
public class MentalBreakWorker_PhobosTakeStake : MentalBreakWorker
{
    public override float CommonalityFor(Pawn pawn, bool moodCaused = false) => base.CommonalityFor(pawn, moodCaused) * Betting.Stage(pawn);

    public override bool BreakCanOccur(Pawn pawn) => Betting.HabitOn && pawn.IsFreeColonist && pawn.Spawned && Betting.Stage(pawn) > 0 && Betting.Exchanges.Any() && Betting.SilverFor(pawn) != null && base.BreakCanOccur(pawn);

    public override bool TryStart(Pawn pawn, string reason, bool causedByMood)
    {
        if (!base.TryStart(pawn, reason, causedByMood)) return false;
        if (Betting.SilverFor(pawn) is { } pile)
        {
            Job job = JobMaker.MakeJob(BettingDefOf.PhobosRadio_TakeStake, pile);
            job.count = Mathf.Min(pile.stackCount, Betting.WouldTake(pawn));
            pawn.jobs.StartJob(job, JobCondition.InterruptForced);
        }
        return true;
    }
}

/// <summary>They go to the silver, stand over it a moment, and take it. Nobody can order them off it, but a door kept shut keeps them from it.</summary>
public class JobDriver_PhobosTakeStake : JobDriver
{
    // Not reserved: a hauler who comes for the pile meanwhile may have it.
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        yield return Toils_General.WaitWith(TargetIndex.A, 180, useProgressBar: true);
        yield return Toils_General.Do(() =>
        {
            Thing pile = job.targetA.Thing;
            int silver = Mathf.Min(pile.stackCount, job.count);
            pile.SplitOff(silver).Destroy();
            Betting.TookSilver(pawn, silver);
        });
    }
}
