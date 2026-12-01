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
public class WorkGiver_PhobosRadiationMedicine : WorkGiver_Scanner
{
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Pawn);

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override Danger MaxPathDanger(Pawn pawn) => Danger.Deadly;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !RadiationPart.On || pawn.Map == null;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => RadiationMedicine.Patients(pawn.Map);

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) => t is Pawn patient && RadiationMedicine.MakeJob(pawn, patient, forced) != null;

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false) => t is Pawn patient ? RadiationMedicine.MakeJob(pawn, patient, forced) : null;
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
