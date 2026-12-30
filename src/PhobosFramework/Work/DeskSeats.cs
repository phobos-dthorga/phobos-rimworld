using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Work;

/// <summary>
/// Where a colonist works at a desk (Framework 0.1036.0, from Signals and Society's radio desks, which had it since 0.51.0: the watch over a works is its second
/// user): the game's own interaction spots, from the desk's Def, each held by one colonist at a time. A colonist sits on a chair placed there, and stands if there is
/// none, as at a research bench. A desk with no spots is worked standing beside it.
/// <para>Cost: a few cell lookups when a job picks a desk, and a facing and a comfort check a tick while seated, as the game's benches.</para>
/// </summary>
public static class DeskSeats
{
    static readonly List<IntVec3> cells = new();

    /// <summary>The desk's seats now, in the order its Def gives them; empty for a desk with no spots.</summary>
    public static List<IntVec3> SeatsOf(Thing desk)
    {
        cells.Clear();
        if (desk.Spawned && desk.def.HasSingleOrMultipleInteractionCells) cells.AddRange(desk.InteractionCells);
        return cells;
    }

    /// <summary>Whether the desk has seats at all; one without is worked standing beside it.</summary>
    public static bool HasSeats(Thing desk) => desk.def.HasSingleOrMultipleInteractionCells;

    /// <summary>A seat this colonist can take and reach: one they hold already first; Invalid when every seat is taken or blocked.</summary>
    public static IntVec3 FreeSeat(Pawn pawn, Thing desk)
    {
        IntVec3 found = IntVec3.Invalid;
        foreach (IntVec3 cell in SeatsOf(desk))
        {
            if (!cell.InBounds(desk.Map) || !cell.Standable(desk.Map)) continue;
            if (desk.Map.reservationManager.ReservedBy(cell, pawn)) return cell;
            if (found.IsValid || !pawn.CanReserve(cell) || !pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some)) continue;
            found = cell;
        }
        return found;
    }

    /// <summary>How many of the desk's seats this colonist could take now (for two people to sit together).</summary>
    public static int FreeSeats(Pawn pawn, Thing desk)
    {
        int count = 0;
        foreach (IntVec3 cell in SeatsOf(desk))
            if (cell.InBounds(desk.Map) && cell.Standable(desk.Map) && pawn.CanReserve(cell) && pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some)) count++;
        return count;
    }

    /// <summary>How many of the desk's seats something stands on, so nobody can sit there. 0 for a desk with no seats.</summary>
    public static int BlockedSeats(Thing desk)
    {
        int count = 0;
        foreach (IntVec3 cell in SeatsOf(desk))
            if (!cell.InBounds(desk.Map) || !cell.Standable(desk.Map)) count++;
        return count;
    }

    /// <summary>Whether this colonist can work the desk now: a seat free for them, or a desk with no seats.</summary>
    public static bool CanSit(Pawn pawn, Thing desk) => !HasSeats(desk) || FreeSeat(pawn, desk).IsValid;

    /// <summary>
    /// Takes a seat at the desk for the job, the one held already when still free: false when none is free. A desk with no seats needs
    /// none (and <paramref name="seat"/> stays Invalid).
    /// </summary>
    public static bool Claim(Pawn pawn, Job job, Thing desk, ref IntVec3 seat, bool errorOnFailed)
    {
        if (!HasSeats(desk))
        {
            seat = IntVec3.Invalid;
            return true;
        }
        if (!seat.IsValid || !SeatsOf(desk).Contains(seat) || !pawn.CanReserve(seat)) seat = FreeSeat(pawn, desk);
        if (!seat.IsValid) return false;
        return pawn.Reserve(seat, job, 1, -1, null, errorOnFailed);
    }

    /// <summary>Walks to the seat (or, at a desk with none, to beside it).</summary>
    public static Toil GoTo(Thing desk, Func<IntVec3> seat)
    {
        Toil toil = ToilMaker.MakeToil("PhobosFramework_GoToSeat");
        toil.initAction = () =>
        {
            Pawn actor = toil.actor;
            IntVec3 cell = seat();
            if (cell.IsValid)
            {
                if (actor.Position == cell) actor.jobs.curDriver.ReadyForNextToil();
                else actor.pather.StartPath(cell, PathEndMode.OnCell);
            }
            else if (actor.CanReachImmediate(desk, PathEndMode.Touch)) actor.jobs.curDriver.ReadyForNextToil();
            else actor.pather.StartPath(desk, PathEndMode.Touch);
        };
        toil.defaultCompleteMode = ToilCompleteMode.PatherArrival;
        return toil;
    }

    /// <summary>A tick at the desk: facing it, and the chair's comfort when there is one, as at the game's benches.</summary>
    public static void AtDesk(Pawn pawn, Thing desk, int delta)
    {
        pawn.rotationTracker.FaceTarget(desk);
        pawn.GainComfortFromCellIfPossible(delta, chairsOnly: true);
    }
}

/// <summary>
/// A job worked seated at a desk (Framework 0.1036.0, from the radio desks' own): it holds the seat (<see cref="DeskSeats"/>), books it (and the desk itself, where
/// one colonist at a time works it), walks there, and builds the seated step, facing the desk with the chair's comfort each tick. A job that may also run with no
/// desk leaves its desk target empty.
/// </summary>
public abstract class JobDriver_PhobosSeated : JobDriver
{
    /// <summary>The seat held for the job; Invalid at a desk with none. Saved under the key every desk job has always used.</summary>
    protected IntVec3 seat = IntVec3.Invalid;

    /// <summary>Which of the job's targets is the desk.</summary>
    protected virtual TargetIndex DeskIndex => TargetIndex.A;

    /// <summary>Whether the desk itself is booked too, so one colonist at a time works it (a console, a radar scope).</summary>
    protected virtual bool HoldsDesk => false;

    protected LocalTargetInfo DeskTarget => job.GetTarget(DeskIndex);

    protected Thing Desk => DeskTarget.Thing;

    /// <summary>Whether the job is worked at a desk at all.</summary>
    protected bool HasDesk => DeskTarget.HasThing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        !HasDesk || ((!HoldsDesk || pawn.Reserve(DeskTarget, job, 1, -1, null, errorOnFailed)) && DeskSeats.Claim(pawn, job, Desk, ref seat, errorOnFailed));

    /// <summary>Walks to the seat (or beside a desk with none). The job fails when the desk goes, or when <paramref name="forbiddenFails"/>
    /// and it is forbidden.</summary>
    protected Toil GoToDesk(bool forbiddenFails = false)
    {
        if (forbiddenFails) this.FailOnDespawnedNullOrForbidden(DeskIndex);
        else this.FailOnDespawnedOrNull(DeskIndex);
        return DeskSeats.GoTo(Desk, () => seat);
    }

    /// <summary>The seated step: <paramref name="begin"/> as it starts, then each tick facing the desk with the chair's comfort and <paramref name="tick"/>;
    /// <paramref name="ended"/> is asked first, and says it ended the job itself.</summary>
    protected Toil SitAtDesk(string name, Action? begin = null, Action<int>? tick = null, Func<int, bool>? ended = null)
    {
        Toil toil = ToilMaker.MakeToil(name);
        toil.initAction = () => begin?.Invoke();
        toil.tickIntervalAction = delta =>
        {
            if (ended != null && ended(delta)) return;
            DeskSeats.AtDesk(pawn, Desk, delta);
            tick?.Invoke(delta);
        };
        toil.handlingFacing = true;
        return toil;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
    }
}
