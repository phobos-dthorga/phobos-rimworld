using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.TopUp;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// An aircraft's stations and what hangs there (D'thorga Framework 0.929.0, slice f35-s3.2; docs/development/vehicle-f35b-stores.md, JW1 to JW16).
/// Everything on her is a thing a person carried to her: it weighs from the moment it is on, and stops the moment it leaves. The player says what
/// each station should hold (<see cref="SetPlan"/>); colonists take off what is in the way and bring the rest, several at once; an attack run lets
/// it go. Nothing here ticks: every figure is worked out again only when something on her changes.
/// </summary>
public sealed partial class CompPhobosStores : VehicleComp, IThingHolder
{
    List<StoreStation> stations = new();
    /// <summary>Whether a dev action gave this aircraft the kit's test stations.</summary>
    bool testStations;

    // Worked out again whenever something on her changes; not saved.
    List<StationSpec>? specs;
    List<int>? emptying;
    List<ThingDef>? aboard;
    StoresSum? sum;
    bool? pods;
    // Said once an arming, when the last thing is on; not saved.
    bool arming;

    public CompProperties_PhobosStores Props => (CompProperties_PhobosStores)props;

    public override bool TickByRequest => true;

    CompPhobosFlight? Flight => Vehicle?.GetComp<CompPhobosFlight>();

    // ---- Her stations ----

    /// <summary>Her stations as designed; the kit's test ones on an aircraft with none that a dev action gave them to.</summary>
    public IReadOnlyList<StationSpec> Specs => specs ??= Own() is { Count: > 0 } own ? own
        : testStations && StoreCatalogue.TestStations is { } test ? test.stations : new List<StationSpec>();

    public bool HasStations => Specs.Count > 0;

    /// <summary>Whether she has none of her own, so that a dev action may give her the test ones.</summary>
    public bool MayTakeTestStations => (testStations || Specs.Count == 0) && StoreCatalogue.TestStations != null;

    public bool TestStations => testStations;

    /// <summary>One for each station of her design, in its order; made when first asked for.</summary>
    public IReadOnlyList<StoreStation> Stations
    {
        get
        {
            if (stations.Count != Specs.Count) Settle();
            return stations;
        }
    }

