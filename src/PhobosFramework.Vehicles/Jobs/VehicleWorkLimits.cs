using System;
using System.Collections.Generic;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// How many colonists may work on one vehicle job at once (the owner's rule of 7 Dec 2026, "multiple pawns are to be given the ability to
/// work on any single given task at a time, where possible", and their cards of the same day: by the vehicle's size, with a setting; our
/// jobs on any vehicle; docs/development/many-hands.md). Vehicle Framework lets one pawn at a job unless the vehicle's Def lists a limit for
/// it (VehiclePawn.TotalAllowedFor, read from its source, 7 Dec 2026), and none of ours did. At start-up every vehicle gets a limit for each
/// of our jobs, and ours also for Vehicle Framework's upgrade and repair; a limit the vehicle's author already set is left alone. The
/// limits are changed in place when the setting changes, as Vehicle Framework reads them live.
/// <para>Vehicle Framework's dismantling is left out: each worker keeps their own count of its work, so two would each do all of it.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class VehicleWorkLimits
{
    /// <summary>The limits we added, with the size of the vehicle each belongs to.</summary>
    static readonly List<(VehicleJobLimitations limit, int cells)> Added = new();

    static VehicleWorkLimits()
    {
        JobDef[] ours =
        {
            VehicleSystemsJobDefOf.PhobosVehicleSystems_ServiceVehicle, VehicleSystemsJobDefOf.PhobosVehicleSystems_Diagnose,
            VehicleSystemsJobDefOf.PhobosVehicleSystems_RepairWithSupplies, VehicleSystemsJobDefOf.PhobosVehicleSystems_HitchUp,
            VehicleSystemsJobDefOf.PhobosVehicleSystems_TrailerSetUp, VehicleSystemsJobDefOf.PhobosVehicleSystems_SlingHookUp,
            VehicleCampDefOf.PhobosVehicleSystems_CampWork, VehicleSystemsJobDefOf.PhobosVehicleSystems_ChainDown,
            // Many hands, slice 3 (the owner's go of 7 Dec 2026): a survey or drill rig took everyone who could stand beside it.
            RigDefOf.PhobosVehicleSystems_Survey, RigDefOf.PhobosVehicleSystems_Drill,
        };
        JobDef[] frameworks = { JobDefOf_Vehicles.UpgradeVehicle, JobDefOf_Vehicles.RepairVehicle };
        foreach (VehicleDef vehicle in DefDatabase<VehicleDef>.AllDefsListForReading)
        {
            int cells = Math.Max(1, vehicle.size.x * vehicle.size.z);
            foreach (JobDef job in ours) Add(vehicle, job, cells);
            if (IsOurs(vehicle))
            {
                foreach (JobDef job in frameworks) Add(vehicle, job, cells);
            }
        }
        Apply();
    }

    internal static bool IsOurs(VehicleDef vehicle) =>
        vehicle.modContentPack?.PackageId?.StartsWith(GameComponent_PhobosVersionLedger.PackagePrefix, StringComparison.OrdinalIgnoreCase) == true;

    static void Add(VehicleDef vehicle, JobDef? job, int cells)
    {
        if (job == null || vehicle.properties == null) return;
        vehicle.properties.vehicleJobLimitations ??= new List<VehicleJobLimitations>();
        foreach (VehicleJobLimitations existing in vehicle.properties.vehicleJobLimitations)
        {
            if (existing.defName == job.defName) return;
        }
        VehicleJobLimitations limit = new(job.defName, ManyHandsRule.BySize(cells));
        vehicle.properties.vehicleJobLimitations.Add(limit);
        Added.Add((limit, cells));
    }

    /// <summary>Whether as many of the pawn's faction as the vehicle allows at this job are at it now, the pawn aside. For jobs that
    /// count their own workers rather than through Vehicle Framework's reservation: a service, and rig work.</summary>
    public static bool Full(Pawn pawn, VehiclePawn vehicle, JobDef job)
    {
        if (vehicle.Map == null) return false;
        int allowed = vehicle.TotalAllowedFor(job), at = 0;
        foreach (Pawn other in vehicle.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction))
        {
            if (other != pawn && other.CurJobDef == job && other.CurJob.targetA.Thing == vehicle && ++at >= allowed) return true;
        }
        return false;
    }

    /// <summary>Sets every limit we added from the vehicle's size and the setting. Called at start-up and when the setting changes.</summary>
    public static void Apply()
    {
        int adjust = VehicleSystemsMod.Settings.workersPerJobAdjust;
        foreach ((VehicleJobLimitations limit, int cells) in Added) limit.maxWorkers = ManyHandsRule.Workers(cells, adjust);
    }
}
