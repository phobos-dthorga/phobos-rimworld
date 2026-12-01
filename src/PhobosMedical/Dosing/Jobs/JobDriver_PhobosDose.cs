using System.Collections.Generic;
using Phobos.Dosing.Defs;
using Phobos.Dosing.Services;
using Phobos.Framework.Health;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Dosing.Jobs;

/// <summary>
/// Carry one dose to the patient, who takes it: the shared give-an-item job (<see cref="Medical.Jobs.JobDriver_PhobosGiveIngestible"/>), from
/// the doctor's pack or the map. Target A is the item, B the patient. Gives up once the patient no longer needs a dose.
/// </summary>
public class JobDriver_PhobosDose : Medical.Jobs.JobDriver_PhobosGiveIngestible
{
    protected override bool StillNeeded() => DoseService.NeedsDose(Patient, DosingMod.Settings, PhobosDosingRulesDef.Current);
}
