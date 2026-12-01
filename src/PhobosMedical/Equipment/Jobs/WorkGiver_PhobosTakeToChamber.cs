using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Medical.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Medical.Jobs;

/// <summary>
/// Doctor work, just above the game's own rescue: carry a downed patient who needs oxygen to a free pressure chamber instead of the
/// nearest bed. Delegates every decision to <see cref="ChamberService"/>; when no chamber is free the game's rescue goes on as usual.
/// </summary>
public class WorkGiver_PhobosTakeToChamber : WorkGiver_PhobosPatients
{
    public override PathEndMode PathEndMode => PathEndMode.OnCell;

    protected override IEnumerable<Pawn> Patients(Map map) => ChamberService.PatientsForChamber(map);

    protected override bool NoneWaiting(Map map) => ChamberService.PatientsForChamber(map).Count == 0;

    // A carry, not field care: the game's own hold, as its rescue takes.
    protected override bool CanHold(Pawn doctor, Pawn patient, bool forced) => doctor.CanReserve(patient, 1, -1, null, forced);

    protected override Job? JobFor(Pawn doctor, Pawn patient, bool forced, bool explain)
    {
        Job? job = ChamberService.MakeJob(doctor, patient);
        if (job == null && explain && ChamberService.WantsChamber(patient)) JobFailReason.Is("PhobosMedical_NoFreeChamber".Translate());
        return job;
    }
}
