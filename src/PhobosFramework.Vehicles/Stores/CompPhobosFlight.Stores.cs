using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Dropping what hangs outside, in the air (JW14 in docs/development/vehicle-f35b-stores.md): the player's order to get light or small in a hurry. What
/// is dropped is lost. A bomb falls unarmed and does a falling thing's harm, no more.
/// </summary>
public partial class CompPhobosFlight
{
    // Found once, as an aircraft's comps never change while it lives; not saved.
    CompPhobosStores? storesComp;
    bool storesLooked;

    public CompPhobosStores? Stores
    {
        get
        {
            if (storesLooked) return storesComp;
            storesLooked = true;
            return storesComp = Vehicle.GetComp<CompPhobosStores>();
        }
    }

    /// <summary>Why nothing can be dropped now, or null.</summary>
    public string? DropStoresRefusal(bool carriersToo)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (v.Spawned ? !Airborne || !FlightStates.Steady(state) : v.ParentHolder is not AerialVehicleInFlight) return "PhobosFlight_RefuseNotFlying".Translate(who).Resolve();
        return Stores is { } stores && stores.ToDrop(carriersToo).Any() ? null : "PhobosStores_RefuseNothingOutside".Translate(who).Resolve();
    }

    /// <summary>The order: everything outside goes, with its pylons and rails where they were asked for too.</summary>
    public void DropStores(bool carriersToo)
    {
        VehiclePawn v = Vehicle;
        if (DropStoresRefusal(carriersToo) is { } refused)
        {
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        // What a run was to let go may be among it.
        if (Run != null) BreakOff();
        double kilograms = Stores!.DropKilograms(carriersToo), weighed = MassKgNow();
        MapComponent_PhobosAttackRuns? falling = v.Spawned ? MapComponent_PhobosAttackRuns.Of(v.Map) : null;
        int went = Stores.LetFall(carriersToo, falling == null ? null : (what, station) => Falls(falling, what, station));
        Messages.Message("PhobosStores_MsgDropped".Translate(v.LabelShort.Named("VEHICLE"), went.Named("COUNT"), Mathf.RoundToInt((float)kilograms).ToString("N0").Named("KILOGRAMS")).Resolve(),
            v, MessageTypeDefOf.CautionInput);
        string variant = v.Spawned ? "map" : "world";
        if (Seen.Wants("aircraft.stores-dropped", v, variant))
            Seen.Note("aircraft.stores-dropped", v, carriersToo ? "with their pylons" : "stores alone", variant, new List<KeyValuePair<string, double>>
            {
                new("things", went), new("kilograms", kilograms), new("shed", weighed - MassKgNow()),
            });
    }

    /// <summary>One falls from its station, forward as it was carried, unarmed.</summary>
    void Falls(MapComponent_PhobosAttackRuns falling, Thing what, StationSpec station)
    {
        float height = Mathf.Max(1f, climb * Props.flightHeightMetres);
        double seconds = ReleaseRule.FallSeconds(height);
        FlightPose left = ReleaseLanding.Point(Pose, station.along, station.aside);
        FlightPose to = new FlightPose(left.X, left.Z, heading).Ahead(speed * seconds);
        int now = Find.TickManager.TicksGame;
        falling.Add(new StoreInAir
        {
            store = what.def, kilograms = StoreWeight.Now(what), from = Vehicle, faction = Vehicle.Faction, fromX = (float)left.X, fromZ = (float)left.Z, fromHeight = height, toX = (float)to.X, toZ = (float)to.Z,
            heading = heading, leftTick = now, landTick = now + Mathf.Max(1, Mathf.RoundToInt((float)seconds * TicksPerSecond)), unarmed = true,
        });
    }
}

/// <summary>What a store that was dropped unarmed does where it comes down: a falling thing's harm by its weight, to whatever is there, and no more.</summary>
public static class UnarmedFalls
{
    public static void Land(StoreInAir store, Map map)
    {
        FlightPose at = store.LandsAt;
        IntVec3 cell = GunLineLanding.CellAt(at.X, at.Z);
        if (!cell.InBounds(map) || store.store is not { } what) return;
        FleckMaker.ThrowDustPuffThick(cell.ToVector3Shifted(), map, 2.5f, Color.grey);
        if (cell.GetRoof(map) is { isThickRoof: true }) return;
        if (cell.Roofed(map) && cell.GetEdifice(map) is not { def.Fillage: FillCategory.Full }) RoofCollapserImmediate.DropRoofInCells(cell, map);
        float kilograms = store.kilograms > 0f ? store.kilograms : what.BaseMass;
        int harm = HungStoresRule.FallHarm(kilograms), hit = 0;
        foreach (Thing thing in cell.GetThingList(map).ToList())
        {
            if (thing.Destroyed || !thing.def.useHitPoints && thing is not Pawn) continue;
            thing.TakeDamage(new DamageInfo(DamageDefOf.Blunt, harm, 0.5f, store.heading, store.from));
            hit++;
        }
        if (Seen.Wants("aircraft.store-fell", store.from))
            Seen.Note("aircraft.store-fell", store.from, what.label, values: new List<KeyValuePair<string, double>> { new("harm", harm), new("hit", hit), new("kilograms", kilograms) });
    }
}
