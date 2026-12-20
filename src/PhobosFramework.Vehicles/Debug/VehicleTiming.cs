using System.Collections.Generic;
using Phobos.Framework.Debug;
using Phobos.Framework.Rules;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What the dev-mode timing block counts of the vehicles (Framework 0.841.0, slice ms-s6): the spawned vehicles at each detail tier under their
/// look's label, and the working machines digging, so a line also reads as the cost of one. Nothing here runs outside a timing report.
/// </summary>
[StaticConstructorOnStartup]
public static class VehicleTiming
{
    public const string FullLook = "vehicle rare tick / full";
    public const string LiteLook = "vehicle rare tick / lite";

    static VehicleTiming() => PhobosTiming.AddCounter(Count);

    static void Count(Dictionary<string, int> counted)
    {
        foreach (VehiclePawn vehicle in VehicleSystems.AllVehicles())
        {
            if (!vehicle.Spawned) continue;
            if (vehicle.GetComp<CompPhobosVehicleSystems>() is { Usable: true } comp)
            {
                if (comp.Tier == DetailTier.Full) Add(counted, FullLook);
                else if (comp.Tier == DetailTier.Lite) Add(counted, LiteLook);
            }
            if (vehicle.GetComp<CompPhobosDigRun>() is { InDigPhase: true }) Add(counted, CompPhobosDigRun.DiggingTiming);
        }
    }

    static void Add(Dictionary<string, int> counted, string label) => counted[label] = (counted.TryGetValue(label, out int had) ? had : 0) + 1;
}
