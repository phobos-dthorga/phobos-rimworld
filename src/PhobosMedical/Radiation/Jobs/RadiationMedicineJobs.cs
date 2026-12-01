using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Radiation.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radiation.Jobs;

/// <summary>
/// Doctor work: give a dosed person the radiation medicine they need (D'thorga Medical 0.24.0, RM5). Delegates the choice to
/// <see cref="RadiationMedicine"/>; mutates nothing itself.
/// </summary>
public class WorkGiver_PhobosRadiationMedicine : WorkGiver_PhobosPatients
{
    protected override IEnumerable<Pawn> Patients(Map map) => RadiationMedicine.Patients(map);

    protected override bool Off(Pawn worker) => !RadiationPart.On;

    protected override Job? JobFor(Pawn doctor, Pawn patient, bool forced, bool explain) => RadiationMedicine.MakeJob(doctor, patient, explain);
}

/// <summary>
/// Carry one radiation medicine to the patient, who takes it: the shared give-an-item job (<see cref="Medical.Jobs.JobDriver_PhobosGiveIngestible"/>),
/// so the item's outcomes apply as its Def says, and pills the doctor carries are used first (Medical 0.41.0). Target A is the item, B the
/// patient. Gives up once the patient no longer needs it.
/// </summary>
public class JobDriver_PhobosRadiationMedicine : Medical.Jobs.JobDriver_PhobosGiveIngestible
{
    protected override bool StillNeeded() => RadiationMedicine.Needed(Patient) == Item?.def;
}
