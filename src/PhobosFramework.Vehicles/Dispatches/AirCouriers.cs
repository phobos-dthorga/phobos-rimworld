using System.Collections.Generic;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A faction's aircraft that crosses the map, drops the goods on the point in bundles under parachutes, and leaves by the far edge (a courier of Framework 0.448.0's dispatches; the supply
/// drops' own from 0.306.0). An aircraft of ours fit for the faction, crewed by its people, its cargo the goods and a cargo parachute a bundle.
/// </summary>
public sealed class DispatchCourier_Aircraft : DispatchCourier
{
    // Empty: the next way is tried, and the player need not hear that a faction keeps no such aircraft.
    public override string? Refusal(Faction sender, DispatchPlace place) => RaiderFlight.AircraftFor(sender) == null ? "" : null;

    public override bool Deliver(Faction sender, DispatchPlace place, List<Thing> goods)
    {
        if (RaiderFlight.AircraftFor(sender) is not { } def || def.GetModExtension<PhobosAirdropExtension>() == null) return false;
        VehiclePawn vehicle = VehicleSpawner.GenerateVehicle(def, sender);
        if (vehicle?.GetComp<CompPhobosFlight>() is not { } flight)
        {
            vehicle?.Destroy();
            return false;
        }
        RaiderFlight.FuelAndCrew(vehicle, sender, place.Map);
        foreach (Thing thing in goods) vehicle.inventory.innerContainer.TryAdd(thing, canMergeWithExistingStacks: false);
        Thing chutes = ThingMaker.MakeThing(AirdropDefOf.Phobos_CargoParachute);
        chutes.stackCount = Mathf.Max(1, Airdrop.BundlesNeeded(vehicle));
        vehicle.inventory.innerContainer.TryAdd(chutes);
        if (!FlightArrival.EnterAt(vehicle, place.Map, Rand.Range(0f, 360f)))
        {
            vehicle.inventory.innerContainer.RemoveAll(goods.Contains);
            if (!vehicle.Destroyed) vehicle.Destroy();
            return false;
        }
        flight.BeginSupplyDrop(place.Near);
        return true;
    }
}

/// <summary>Bundles under parachutes from an aircraft too high to be seen, let go upwind so they drift onto the point.</summary>
public sealed class DispatchCourier_Parachutes : DispatchCourier
{
    public override bool Deliver(Faction sender, DispatchPlace place, List<Thing> goods)
    {
        Map map = place.Map;
        float feet = (float)ParachuteRule.Bundle.PlannedFeet;
        Vector3 release = place.Near.ToVector3Shifted() - PhobosWind.Downwind(map) * PhobosParachuteFaller.DriftCells(map, ParachuteLoad.Bundle, feet);
        float marked = DropZoneMarkers.ScatterShare(map, place.Near);
        foreach (List<Thing> bundle in Bundles(goods))
        {
            PhobosParachuteFaller faller = PhobosParachuteFaller.Release(map, bundle[0], ParachuteLoad.Bundle, release, feet, "", scatterShare: marked);
            for (int i = 1; i < bundle.Count; i++) faller.innerContainer.TryAdd(bundle[i], canMergeWithExistingStacks: false);
        }
        return true;
    }

    /// <summary>The goods in bundles of up to a tonne each.</summary>
    static IEnumerable<List<Thing>> Bundles(List<Thing> goods)
    {
        var bundle = new List<Thing>();
        float kg = 0f;
        foreach (Thing thing in goods)
        {
            float mass = thing.GetStatValue(StatDefOf.Mass) * thing.stackCount;
            if (bundle.Count > 0 && kg + mass > ParachuteRule.BundleKilograms)
            {
                yield return bundle;
                bundle = new List<Thing>();
                kg = 0f;
            }
            bundle.Add(thing);
            kg += mass;
        }
        if (bundle.Count > 0) yield return bundle;
    }
}

/// <summary>Tells the dispatches of the colony's drop zone markers, as the game starts.</summary>
[StaticConstructorOnStartup]
static class DispatchMarkers
{
    static DispatchMarkers() => DispatchAim.Register(map => DropZoneMarkers.First(map)?.Position, () => "PhobosDispatch_HintMarker".Translate().Resolve());
}
