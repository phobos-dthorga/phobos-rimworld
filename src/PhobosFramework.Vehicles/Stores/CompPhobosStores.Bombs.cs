using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The bombs that are filled and fuzed aboard her (Framework 0.963.0, slice rb-s3; docs/development/ramp-bombs.md, RB23 to RB29): the station an upgrade
/// brings, the fuze, what a fire does, and setting a bomb's filling down again.
/// </summary>
public sealed partial class CompPhobosStores
{
    // Her upgrades are not yet hers while a save loads, so every station she may have is hers until they are; not saved.
    bool loading;

    // ---- A station an upgrade brings (RB23) ----

    bool Has(StationSpec spec) => spec.needs == null || loading || Vehicle.GetStatValue(spec.needs) > 0f || Kept(spec);

    /// <summary>A station stays while something hangs there or is wanted there, so a fit that is not back yet as a save loads loses nobody's bomb.</summary>
    bool Kept(StationSpec spec)
    {
        for (int i = 0; i < stations.Count; i++)
        {
            if (stations[i].Key == spec.key) return stations[i].Held.Count > 0 || stations[i].Plan.Store != null;
        }
        return false;
    }

    /// <summary>The stations of her design she has now.</summary>
    List<StationSpec> Own()
    {
        List<StationSpec> all = Props.stations;
        for (int i = 0; i < all.Count; i++)
        {
            if (!Has(all[i])) return all.Where(Has).ToList();
        }
        return all;
    }

    /// <summary>An upgrade came or went: her stations are looked at again.</summary>
    internal void FittingsChanged()
    {
        if (Props.stations.Count == 0 || !Props.stations.Any(static s => s.needs != null)) return;
        specs = null;
    }

    /// <summary>An upgrade was taken off: what hung on a station it brought is set down beside her, filling and all.</summary>
    internal void FitTakenOff()
    {
        bool any = false;
        foreach (StoreStation station in stations)
        {
            if (station.Spec is not { needs: { } needs } || Vehicle.GetStatValue(needs) > 0f) continue;
            station.Plan = StationPlan.Bare;
            while (station.Held.Count > 0 && Vehicle.Spawned)
            {
                Thing thing = station.Held[0];
                Empty(thing, Vehicle.Position, Vehicle.Map, 0, "fit taken off");
                if (!station.Held.TryDrop(thing, Vehicle.Position, Vehicle.Map, ThingPlaceMode.Near, out _)) break;
            }
            any = true;
        }
        if (!any) return;
        specs = null;
        Changed();
    }

    /// <summary>A bomb's filling is set down round a place before the bomb itself is; nothing for anything else.</summary>
    void Empty(Thing thing, IntVec3 at, Map map, double lost, string how)
    {
        if (thing.TryGetComp<CompPhobosBombFilling>() is not { FillingKilograms: > 0f } bomb) return;
        (int down, int had) = bomb.Empty(at, map, lost);
        string variant = lost > 0 ? "wreck" : "whole";
        if (Seen.Wants("aircraft.bomb-emptied", Vehicle, variant))
            Seen.Note("aircraft.bomb-emptied", Vehicle, how, variant, new List<KeyValuePair<string, double>> { new("down", down), new("had", had), new("missing", had - down) });
    }

    // ---- Its fuze (RB26) ----

    /// <summary>The first station whose bomb is full and waits for its fuze, with nobody else at it; or -1.</summary>
    public int NextToFuze(Pawn by)
    {
        if (stations.Count == 0 || !OnTheGround) return -1;
        for (int i = 0; i < stations.Count; i++)
        {
            if (Fuzing(i) != null && !AtWork(i, by, StoresDefOf.PhobosVehicleSystems_FuzeBomb)) return i;
        }
        return -1;
    }

    /// <summary>The bomb at a station that waits for its fuze, where it is still wanted.</summary>
    public CompPhobosBombFilling? Fuzing(int station) =>
        station >= 0 && station < stations.Count && stations[station].InTheWay == null && stations[station].Bomb is { Stage: BombStage.Fuzing } bomb ? bomb : null;

    /// <summary>Somebody works on the fuze of the bomb at a station; true once it is set.</summary>
    public bool WorkOnFuze(int station, Pawn by, float work)
    {
        if (!OnTheGround || Fuzing(station) is not { } bomb) return true;
        if (!bomb.WorkOnFuze(work)) return false;
        Changed();
        if (Seen.Wants("aircraft.bomb-fuzed", Vehicle))
            Seen.Note("aircraft.bomb-fuzed", Vehicle, bomb.parent.def.label, values: new List<KeyValuePair<string, double>>
            {
                new("skill", by.skills?.GetSkill(SkillDefOf.Crafting).Level ?? 0), new("kilograms", bomb.Kilograms),
            });
        Armed();
        return true;
    }

