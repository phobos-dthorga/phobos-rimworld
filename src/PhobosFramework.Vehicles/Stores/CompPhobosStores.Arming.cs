using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.TopUp;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>
/// Arming her on the ground (JW8 to JW10): the shared topping-up kit brings each thing from store (PhobosTopUp_Stores names this comp), so several
/// people arm several stations at once, each counted against the rest; and what is in the way is taken off first and set down beside her, whole.
/// </summary>
public sealed partial class CompPhobosStores : ITopUpMany
{
    /// <summary>Standing on the ground and not moving: nobody works under a wing that is going anywhere.</summary>
    public bool OnTheGround => Vehicle is { Spawned: true } v && !v.vehiclePather.Moving && !OnMapFlight.Airborne(v);

    void ITopUpMany.TopUpWants(List<TopUpWant> into)
    {
        if (stations.Count == 0 || !OnTheGround) return;
        for (int i = 0; i < stations.Count; i++)
        {
            if (HoldTaken(stations[i])) continue;
            foreach ((ThingDef what, int count) in stations[i].Wants())
            {
                int at = into.FindIndex(w => w.Material == what);
                if (at < 0) into.Add(new TopUpWant(what, count, 1));
                else into[at] = new TopUpWant(what, into[at].Amount + count, 1);
            }
        }
    }

    int ITopUpMany.TicksToStow(ThingDef material, int count) => HungStoresRule.FitTicks(material.BaseMass * count);

    int ITopUpMany.TakeIn(ThingOwner hands, Thing brought, Pawn by)
    {
        // Framework 0.958.3: she may have lifted into a hover, or begun to roll, while it was being fitted. Nothing is hung on her then; the
        // bringer sets it down beside her, as the other three ways to her stations already refuse.
        if (!OnTheGround) return 0;
        ThingDef what = brought.def;
        int taken = 0;
        for (int i = 0; i < stations.Count && !brought.Destroyed && hands.Contains(brought); i++)
        {
            if (HoldTaken(stations[i]) || stations[i].WantsOf(what) is not (> 0 and var wants)) continue;
            int some = Mathf.Min(wants, brought.stackCount);
            taken += what == stations[i].Store ? ThingMoves.Transfer(hands, brought, stations[i].Held, some)
                : stations[i].Pod is { } pod ? LoadPod(pod, brought, some)
                : stations[i].Bomb is { } bomb ? FillBomb(bomb, brought, some) : ThingMoves.Transfer(hands, brought, stations[i].Held, some);
        }
        if (taken == 0) return 0;
        Changed();
        SoundDefOf.Building_Complete.PlayOneShot(new TargetInfo(Vehicle.Position, Vehicle.Map));
        bool hung = PhobosCarriedStoreExtension.Of(what) != null || PhobosStoreCarrierExtension.Of(what) != null;
        if (hung && Seen.Wants("aircraft.store-hung", Vehicle))
            Seen.Note("aircraft.store-hung", Vehicle, what.label, values: new List<KeyValuePair<string, double>>
            {
                new("count", taken), new("kilograms", Kilograms), new("armers", Armers()), new("minutes", HungStoresRule.FitTicks(what.BaseMass) / 41.67),
            });
        Armed();
        return taken;
    }

    /// <summary>Rounds go into the magazine of a pod that hangs on her, and what they were is no more. Returns how many things it took.</summary>
    int LoadPod(CompPhobosGunPod pod, Thing brought, int count)
    {
        int before = pod.Rounds;
        pod.Load(brought.def, count);
        string what = brought.def.label;
        brought.SplitOff(count).Destroy();
        if (Seen.Wants("aircraft.gun-pod-loaded", Vehicle))
            Seen.Note("aircraft.gun-pod-loaded", Vehicle, what, values: new List<KeyValuePair<string, double>>
            {
                new("things", count), new("before", before), new("rounds", pod.Rounds), new("most", pod.Most),
            });
        return count;
    }

