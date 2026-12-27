using System.Linq;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What the dev actions do to her stations (StoresDebugActions): no plan, no work and no weight a player could reach this way.</summary>
public sealed partial class CompPhobosStores
{
    /// <summary>Arms her as ordered at once: what is in the way is set down beside her, and the rest is made from nothing.</summary>
    internal void HangAtOnce()
    {
        foreach (StoreStation station in Stations)
        {
            while (station.InTheWay is { } thing)
            {
                if (!Vehicle.Spawned || !station.Held.TryDrop(thing, Vehicle.Position, Vehicle.Map, ThingPlaceMode.Near, out _)) thing.Destroy();
            }
            while (station.Wants is { } wants)
            {
                if (station.Pod is { } pod && wants.What != station.Store)
                {
                    pod.Load(wants.What, wants.Count);
                    continue;
                }
                for (int i = 0; i < wants.Count; i++) station.Held.TryAdd(ThingMaker.MakeThing(wants.What), canMergeWithExistingStacks: false);
            }
        }
        Changed();
        Armed();
    }

    /// <summary>A hit that finishes the first thing hanging on her.</summary>
    internal void HitOne()
    {
        if (Stations.FirstOrDefault(static s => s.Hung != null) is { Hung: { } hung } station) Finished(station, hung);
    }
}
