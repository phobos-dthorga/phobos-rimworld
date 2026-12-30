using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Letting go (JW4, JW13): what an attack run asks of her stations. Those in the open are emptied first, a pair from both sides, and the bays last; a
/// bay's doors open first, and for as long as they are open she is plain to a radar. What leaves is gone from its station and her weight at once.
/// </summary>
public sealed partial class CompPhobosStores : IPhobosRunStores
{
    // The bays' doors: the tick they are fully open, and the last tick something wanted them so. Not open: below 0.
    int doorsOpenAt = -1, doorsWantedAt = -1;
    // A hit jammed a bay while its doors were open: they stay so until it is mended.
    bool doorsStuck;

    void ExposeDoors()
    {
        Scribe_Values.Look(ref doorsOpenAt, "PhobosStores_DoorsOpenAt", -1);
        Scribe_Values.Look(ref doorsWantedAt, "PhobosStores_DoorsWantedAt", -1);
        Scribe_Values.Look(ref doorsStuck, "PhobosStores_DoorsStuck");
    }

    /// <summary>Whether a bay's doors stand open, or are on their way: from the moment they begin to open until they have shut again.</summary>
    /// A bay jammed while its doors were open keeps them so (JS3).
    public bool DoorsOpen => (doorsOpenAt >= 0 && Find.TickManager.TicksGame <= doorsWantedAt + Props.doorStaysTicks) || DoorsStuck;

