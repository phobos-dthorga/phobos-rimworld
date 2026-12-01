using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Medical.Defs;
using Phobos.Medical.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Medical.Jobs;

/// <summary>
/// Doctor work: use a hand-held device (a field oxygen kit, a resuscitator) on a patient who needs it. Reads the per-map patient
/// cache and delegates every decision to <see cref="DeviceService"/>; it changes nothing itself. A <see cref="PhobosDeviceWorkExtension"/>
/// on the WorkGiverDef makes it one lane: some devices only, or a lane in another mod's work type (Search and Rescue's field rescue).
/// </summary>
public class WorkGiver_PhobosUseDevice : WorkGiver_PhobosPatients
{
    PhobosDeviceWorkExtension? Lane => def?.GetModExtension<PhobosDeviceWorkExtension>();

    protected override IEnumerable<Pawn> Patients(Map map) => DeviceService.PatientsNeedingDevices(map);

    protected override bool NoneWaiting(Map map) => DeviceService.PatientsNeedingDevices(map).Count == 0;

    protected override bool Off(Pawn worker) => DeviceService.Devices.Count == 0 || !DeviceService.MayWorkLane(worker, Lane);

    protected override Job? JobFor(Pawn doctor, Pawn patient, bool forced, bool explain) =>
        DeviceService.MakeJob(doctor, patient, explain, lane: Lane?.needs);
}