    /// <summary>The bomb that waits for somebody to fuze it, or null.</summary>
    CompPhobosBombFilling? WaitsForFuze()
    {
        for (int i = 0; i < stations.Count; i++)
        {
            if (Fuzing(i) is { } bomb) return bomb;
        }
        return null;
    }

    /// <summary>Why the bomb at a station cannot be let go yet, in words, or null.</summary>
    string? Unready(StoreStation station)
    {
        if (station.Bomb is not { Stage: not BombStage.Ready } bomb) return null;
        NamedArgument store = bomb.parent.def.label.Named("STORE"), who = Vehicle.LabelShort.Named("VEHICLE");
        return bomb.Stage == BombStage.Fuzing ? "PhobosBomb_RefuseNotFuzed".Translate(store, who, bomb.Props.fuzeSkill.Named("SKILL")).Resolve()
            : "PhobosBomb_RefuseNotFull".Translate(store, who, ((float)bomb.Share).ToStringPercent().Named("SHARE")).Resolve();
    }

    // ---- A fire (RB29) ----

    /// <summary>
    /// Looked at on her rare tick. A fire that is on her with a bomb aboard gives a letter and 20 seconds; put out by then, all is well. No hit and no crash
    /// sets one off, since nothing is armed before it leaves. It follows the setting for ammunition that burns in a vehicle.
    /// </summary>
    internal void FireLook(bool burning)
    {
        for (int i = 0; i < stations.Count; i++)
        {
            if (stations[i].Bomb is not { } bomb) continue;
            float seconds = BombFillingRule.FireTicks / 60f - (bomb.FireSecondsLeft ?? 0);
            BombFire now = bomb.FireLook(burning && CookOff.FireMayBurst);
            if (now == BombFire.Nothing) continue;
            NamedArgument store = bomb.parent.def.label.Named("STORE"), who = Vehicle.LabelShort.Named("VEHICLE");
            bool ours = Vehicle.Faction == Faction.OfPlayer;
            string variant = now.ToString();
            if (Seen.Wants("aircraft.bomb-fire", Vehicle, variant))
                Seen.Note("aircraft.bomb-fire", Vehicle, bomb.parent.def.label, variant, new List<KeyValuePair<string, double>> { new("seconds", seconds), new("share", bomb.Share) });
            if (now == BombFire.Warn && ours)
                Find.LetterStack.ReceiveLetter("PhobosBomb_FireLetter".Translate().Resolve(),
                    "PhobosBomb_FireLetterText".Translate(store, who, (BombFillingRule.FireTicks / 60).Named("SECONDS")).Resolve(), LetterDefOf.ThreatBig, Vehicle);
            else if (now == BombFire.Safe && ours) Messages.Message("PhobosBomb_MsgSafe".Translate(store, who).Resolve(), Vehicle, MessageTypeDefOf.PositiveEvent);
            else if (now == BombFire.Burst)
            {
                BurstByFire(stations[i], bomb);
                return;
            }
        }
    }

    /// <summary>The fire has set it off: a full one does what it does where it is dropped, and one part filled bursts as ammunition of that weight does.</summary>
    void BurstByFire(StoreStation station, CompPhobosBombFilling bomb)
    {
        VehiclePawn her = Vehicle;
        ThingDef store = bomb.parent.def;
        Map map = her.Map;
        IntVec3 at = her.Position;
        float filling = bomb.FillingKilograms;
        PhobosLargeBurst? burst = bomb.Stage != BombStage.Filling && VehicleSystemsMod.Settings.largeBombs ? PhobosLargeBurst.Of(store) : null;
        bool flying = OnMapFlight.Airborne(her);
        station.Held.Remove(bomb.parent);
        bomb.parent.Destroy();
        Changed();
        if (burst == null)
        {
            CookOff.Burst(her, filling);
            return;
        }
        LargeBursts.Burst(map, at, burst, onGround: !flying, her, store);
        // On the ground it lay in the middle of her, and nothing is left to judge by a wind. In the air the burst itself says what becomes of her.
        if (!flying && her.Spawned) her.Kill(new DamageInfo(DamageDefOf.Bomb, 1000f), DestroyMode.KillFinalize);
    }
}