    /// <summary>Whether a bay is jammed with its doors open. It ends once that part is mended.</summary>
    public bool DoorsStuck
    {
        get
        {
            if (!doorsStuck) return false;
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i].Spec is { } spec && Jammed(spec)) return true;
            }
            return doorsStuck = false;
        }
    }

    int TicksToOpen => DoorsOpen ? Mathf.Max(0, doorsOpenAt - Find.TickManager.TicksGame) : Props.doorTicks;

    /// <summary>The part a station hangs from, or whose door covers it; null where the design names none.</summary>
    VehicleComponent? PartOf(StationSpec spec) => spec.part is { } key ? Vehicle.statHandler?.GetComponent(key) : null;

    /// <summary>Whether a bay's door no longer moves: its part is badly hurt.</summary>
    bool Jammed(StationSpec spec) => spec.HasDoor && PartOf(spec) is { } part && part.HealthPercent < Props.doorJamsBelow;

    /// <summary>A hit may have jammed a bay whose doors stand open: then they will not shut.</summary>
    void MayStick(StationSpec spec)
    {
        if (doorsStuck || !DoorsOpen || !Jammed(spec)) return;
        doorsStuck = true;
        if (Vehicle.Faction == Faction.OfPlayer)
            Messages.Message("PhobosStores_MsgDoorsStuck".Translate(spec.label.Named("STATION"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle, MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("aircraft.doors-stuck", Vehicle)) Seen.Note("aircraft.doors-stuck", Vehicle, spec.label);
    }

    /// <summary>The stations by number, in the order they are emptied.</summary>
    List<int> Emptying
    {
        get
        {
            if (emptying != null) return emptying;
            var spots = new List<StationSpot>(stations.Count);
            for (int i = 0; i < stations.Count; i++)
                spots.Add(stations[i].Spec is { } spec ? new StationSpot(spec.place, spec.aside, spec.along) : new StationSpot(StationPlace.Bay, 0, 0));
            return emptying = HungStoresRule.EmptyingOrder(spots);
        }
    }

    IReadOnlyList<ThingDef> IPhobosRunStores.StoresAboard
    {
        get
        {
            if (aboard != null) return aboard;
            aboard = new List<ThingDef>();
            // In the catalogue's order, so her buttons never change places as she empties.
            for (int c = 0; c < StoreCatalogue.All.Count && stations.Count > 0; c++)
            {
                ThingDef store = StoreCatalogue.All[c];
                if (PhobosStoreExtension.Of(store)?.kind == null) continue;
                for (int i = 0; i < stations.Count; i++)
                {
                    if (stations[i].Store != store) continue;
                    aboard.Add(store);
                    break;
                }
            }
            return aboard;
        }
    }

    void IPhobosRunStores.Stations(ThingDef store, List<RunStation> into)
    {
        List<int> order = Emptying;
        for (int o = 0; o < order.Count; o++)
        {
            StoreStation station = stations[order[o]];
            if (station.Spec is not { } spec || station.CountOf(store) is not (> 0 and var count) || Jammed(spec) || !station.Ready) continue;
            into.Add(new RunStation(order[o], spec.aside, spec.along, count));
        }
    }

    string? IPhobosRunStores.Refusal(ThingDef store)
    {
        StationSpec? jammed = null;
        string? unready = null;
        for (int i = 0; i < stations.Count; i++)
        {
            if (stations[i].Spec is not { } spec || stations[i].CountOf(store) == 0) continue;
            if (Jammed(spec)) jammed = spec;
            else if (Unready(stations[i]) is { } why) unready = why;
            else return null;
        }
        if (jammed == null || unready != null) return unready;
        // Framework 0.958.3: a bay that jammed with its doors open is not "jammed shut", as the message of that hit already said.
        return DoorsStuck
            ? "PhobosStores_RefuseJammedOpen".Translate(jammed.label.Named("STATION"), store.label.Named("STORE"), Vehicle.LabelShort.Named("VEHICLE")).Resolve()
            : "PhobosStores_RefuseJammed".Translate(jammed.label.Named("STATION"), store.label.Named("STORE"), Vehicle.LabelShort.Named("VEHICLE")).Resolve();
    }

    /// <summary>Whether one of these lies behind a door that must open first.</summary>
    bool InABay(ThingDef store)
    {
        for (int i = 0; i < stations.Count; i++)
        {
            if (stations[i].Spec is { HasDoor: true } && stations[i].CountOf(store) > 0) return true;
        }
        return false;
    }

    string? IPhobosRunStores.Notice(ThingDef store) => InABay(store) ? AircraftSignature.DoorsWarning(Vehicle, this) : null;

    int IPhobosRunStores.TicksToReady(ThingDef store) => InABay(store) ? TicksToOpen : 0;

    void IPhobosRunStores.MakeReady(ThingDef store)
    {
        if (!InABay(store)) return;
        int now = Find.TickManager.TicksGame;
        if (!DoorsOpen)
        {
            doorsOpenAt = now + Props.doorTicks;
            if (Seen.Wants("aircraft.bay-doors", Vehicle)) Seen.Note("aircraft.bay-doors", Vehicle, store.label, values: new List<KeyValuePair<string, double>> { new("ticks", Props.doorTicks) });
        }
        doorsWantedAt = now;
    }

    bool IPhobosRunStores.Release(ThingDef store, int station)
    {
        if (station < 0 || station >= stations.Count) return false;
        StoreStation from = stations[station];
        if (from.Spec is not { } spec || from.CountOf(store) <= 0 || Jammed(spec) || !from.Ready || (spec.HasDoor && (!DoorsOpen || TicksToOpen > 0))) return false;
        double before = Kilograms;
        TakeOne(from);
        Changed();
        string variant = spec.throughDoor ? "Tubes" : spec.place.ToString();
        if (Seen.Wants("aircraft.store-released", Vehicle, variant))
            Seen.Note("aircraft.store-released", Vehicle, store.label, variant, new List<KeyValuePair<string, double>>
            {
                new("shed", before - Kilograms), new("kilograms", Kilograms), new("left", from.Count), new("outside", Sum.OutsideSquareMetres),
            });
        return true;
    }

    /// <summary>One of what hangs at a station is no more.</summary>
    static void TakeOne(StoreStation station)
    {
        if (station.Hung is not { } hung) return;
        if (hung.stackCount > 1) hung.SplitOff(1).Destroy();
        else
        {
            station.Held.Remove(hung);
            hung.Destroy();
        }
    }
}
