using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What harm reaches the things that hang on her (JW14, JW16): a hit on the part above reaches what hangs there, by its own hit points and never by a
/// roll; one that is finished bursts where ammunition may burst at all, and is only ruined where it may not. When she is destroyed, what still holds
/// together lies beside the wreck.
/// </summary>
public sealed partial class CompPhobosStores
{
    /// <summary>The share of its hit points a thing loses when the aircraft it hangs on is destroyed [authored].</summary>
    const float LostInAWreck = 0.5f;

    /// <summary>A part of hers lost health to a hit: whatever hangs there takes its share.</summary>
    public void PartHit(VehicleComponent part, float healthLost)
    {
        if (stations.Count == 0 || healthLost <= 0f) return;
        for (int i = 0; i < stations.Count; i++)
        {
            if (stations[i].Spec is { } spec && spec.part == part.props.key) MayStick(spec);
            if (stations[i].Spec?.part != part.props.key || stations[i].Hung is not { Destroyed: false } hung) continue;
            int taken = Mathf.CeilToInt((float)(healthLost * HungStoresRule.HitShare));
            if (hung.HitPoints > taken)
            {
                hung.HitPoints -= taken;
                continue;
            }
            Finished(stations[i], hung);
        }
    }

    /// <summary>A hit has finished what hangs at a station.</summary>
    void Finished(StoreStation station, Thing hung)
    {
        string label = hung.LabelNoCount, place = station.Spec!.label;
        float kilograms = StoreWeight.Now(hung) * hung.stackCount;
        bool bursts = PhobosCarriedStoreExtension.Of(hung.def)?.bursts == true && CookOff.Allowed && Vehicle.Spawned;
        station.Held.Remove(hung);
        hung.Destroy();
        Changed();
        if (Vehicle.Faction == Faction.OfPlayer)
            Messages.Message((bursts ? "PhobosStores_MsgBurst" : "PhobosStores_MsgRuined").Translate(label.Named("STORE"), place.Named("STATION"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
                Vehicle, bursts ? MessageTypeDefOf.ThreatBig : MessageTypeDefOf.NegativeEvent);
        string variant = bursts ? "burst" : "ruined";
        if (Seen.Wants("aircraft.store-hit", Vehicle, variant))
            Seen.Note("aircraft.store-hit", Vehicle, label, variant, new List<KeyValuePair<string, double>> { new("kilograms", kilograms) });
        if (bursts) CookOff.Burst(Vehicle, kilograms);
    }

    /// <summary>The kilograms hanging on her that a fire can set off, for the burning vehicle's cook-off.</summary>
    public float BurstingKilograms
    {
        get
        {
            float kilograms = 0f;
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i].Hung is { } hung && PhobosCarriedStoreExtension.Of(hung.def)?.bursts == true) kilograms += StoreWeight.Now(hung) * stations[i].Count;
            }
            return kilograms;
        }
    }

    /// <summary>The fire took so many kilograms of them: whole things, the lightest that are enough first.</summary>
    public void Consume(double kilograms)
    {
        double left = kilograms;
        while (left > 0)
        {
            StoreStation? next = stations.Where(s => PhobosCarriedStoreExtension.Of(s.Store)?.bursts == true).OrderBy(s => StoreWeight.Now(s.Hung!)).FirstOrDefault();
            if (next == null) break;
            left -= Mathf.Max(0.001f, StoreWeight.Now(next.Hung!));
            TakeOne(next);
        }
        Changed();
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        // A wreck leaves what still holds together, and one taken apart everything, whole, as Vehicle Framework sets down her cargo
        // (Framework 0.958.3: before, taking her apart destroyed all of it, since the mode heard here is "vanish" for that too). Any other way
        // she ends (sold, flown off by her own faction) takes her load with her.
        DestroyMode asked = VehicleAccess.ModeOf(Vehicle, mode);
        bool wreck = asked == DestroyMode.KillFinalize && previousMap != null;
        bool whole = asked is DestroyMode.Deconstruct or DestroyMode.Refund && previousMap != null;
        int lie = 0;
        for (int i = 0; i < stations.Count; i++)
        {
            ThingOwner<Thing> held = stations[i].Held;
            for (int h = held.Count - 1; (wreck || whole) && h >= 0; h--)
            {
                Thing thing = held[h];
                Empty(thing, parent.Position, previousMap!, wreck ? LostInAWreck : 0, wreck ? "wreck" : "taken apart");
                if (wreck)
                {
                    int after = thing.HitPoints - Mathf.CeilToInt(thing.MaxHitPoints * LostInAWreck);
                    if (after <= 0) continue;
                    thing.HitPoints = after;
                }
                if (held.TryDrop(thing, parent.Position, previousMap!, ThingPlaceMode.Near, out _)) lie++;
            }
            held.ClearAndDestroyContents();
        }
        if (lie > 0 && wreck && Seen.Wants("aircraft.stores-in-wreck", parent)) Seen.Note("aircraft.stores-in-wreck", parent, values: new List<KeyValuePair<string, double>> { new("things", lie) });
        Forget();
    }

    // ---- Dropping what hangs outside (JW14) ----

    /// <summary>What a drop would let go: everything in the open and on a ramp, its pylons and rails only when asked. A bay is never opened for it.</summary>
    public IEnumerable<(StoreStation Station, Thing Thing)> ToDrop(bool carriersToo)
    {
        for (int i = 0; i < stations.Count; i++)
        {
            StoreStation station = stations[i];
            if (station.Spec is not { Sheds: true } spec || Jammed(spec)) continue;
            for (int h = 0; h < station.Held.Count; h++)
            {
                if (carriersToo || station.Held[h].def != spec.carrier) yield return (station, station.Held[h]);
            }
        }
    }

    /// <summary>The kilograms a drop would shed.</summary>
    public double DropKilograms(bool carriersToo) => ToDrop(carriersToo).Sum(d => (double)StoreWeight.Now(d.Thing) * d.Thing.stackCount);

    /// <summary>Lets everything in the open go. Over a map each falls unarmed, from where it hung; between places it is simply gone. The number that
    /// went.</summary>
    internal int LetFall(bool carriersToo, System.Action<Thing, StationSpec>? falls)
    {
        List<(StoreStation Station, Thing Thing)> going = ToDrop(carriersToo).ToList();
        int went = 0;
        foreach ((StoreStation station, Thing thing) in going)
        {
            for (int n = 0; n < thing.stackCount; n++) falls?.Invoke(thing, station.Spec!);
            went += thing.stackCount;
            station.Held.Remove(thing);
            thing.Destroy();
        }
        if (went > 0) Changed();
        return went;
    }
}
