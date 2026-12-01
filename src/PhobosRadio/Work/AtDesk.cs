using System;
using Phobos.Radio.Services;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A job worked seated at a radio station's desk or console (Radio 0.135.0, the owner's card of 1 Dec 2026, "desk seating": one shared piece for
/// what twenty desk jobs each built by hand). It holds the seat (<see cref="RadioSeats"/>), books it (and the desk itself, where one colonist at a
/// time works it), walks there, and builds the seated step: noted as seated, facing the desk with the chair's comfort each tick, and hanging up
/// when the station has no channel for a call. A job that may also run with no desk (on a hand-held, in bed) leaves its desk target empty.
/// <para>Cost: as the jobs it replaces: a few cell lookups when the seat is taken, and a facing and comfort check each tick while seated.</para>
/// </summary>
public abstract class JobDriver_PhobosAtDesk : JobDriver
{
    /// <summary>The seat held for the job; Invalid at a desk with none. Saved under the key every desk job has always used.</summary>
    protected IntVec3 seat = IntVec3.Invalid;

    /// <summary>Which of the job's targets is the desk.</summary>
    protected virtual TargetIndex DeskIndex => TargetIndex.A;

    /// <summary>Whether the desk itself is booked too, so one colonist at a time works it (a console, a radar scope).</summary>
    protected virtual bool HoldsDesk => false;

    protected LocalTargetInfo DeskTarget => job.GetTarget(DeskIndex);

    protected Thing Desk => DeskTarget.Thing;

    /// <summary>Whether the job is worked at a desk at all (false on a hand-held or in bed).</summary>
    protected bool HasDesk => DeskTarget.HasThing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        !HasDesk || ((!HoldsDesk || pawn.Reserve(DeskTarget, job, 1, -1, null, errorOnFailed)) && RadioSeats.Claim(pawn, job, Desk, ref seat, errorOnFailed));

    /// <summary>Walks to the seat (or beside a desk with none). The job fails when the desk goes, or when <paramref name="forbiddenFails"/>
    /// and it is forbidden.</summary>
    protected Toil GoToDesk(bool forbiddenFails = false)
    {
        if (forbiddenFails) this.FailOnDespawnedNullOrForbidden(DeskIndex);
        else this.FailOnDespawnedOrNull(DeskIndex);
        return RadioSeats.GoTo(Desk, () => seat);
    }

    /// <summary>
    /// The seated step: <paramref name="begin"/> as it starts, then each tick facing the desk with the chair's comfort and
    /// <paramref name="tick"/>. With <paramref name="hangsUpBusy"/>, a call the station has no channel for ends with a message first.
    /// </summary>
    protected Toil Seated(string name, Action? begin = null, Action<int>? tick = null, bool hangsUpBusy = false)
    {
        Toil toil = ToilMaker.MakeToil(name);
        toil.initAction = () =>
        {
            begin?.Invoke();
            RadioSeats.NoteSeated(pawn, Desk);
        };
        toil.tickIntervalAction = delta =>
        {
            if (hangsUpBusy && RadioSeats.HungUpBusy(this, pawn, Desk, delta)) return;
            RadioSeats.AtDesk(pawn, Desk, delta);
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
