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
            while (station.Wants().ToList() is { Count: > 0 } wants)
            {
                (ThingDef what, int count) = wants[0];
                if (what != station.Store && station.Pod is { } pod) pod.Load(what, count);
                else if (what != station.Store && station.Bomb is { } bomb) bomb.Fill(what, count);
                else
                {
                    for (int i = 0; i < count; i++) station.Held.TryAdd(ThingMaker.MakeThing(what), canMergeWithExistingStacks: false);
                }
            }
            station.Bomb?.WorkOnFuze(float.MaxValue);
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
