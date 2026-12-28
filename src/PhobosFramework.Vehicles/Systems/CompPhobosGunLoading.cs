using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.TopUp;
using RimWorld;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>A design whose guns are filled by hand while it is parked. In XML, among the vehicle's comps.</summary>
public sealed class CompProperties_PhobosGunLoading : CompProperties
{
    /// <summary>The share of a full gun that must be missing before anyone walks to it (authored: a tenth). An order by hand ignores it.</summary>
    public float leastShare = 0.1f;

    public CompProperties_PhobosGunLoading() => compClass = typeof(CompPhobosGunLoading);
}

/// <summary>
/// Guns filled by many hands (Framework 0.879.0, slice ar-s5; AR41 in docs/development/aircraft-attack-runs.md): colonists carry ammunition
/// from storage straight into a parked aircraft's guns, several at once, through D'thorga Framework's topping up (PhobosTopUp_Guns names this
/// comp and the members below). Nothing passes through her cargo. Vehicle Framework's own loading, into the cargo and from there into the gun,
/// works beside it as before.
///
/// The store here is only the gun's side: a load is made into rounds as it arrives, and what is too little for a round waits for the next.
/// It never holds goods no gun of hers fires: those go to her cargo.
/// </summary>
public sealed class CompPhobosGunLoading : VehicleComp, IThingHolder, ITopUpReceiver
{
    ThingOwner<Thing> store;

    public CompPhobosGunLoading() => store = new ThingOwner<Thing>(this);

    public CompProperties_PhobosGunLoading Props => (CompProperties_PhobosGunLoading)props;

    public override bool TickByRequest => true;

    // ---- What topping up reads (by name, from PhobosTopUp_Guns; keep the names) ----

    /// <summary>What the first of her guns with room wants: what is in it, or was, or, for one never loaded, the first it fires that lies on
    /// this map.</summary>
    public ThingDef? Ammunition
    {
        get
        {
            if (!Loadable) return null;
            IReadOnlyList<VehicleTurret> guns = Vehicle.CompVehicleTurrets.Turrets;
            for (int i = 0; i < guns.Count; i++)
            {
                if (GoodsRoom(guns[i]) > 0 && AmmunitionOf(guns[i]) is { } ammunition) return ammunition;
            }
            return null;
        }
    }

    /// <summary>How much of it all her guns that fire it still take, less what waits here.</summary>
    public int Wanted
    {
        get
        {
            if (Ammunition is not { } ammunition) return 0;
            int room = 0;
            IReadOnlyList<VehicleTurret> guns = Vehicle.CompVehicleTurrets.Turrets;
            for (int i = 0; i < guns.Count; i++)
            {
                if (AmmunitionOf(guns[i]) == ammunition) room += GoodsRoom(guns[i]);
            }
            return Math.Max(0, room - store.TotalStackCountOfDef(ammunition));
        }
    }

    /// <summary>The least worth a walk: a share of the smallest such gun's full load.</summary>
    public int LeastLoad
    {
        get
        {
            if (Ammunition is not { } ammunition) return 1;
            int least = int.MaxValue;
            IReadOnlyList<VehicleTurret> guns = Vehicle.CompVehicleTurrets.Turrets;
            for (int i = 0; i < guns.Count; i++)
            {
                VehicleTurretDef def = guns[i].def;
                if (GoodsRoom(guns[i]) > 0 && AmmunitionOf(guns[i]) == ammunition)
                    least = Math.Min(least, GunLoadRule.LeastWalk(def.magazineCapacity, def.chargePerAmmoCount, Props.leastShare));
            }
            return least == int.MaxValue ? 1 : least;
        }
    }

    /// <summary>Standing on the ground and not moving: nobody fills a gun in the air.</summary>
    bool Loadable => Vehicle is { Spawned: true, CompVehicleTurrets: not null } v && !v.vehiclePather.Moving && !OnMapFlight.Airborne(v);

