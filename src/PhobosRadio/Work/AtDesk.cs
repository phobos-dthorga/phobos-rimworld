using System;
using Phobos.Framework.Work;
using Phobos.Radio.Services;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A job worked seated at a radio station's desk or console (Radio 0.135.0, the owner's card of 1 Dec 2026, "desk seating": one shared piece for what twenty desk
/// jobs each built by hand). The seat, the walk and the step at the desk are the Framework's <see cref="JobDriver_PhobosSeated"/> since Radio 0.624.1; this adds
/// what a radio desk does more: noted as seated, and hanging up when the station has no channel for a call.
/// </summary>
public abstract class JobDriver_PhobosAtDesk : JobDriver_PhobosSeated
{
    /// <summary>
    /// The seated step: <paramref name="begin"/> as it starts, then each tick facing the desk with the chair's comfort and
    /// <paramref name="tick"/>. With <paramref name="hangsUpBusy"/>, a call the station has no channel for ends with a message first.
    /// </summary>
    protected Toil Seated(string name, Action? begin = null, Action<int>? tick = null, bool hangsUpBusy = false) =>
        SitAtDesk(name, () =>
        {
            begin?.Invoke();
            RadioSeats.NoteSeated(pawn, Desk);
        }, tick, hangsUpBusy ? delta => RadioSeats.HungUpBusy(this, pawn, Desk, delta) : null);
}
