using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What the player wants on one station: a store and how many, and whether its pylon or rail hangs there. No store: nothing.</summary>
public readonly record struct StationPlan(ThingDef? Store, int Count, bool Carrier)
{
    public static readonly StationPlan Bare = new(null, 0, false);
}

/// <summary>
/// One station of one aircraft (JW1, JW7): what hangs there now, held as the very things a person carried to it, and what the player wants there. The
/// want stays when a store is let go, so she is armed again with the same. Saved with the aircraft.
/// </summary>
public sealed class StoreStation : IExposable, IThingHolder
{
    string key = "";
    ThingOwner<Thing> held;
    ThingDef? wantedStore;
    int wantedCount;
    bool wantedCarrier;

    // Set again as the aircraft loads; not saved.
    CompPhobosStores? stores;
    StationSpec? spec;

    /// <summary>For loading a save only.</summary>
    public StoreStation() => held = new ThingOwner<Thing>(this);

    public StoreStation(CompPhobosStores stores, StationSpec spec) : this()
    {
        key = spec.key;
        Belong(stores, spec);
    }

    public string Key => key;
    /// <summary>What the design says of it; null for one the design no longer has, whose things are then set down.</summary>
    public StationSpec? Spec => spec;
    public ThingOwner<Thing> Held => held;

    internal void Belong(CompPhobosStores owner, StationSpec? of) => (stores, spec) = (owner, of);

    // ---- What hangs there ----

    /// <summary>Its pylon or rail, when it hangs there.</summary>
    public Thing? Carrier
    {
        get
        {
            if (spec?.carrier is not { } wanted) return null;
            for (int i = 0; i < held.Count; i++)
            {
                if (held[i].def == wanted) return held[i];
            }
            return null;
        }
    }

    /// <summary>What hangs on it, its pylon apart.</summary>
    public Thing? Hung
    {
        get
        {
            for (int i = 0; i < held.Count; i++)
            {
                if (held[i].def != spec?.carrier) return held[i];
            }
            return null;
        }
    }

    public ThingDef? Store => Hung?.def;

    /// <summary>The magazine of what hangs there, where it is a pod with a gun in it.</summary>
    public CompPhobosGunPod? Pod => Hung?.TryGetComp<CompPhobosGunPod>();

    public int Count
    {
        get
        {
            int count = 0;
            for (int i = 0; i < held.Count; i++)
            {
                if (held[i].def != spec?.carrier) count += held[i].stackCount;
            }
            return count;
        }
    }

    public int CountOf(ThingDef store) => Store == store ? Count : 0;

    // ---- What the player wants there ----

    public StationPlan Plan
    {
        get => new(wantedStore, wantedCount, wantedCarrier);
        // A store needs its pylon first, so wanting one is wanting the other.
        internal set => (wantedStore, wantedCount, wantedCarrier) = (value.Store, value.Store == null ? 0 : value.Count, spec?.carrier != null && (value.Carrier || value.Store != null));
    }

    /// <summary>What must come off before the plan can be met, or null: another store than the one wanted, or a pylon nobody wants.</summary>
    public Thing? InTheWay
    {
        get
        {
            if (Hung is { } hung) return hung.def == wantedStore && Count <= wantedCount ? null : hung;
            return !wantedCarrier ? Carrier : null;
        }
    }

    /// <summary>How many things would come off for a plan, and what would then be brought: a store too many, or of another kind, comes off alone; a pylon
    /// only when no plan wants it.</summary>
    public int ToComeOff(StationPlan plan)
    {
        int kept = plan.Store != null && plan.Store == Store ? System.Math.Min(plan.Count, Count) : 0;
        return Count - kept + (Carrier != null && !(plan.Carrier || plan.Store != null) ? 1 : 0);
    }

    /// <summary>The next thing to bring to it, and how many; null when nothing is wanted, or something must come off first.</summary>
    public (ThingDef What, int Count)? Wants
    {
        get
        {
            if (spec == null || InTheWay != null) return null;
            if (wantedCarrier && Carrier == null && spec.carrier is { } carrier) return (carrier, 1);
            if (wantedStore is { } store && Count < wantedCount) return (store, wantedCount - Count);
            return Reload;
        }
    }

    /// <summary>What the magazine of the pod that hangs there wants, and how many; null where none does, or nobody wants the pod.</summary>
    (ThingDef What, int Count)? Reload => wantedStore != null && Store == wantedStore ? Pod?.Wants(stores?.Vehicle?.MapHeld) : null;

    /// <summary>Everything still to come before the plan is met: a pylon and what hangs on it are two.</summary>
    public IEnumerable<(ThingDef What, int Count)> StillToCome() => StillToCome(Plan);

    /// <summary>The same for a plan not yet ordered.</summary>
    public IEnumerable<(ThingDef What, int Count)> StillToCome(StationPlan plan)
    {
        if ((plan.Carrier || plan.Store != null) && Carrier == null && spec?.carrier is { } carrier) yield return (carrier, 1);
        if (plan.Store is { } store && CountOf(store) < plan.Count) yield return (store, plan.Count - CountOf(store));
        else if (plan.Store != null && plan.Store == Store && Pod?.Wants(stores?.Vehicle?.MapHeld) is { } rounds) yield return rounds;
    }

    public bool AsWanted => InTheWay == null && Wants == null;

    // ---- What it comes to ----

    /// <summary>What hangs there, for the sums: its pylon and its stores.</summary>
    public IEnumerable<HungStore> ForSum() => spec == null ? new List<HungStore>() : ForSum(spec, new StationPlan(Store, Count, Carrier != null));

    /// <summary>The same for what might hang there.</summary>
    public static IEnumerable<HungStore> ForSum(StationSpec spec, StationPlan plan)
    {
        if (plan.Carrier && spec.carrier is { } carrier && PhobosStoreCarrierExtension.Of(carrier) is { } rack)
            yield return new HungStore(spec.place, 1, carrier.BaseMass, rack.outsideSquareMetres, rack.outsideLoss);
        if (plan.Store is { } store && PhobosCarriedStoreExtension.Of(store) is { } figures)
            yield return new HungStore(spec.place, plan.Count, store.BaseMass, figures.outsideSquareMetres, figures.outsideLoss);
    }

    // ---- Holding ----

    public IThingHolder? ParentHolder => stores;

    public ThingOwner GetDirectlyHeldThings() => held;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, held);

    public void ExposeData()
    {
        Scribe_Values.Look(ref key, "key", "");
        Scribe_Deep.Look(ref held, "held", this);
        Scribe_Defs.Look(ref wantedStore, "wantedStore");
        Scribe_Values.Look(ref wantedCount, "wantedCount");
        Scribe_Values.Look(ref wantedCarrier, "wantedCarrier");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        held ??= new ThingOwner<Thing>(this);
        key ??= "";
        if (wantedStore == null) wantedCount = 0;
    }
}