    static int GoodsRoom(VehicleTurret gun) =>
        gun.def.ammunition == null || gun.def.magazineCapacity <= 0 ? 0 : GunLoadRule.GoodsFor(gun.def.magazineCapacity, gun.shellCount, gun.def.chargePerAmmoCount);

    ThingDef? AmmunitionOf(VehicleTurret gun)
    {
        if (gun.def.ammunition == null) return null;
        if ((gun.loadedAmmo ?? gun.savedAmmoType) is { } known) return known;
        ThingDef? first = null;
        foreach (ThingDef allowed in gun.def.ammunition.AllowedThingDefs)
        {
            first ??= allowed;
            if (Vehicle.Map.listerThings.ThingsOfDef(allowed).Count > 0) return allowed;
        }
        return first;
    }

    // ---- Loading ----

    /// <summary>A load has arrived: her guns that fire it take what they can as rounds.</summary>
    public void ToppedUp()
    {
        if (Vehicle?.CompVehicleTurrets is not { } turrets) return;
        for (int s = store.Count - 1; s >= 0; s--)
        {
            Thing goods = store[s];
            ThingDef what = goods.def;
            int cargoBefore = InCargo(what);
            bool fired = false;
            for (int i = 0; i < turrets.Turrets.Count && !goods.Destroyed; i++)
            {
                VehicleTurret gun = turrets.Turrets[i];
                if (AmmunitionOf(gun) != what) continue;
                fired = true;
                (int rounds, int used) = GunLoadRule.Load(gun.def.magazineCapacity, gun.shellCount, goods.stackCount, gun.def.chargePerAmmoCount);
                if (rounds <= 0) continue;
                goods.SplitOff(used).Destroy();
                gun.loadedAmmo = what;
                gun.shellCount += rounds;
                gun.def.reloadSound?.PlayOneShot(new TargetInfo(Vehicle.Position, Vehicle.Map));
                if (Seen.Wants("aircraft.gun-loaded-by-hand", Vehicle, gun.key))
                {
                    Seen.Note("aircraft.gun-loaded-by-hand", Vehicle, what.label, gun.key,
                        new List<KeyValuePair<string, double>> { new("rounds", rounds), new("goods", used), new("loaded", gun.shellCount),
                            new("toCargo", InCargo(what) - cargoBefore), new("carrying", Carrying()), new("flying", OnMapFlight.Airborne(Vehicle) ? 1 : 0) });
                }
            }
            // A gun taken off, or loaded with something else, while this waited: it is cargo now.
            if (!fired && !goods.Destroyed && Vehicle.inventory?.innerContainer is { } cargo) ThingMoves.Transfer(store, goods, cargo, goods.stackCount);
        }
    }

    int InCargo(ThingDef what) => Vehicle.inventory?.innerContainer.TotalStackCountOfDef(what) ?? 0;

    /// <summary>How many are carrying something to her stores now, for the seen-in-play note.</summary>
    int Carrying()
    {
        int carrying = 0;
        List<Pawn> pawns = Vehicle.Map.mapPawns.SpawnedPawnsInFaction(Vehicle.Faction);
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i].CurJob is { } job && job.def == TopUpDefOf.PhobosFramework_TopUp && job.targetB.Thing == Vehicle) carrying++;
        }
        return carrying;
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        // Taken apart on a map, the ammunition waiting to be loaded is set down whole, as Vehicle Framework sets down her cargo (Framework
        // 0.959.0: before, it was destroyed then too). Any other way she ends, it goes with her.
        if (previousMap != null && VehicleAccess.ModeOf(Vehicle, mode) is DestroyMode.Deconstruct or DestroyMode.Refund)
            store.TryDropAll(parent.Position, previousMap, ThingPlaceMode.Near);
        store.ClearAndDestroyContents();
    }

    // ---- Holding ----

    public ThingOwner GetDirectlyHeldThings() => store;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, store);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref store, "PhobosGunLoading_Store", this);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) store ??= new ThingOwner<Thing>(this);
    }
}
