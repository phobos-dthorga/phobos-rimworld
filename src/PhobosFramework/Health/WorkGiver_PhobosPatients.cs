using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Health;

/// <summary>
/// Doctor work that goes to a patient (Framework 0.399.0; the owner's card of 1 Dec 2026, "pure tidy", Medical round two): the scanner's
/// shape every such work giver wrote by hand. It looks at a map's list of patients, kept by the treatment's service, skips the scan while
/// that list is empty, holds the patient as field care does, and asks the service for the job. Each work giver says only what is its own:
/// its list, when it is off, any check of its own before the hold, and the job.
/// <para>A forced check is the doctor's right-click: the game offers nothing at all when the work giver skips, so a kept list (a few seconds
/// old) never hides a patient or the reason they get nothing; the job is then asked to explain itself.</para>
/// </summary>
public abstract class WorkGiver_PhobosPatients : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override Danger MaxPathDanger(Pawn pawn) => Danger.Deadly;

    /// <summary>The patients on this map worth looking at now, as the treatment's service keeps them.</summary>
    protected abstract IEnumerable<Pawn> Patients(Map map);

    /// <summary>Whether the kept list says nobody waits, so an ordinary look for work can skip the scan; false where no list is kept.</summary>
    protected virtual bool NoneWaiting(Map map) => false;

    /// <summary>Whether this work is off for this worker whatever the patients (a setting, nothing of its kind in the game, a lane).</summary>
    protected virtual bool Off(Pawn worker) => false;

    /// <summary>A check of the work's own before the hold, explaining itself when forced; true by default.</summary>
    protected virtual bool Admits(Pawn doctor, Pawn patient, bool forced) => true;

    /// <summary>Whether the doctor can hold the patient: field care's hold by default, a player's order ignoring others' holds.</summary>
    protected virtual bool CanHold(Pawn doctor, Pawn patient, bool forced) => FieldCare.CanReserve(doctor, patient, forced);

    /// <summary>The service's job for this patient, or null; with <paramref name="explain"/>, the reason the right-click menu shows.</summary>
    protected abstract Job? JobFor(Pawn doctor, Pawn patient, bool forced, bool explain);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => Off(pawn) || pawn.Map == null || (!forced && NoneWaiting(pawn.Map));

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => Patients(pawn.Map);

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
        t is Pawn patient && patient != pawn && Admits(pawn, patient, forced) && CanHold(pawn, patient, forced) && JobFor(pawn, patient, forced, forced) != null;

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false) => t is Pawn patient ? JobFor(pawn, patient, forced, forced) : null;
}