    /// <summary>A bomb takes its filling, and what it was is no more. Returns how many things it took.</summary>
    int FillBomb(CompPhobosBombFilling bomb, Thing brought, int count)
    {
        float before = bomb.Kilograms;
        string what = brought.def.label;
        bomb.Fill(brought.def, count);
        brought.SplitOff(count).Destroy();
        string variant = bomb.Stage == BombStage.Filling ? "part" : "full";
        if (Seen.Wants("aircraft.bomb-filled", Vehicle, variant))
            Seen.Note("aircraft.bomb-filled", Vehicle, what, variant, new List<KeyValuePair<string, double>>
            {
                new("things", count), new("share", bomb.Share), new("gained", bomb.Kilograms - before), new("kilograms", bomb.Kilograms), new("armers", Armers()),
            });
        return count;
    }

    /// <summary>Whether a station waits for the hold it lies in: a vehicle stands there, and nothing of it hangs yet.</summary>
    bool HoldTaken(StoreStation station) => station.Spec is { fillsHold: true } && station.Held.Count == 0 && station.Plan.Store != null
        && Vehicle.GetComp<CompPhobosHold>() is { Held.Count: > 0 };

    /// <summary>What lies in the hold on a station of hers, so that no vehicle can be driven in; or null.</summary>
    public Thing? InTheHold
    {
        get
        {
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i].Spec is { fillsHold: true } && stations[i].Hung is { } hung) return hung;
            }
            return null;
        }
    }

    /// <summary>How many people are bringing something to her, or taking something off, now.</summary>
    int Armers()
    {
        int working = 0;
        List<Pawn> pawns = Vehicle.Map.mapPawns.SpawnedPawnsInFaction(Vehicle.Faction);
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i].CurJob is { } job && (job.def == TopUpDefOf.PhobosFramework_TopUp && job.targetB.Thing == Vehicle
                || job.def == StoresDefOf.PhobosVehicleSystems_TakeOffStore && job.targetA.Thing == Vehicle)) working++;
        }
        return working;
    }

    /// <summary>Said once an order, when the last thing is as it should be.</summary>
    void Armed()
    {
        if (!arming || !AsWanted) return;
        arming = false;
        Messages.Message("PhobosStores_MsgAsWanted".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    // ---- Taking off ----

    /// <summary>The first station with something to come off that nobody is at, or -1.</summary>
    public int NextToTakeOff(Pawn by)
    {
        if (stations.Count == 0 || !OnTheGround) return -1;
        for (int i = 0; i < stations.Count; i++)
        {
            if (stations[i].InTheWay != null && !AtWork(i, by, StoresDefOf.PhobosVehicleSystems_TakeOffStore)) return i;
        }
        return -1;
    }

    bool AtWork(int station, Pawn except, JobDef at)
    {
        List<Pawn> pawns = Vehicle.Map.mapPawns.SpawnedPawnsInFaction(except.Faction);
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i] != except && pawns[i].CurJob is { } job && job.def == at && job.targetA.Thing == Vehicle && job.count == station)
                return true;
        }
        return false;
    }

    /// <summary>How long taking off what is in the way at a station takes, ticks; 0 when nothing is.</summary>
    public int TicksToTakeOff(int station) =>
        station >= 0 && station < stations.Count && stations[station].InTheWay is { } thing ? HungStoresRule.FitTicks(StoreWeight.Handled(thing) * thing.stackCount) : 0;

    /// <summary>Takes off what is in the way at a station and sets it down beside whoever did it. The thing set down, or null.</summary>
    public Thing? TakeOff(int station, Pawn by)
    {
        if (station < 0 || station >= stations.Count || !OnTheGround || stations[station].InTheWay is not { } thing) return null;
        string label = thing.def.label;
        Empty(thing, by.Position, by.Map, 0, "taken off");
        if (!stations[station].Held.TryDrop(thing, by.Position, by.Map, ThingPlaceMode.Near, out Thing dropped)) return null;
        Changed();
        if (Seen.Wants("aircraft.store-taken-off", Vehicle))
            Seen.Note("aircraft.store-taken-off", Vehicle, label, values: new List<KeyValuePair<string, double>>
            {
                new("hitPoints", dropped?.HitPoints ?? 0), new("mostHitPoints", dropped?.MaxHitPoints ?? 0), new("kilograms", Kilograms),
            });
        Armed();
        return dropped;
    }
}