    public StoreStation? Station(string key)
    {
        IReadOnlyList<StoreStation> all = Stations;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Key == key) return all[i];
        }
        return null;
    }

    /// <summary>Fits what was saved to the design as it is: a station it no longer has is kept until what hangs there can be set down.</summary>
    void Settle()
    {
        var found = new List<StoreStation>();
        foreach (StationSpec spec in Specs)
        {
            StoreStation station = stations.FirstOrDefault(s => s.Key == spec.key) ?? new StoreStation(this, spec);
            station.Belong(this, spec);
            found.Add(station);
        }
        foreach (StoreStation left in stations)
        {
            if (found.Contains(left) || left.Held.Count == 0) continue;
            left.Belong(this, null);
            // Into her cargo: the design changed under her, wherever she is.
            if (Vehicle?.inventory?.innerContainer is { } cargo) left.Held.TryTransferAllToContainer(cargo);
            else left.Held.ClearAndDestroyContents();
        }
        stations = found;
        Forget();
    }

    /// <summary>A dev action: gives her the kit's test stations, or takes them away with all that hangs there.</summary>
    public void SetTestStations(bool on)
    {
        if (!on)
            foreach (StoreStation station in Stations) station.Held.ClearAndDestroyContents();
        testStations = on;
        specs = null;
        Settle();
        Changed();
    }

    // ---- What she carries ----

    /// <summary>Everything on her stations together: weight, how much plainer it makes her, and the reach it costs. Asked for often, worked out
    /// once.</summary>
    public StoresSum Sum
    {
        get
        {
            if (sum is { } known) return known;
            if (stations.Count == 0) return default;
            StoresSum now = HungStoresRule.Sum(stations.SelectMany(static s => s.ForSum()));
            sum = now;
            return now;
        }
    }

    public float Kilograms => (float)Sum.Kilograms;

    /// <summary>Whether anything hangs on any station.</summary>
    public bool AnythingAboard
    {
        get
        {
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i].Held.Count > 0) return true;
            }
            return false;
        }
    }

    /// <summary>Whether something of a class that fights hangs on her now, or is meant to (JW15).</summary>
    public bool ArmedNow => Weapon(planned: false);
    public bool MeantArmed => Weapon(planned: true);

    /// <summary>Whether a pod with a gun in it hangs on any station.</summary>
    public bool HasPods
    {
        get
        {
            if (pods is { } known) return known;
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i].Pod != null) return (pods = true).Value;
            }
            return (pods = false).Value;
        }
    }

    bool Weapon(bool planned)
    {
        for (int i = 0; i < stations.Count; i++)
        {
            // A gun pod with nothing in it fights no more than an empty gun does, nor does a bomb still to be filled or fuzed.
            if (PhobosCarriedStoreExtension.Of(stations[i].Store)?.storeClass?.weapon == true && stations[i].Pod is not { Rounds: 0 } && stations[i].Ready) return true;
            // Empty for the moment, with a spare in her cargo and somebody to load it.
            if (!planned && PhobosCarriedStoreExtension.Of(ReloadWants(stations[i]))?.storeClass?.weapon == true && ReloadStops(stations[i]) == null) return true;
            if (planned && PhobosCarriedStoreExtension.Of(stations[i].Plan.Store)?.storeClass?.weapon == true) return true;
        }
        return false;
    }

    void Forget()
    {
        aboard = null;
        emptying = null;
        sum = null;
        pods = null;
        looksStale = true;
    }

    /// <summary>Something came aboard or left: her weight, her sums and what her runs may let go are worked out again.</summary>
    void Changed()
    {
        Forget();
        if (Flight is { } flight) flight.WeightChanged();
        else CompPhobosVehicleSystems.Anywhere(Vehicle)?.Powertrain?.MarkMassDirty();
    }

    // ---- What the player wants ----

    public string? PlanRefusal()
    {
        if (Vehicle.Faction != Faction.OfPlayer) return "PhobosStores_RefuseNotOurs".Translate().Resolve();
        return HasStations ? null : "PhobosStores_RefuseNoStations".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
    }

    /// <summary>Whether a store fits a station of hers, and how many go there at most.</summary>
    public static (StoreFit Fit, int Most) FitOf(StationSpec spec, ThingDef store)
    {
        PhobosCarriedStoreExtension? figures = PhobosCarriedStoreExtension.Of(store);
        if (figures == null) return (StoreFit.WrongKind, 0);
        StoreFit fit = HungStoresRule.Fit(spec.place, spec.mostKilograms, spec.Takes(figures.storeClass), StoreWeight.Full(store), 1, figures.outsideOnly);
        return (fit, fit == StoreFit.Fits ? HungStoresRule.MostThere(spec.mostKilograms, StoreWeight.Full(store), spec.RackFor(figures)) : 0);
    }

    /// <summary>The player's order (JW7): what each station should hold. A plan, not a spawn: people carry it out from what lies in store.</summary>
    public void SetPlan(IReadOnlyDictionary<string, StationPlan> plan)
    {
        if (PlanRefusal() is { } refused)
        {
            Messages.Message(refused, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach (StoreStation station in Stations)
        {
            if (!plan.TryGetValue(station.Key, out StationPlan wanted) || station.Spec is not { } spec) continue;
            if (wanted.Store is { } store)
            {
                (StoreFit fit, int most) = FitOf(spec, store);
                if (fit != StoreFit.Fits || most < 1) continue;
                wanted = wanted with { Count = Mathf.Clamp(wanted.Count, 1, most) };
            }
            station.Plan = wanted;
        }
        arming = !AsWanted;
        if (Seen.Wants("aircraft.stores-planned", Vehicle))
            Seen.Note("aircraft.stores-planned", Vehicle, values: new List<KeyValuePair<string, double>>
            {
                new("stations", stations.Count(s => s.Plan.Store != null)), new("toCome", StillToCome().Sum(w => w.Count)),
                new("toTakeOff", stations.Count(s => s.InTheWay != null)),
            });
    }

    /// <summary>What is on her now, as a plan: where the load screen starts from on an aircraft nobody has planned for.</summary>
    public Dictionary<string, StationPlan> PlanNow() => Stations.ToDictionary(s => s.Key, s => s.Plan);

    /// <summary>Whether every station holds what is wanted there.</summary>
    public bool AsWanted
    {
        get
        {
            for (int i = 0; i < stations.Count; i++)
            {
                if (!stations[i].AsWanted) return false;
            }
            return true;
        }
    }

    /// <summary>Everything still to be brought, each kind of thing once.</summary>
    public IEnumerable<(ThingDef What, int Count)> StillToCome() =>
        stations.SelectMany(s => s.StillToCome()).GroupBy(w => w.What).Select(g => (g.Key, g.Sum(w => w.Count)));

    // ---- Words ----

    /// <summary>What hangs on her, and the one thing she waits for (JW12).</summary>
    public override string CompInspectStringExtra()
    {
        if (Vehicle?.Faction != Faction.OfPlayer) return "";
        // How plainly she shows, by what hangs on her (JS1), and her sensors (JS7); before anything hangs there too.
        string stores = StoresLine(), seen = AircraftSensors.WithSignature(Vehicle) ?? "";
        return stores.Length == 0 ? seen : seen.Length == 0 ? stores : stores + "\n" + seen;
    }

    string StoresLine()
    {
        if (!HasStations) return "";
        int planned = 0, ready = 0;
        for (int i = 0; i < stations.Count; i++)
        {
            StoreStation station = stations[i];
            if (station.Plan.Store == null && station.Store == null) continue;
            planned++;
            if (station.AsWanted) ready++;
        }
        if (planned == 0 && AsWanted) return "";
        string text = "PhobosStores_Inspect".Translate(ready.Named("READY"), planned.Named("STATIONS"), Mathf.RoundToInt(Kilograms).ToString("N0").Named("KILOGRAMS")).Resolve();
        for (int i = 0; i < stations.Count; i++)
        {
            if (stations[i].Bomb is { } bomb) text += "\n" + "PhobosStores_InspectPod".Translate(bomb.parent.def.LabelCap.Named("STORE"), bomb.State().Named("ROUNDS")).Resolve();
            if (stations[i].Pod is { Endless: false } pod) text += "\n" + "PhobosStores_InspectPod".Translate(pod.parent.def.LabelCap.Named("STORE"), pod.Count.Named("ROUNDS")).Resolve();
        }
        if (ReloadLines() is { } reloading) text += "\n" + reloading;
        return WaitsFor() is { } waits ? text + "\n" + waits : text;
    }

    /// <summary>The one thing the arming waits for, in words, or null when nothing is left to do.</summary>
    public string? WaitsFor()
    {
        if (AsWanted) return null;
        if (!Vehicle.Spawned || Vehicle.Map is not { } map) return null;
        // What somebody aboard reloads has a line of its own.
        if (OnMapFlight.Airborne(Vehicle)) return stations.TrueForAll(s => s.AsWanted || ReloadWants(s) != null) ? null : "PhobosStores_WaitsLanding".Translate().Resolve();
        for (int i = 0; i < stations.Count; i++)
        {
            if (HoldTaken(stations[i])) return "PhobosBomb_WaitsHold".Translate().Resolve();
        }
        foreach ((ThingDef what, int count) in StillToCome())
        {
            int here = 0;
            List<Thing> lying = map.listerThings.ThingsOfDef(what);
            for (int i = 0; i < lying.Count && here < count; i++)
            {
                if (!lying[i].IsForbidden(Faction.OfPlayer)) here += lying[i].stackCount;
            }
            if (here < count)
                return (here == 0 ? "PhobosStores_WaitsNone" : "PhobosStores_WaitsFew").Translate(count.Named("COUNT"), what.label.Named("STORE"), here.Named("HERE")).Resolve();
        }
        if (WaitsForFuze() is { } fuze) return "PhobosBomb_WaitsFuze".Translate(fuze.parent.def.label.Named("STORE"), fuze.Props.fuzeSkill.Named("SKILL")).Resolve();
        return "PhobosStores_WaitsHands".Translate().Resolve();
    }

    // ---- Holding ----

    public ThingOwner GetDirectlyHeldThings() => null!;

    public void GetChildHolders(List<IThingHolder> outChildren)
    {
        for (int i = 0; i < stations.Count; i++) outChildren.Add(stations[i]);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref testStations, "PhobosStores_TestStations");
        // An aircraft with no station, as most have none, writes nothing.
        if (Scribe.mode != LoadSaveMode.Saving || stations.Count > 0) Scribe_Collections.Look(ref stations, "PhobosStores_Stations", LookMode.Deep);
        // Framework 0.958.3: the game leaves the list null where the save wrote none, and this comp is the last of hers to finish loading. Anything
        // that asked her weight before then met a null list.
        stations ??= new List<StoreStation>();
        ExposeDoors();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        stations.RemoveAll(s => s == null);
        specs = null;
        loading = true;
        Settle();
        loading = false;
        specs = null;
    }
}
