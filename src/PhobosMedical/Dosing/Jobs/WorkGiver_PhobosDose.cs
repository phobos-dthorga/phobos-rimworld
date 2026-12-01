using System.Collections.Generic;
using Phobos.Dosing.Defs;
using Phobos.Dosing.Services;
using Phobos.Framework.Health;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Dosing.Jobs;

/// <summary>
/// Doctor work: give a resting patient the best dose within reach for whichever care need they have (pain, a disease that is winning, a
/// condition an item cures, an outbreak they are unprotected against). Reads the per-map patient cache and
/// delegates the decision to the service; it mutates nothing itself. The cache lists only patients the rules would let someone dose now,
/// so a ward full of patients whose last dose is still working costs a doctor looking for work nothing; a right-click reads the patient
/// directly and still says why.
/// </summary>
public class WorkGiver_PhobosDose : WorkGiver_PhobosPatients
{
    protected override IEnumerable<Pawn> Patients(Map map) => PatientCache.Patients(map);

    protected override bool NoneWaiting(Map map) => PatientCache.Patients(map).Count == 0;

    protected override bool Off(Pawn worker) => !DosingMod.Settings.enabled || !DoseIndex.Any;

    protected override bool Admits(Pawn doctor, Pawn patient, bool forced)
    {
        if (DoseService.IsPatient(patient, DosingMod.Settings, PhobosDosingRulesDef.Current)) return true;
        if (forced) DoseService.ExplainNotPatient(patient, DosingMod.Settings, PhobosDosingRulesDef.Current);
        return false;
    }

    protected override Job? JobFor(Pawn doctor, Pawn patient, bool forced, bool explain) => DoseService.MakeJob(doctor, patient, explain);
}
