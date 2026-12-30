using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A weapon an aircraft can fly an attack run with (AR1; docs/development/aircraft-attack-runs.md): a gun (<see cref="RunGun"/>), or things of one
/// kind that she lets go of (<see cref="RunStore"/>, Framework 0.919.0). One shape for both, so the buttons, the placer and the orders never ask
/// which it is; only what is laid on the ground, and how it leaves, differs.
/// </summary>
public abstract class RunWeapon
{
    public readonly CompPhobosFlight Flight;
    public readonly PhobosAttackRunKindDef Kind;

    protected RunWeapon(CompPhobosFlight flight, PhobosAttackRunKindDef kind) => (Flight, Kind) = (flight, kind);

    /// <summary>The key a run in a save finds it by again.</summary>
    public abstract string Key { get; }
    public abstract string Label { get; }
    /// <summary>What is aboard for a run.</summary>
    public abstract int Rounds { get; }
    /// <summary>The most one pass uses.</summary>
    public abstract int PassMost { get; }
    /// <summary>Why it cannot fire now, or null.</summary>
    public abstract string? Refusal();
    /// <summary>The fitted turret of a gun that is one; null for the practice gun and for everything she lets go of.</summary>
    public virtual VehicleTurret? Turret => null;

    /// <summary>The run button's picture: the kind's, so every weapon of one kind reads as that kind of run.</summary>
    public Texture2D Icon => SystemIcons.For(Kind.iconPath);
}

/// <summary>A gun: a Vehicle Framework turret whose Def names a run kind, the practice gun a dev action fits, or one in a pod (<see cref="RunPodGun"/>).</summary>
public class RunGun : RunWeapon
{
    /// <summary>The key the practice gun answers to; a turret answers to its own Vehicle Framework key.</summary>
    public const string PracticeKey = "PhobosPracticeRunGun";

    public readonly VehicleTurretDef Gun;
    readonly VehicleTurret? turret;

    public RunGun(CompPhobosFlight flight, VehicleTurretDef gun, PhobosAttackRunKindDef kind, VehicleTurret? turret) : base(flight, kind) =>
        (Gun, this.turret) = (gun, turret);

    public override VehicleTurret? Turret => turret;

    public override string Key => turret?.key ?? PracticeKey;

    /// <summary>The weapon's name, calibre and all: the turret's own button name where it has one, else its Def's.</summary>
    public override string Label => turret is { gizmoLabel: { Length: > 0 } named } ? named : Gun.label;

    /// <summary>Rounds aboard for a run. A gun fed from nothing (Vehicle Framework's endless guns) fires a full pass every time.</summary>
    public override int Rounds => turret == null ? Flight.PracticeRounds : Gun.ammunition == null ? Kind.roundsAPass : turret.shellCount;

    public override int PassMost => Kind.roundsAPass;

    /// <summary>The gun's rate of fire, from its first fire mode.</summary>
    public double RoundsPerSecond => 60.0 / Math.Max(1, Gun.fireModes is { Count: > 0 } modes ? modes[0].ticksBetweenShots : 6);

    public virtual ThingDef? Bullet => turret?.ProjectileDef ?? Gun.projectile;

    /// <summary>What is in it, for Combat Extended's own figures; null where it is no shell of its own.</summary>
    public virtual ThingDef? Shells => turret?.loadedAmmo;

    /// <summary>Where its muzzle is, cells to her right and ahead of her middle, for one that is not in a turret of hers; else null.</summary>
    public virtual (double Aside, double Along)? Muzzle => null;

    /// <summary>Why this weapon cannot fire now, or null: nothing aboard (and what to load), or its part broken.</summary>
    public override string? Refusal()
    {
        NamedArgument weapon = Label.Named("WEAPON");
        if (turret != null && RunGuns.IsDisabled(turret, out string? reason))
        {
            return reason.NullOrEmpty() ? "PhobosAttackRun_RefuseGunOut".Translate(weapon).Resolve()
                : "PhobosAttackRun_RefuseGunOutWhy".Translate(weapon, reason.Named("WHY")).Resolve();
        }
        if (Rounds > 0 && Bullet != null) return null;
        return NoRounds(weapon);
    }

    protected virtual string NoRounds(NamedArgument weapon) => turret == null ? "PhobosAttackRun_RefuseNoRoundsPractice".Translate(weapon).Resolve()
        : "PhobosAttackRun_RefuseNoRounds".Translate(weapon, (Gun.ammunition?.Summary ?? "").Named("AMMUNITION"), Flight.Vehicle.LabelShort.Named("VEHICLE")).Resolve();

    /// <summary>One round leaves the gun's store.</summary>
    public virtual void Take()
    {
        if (turret == null) Flight.TakePracticeRound();
        else if (Gun.ammunition != null) turret.ConsumeChamberedShot();
    }
}

/// <summary>The gun in a pod that hangs on one of her stations (Framework 0.930.0; docs/development/vehicle-f35b-stores.md, JW17). It fires for as long as the
/// pod hangs there and has rounds, and is loaded by hand on the ground with her stores.</summary>
public sealed class RunPodGun : RunGun
{
    /// <summary>What such a gun's key begins with; its station's follows.</summary>
    public const string KeyPrefix = "Pod:";

    readonly StationSpec station;
    readonly CompPhobosGunPod pod;

    public RunPodGun(CompPhobosFlight flight, StationSpec station, CompPhobosGunPod pod, PhobosAttackRunKindDef kind) : base(flight, pod.Gun, kind, null) =>
        (this.station, this.pod) = (station, pod);

    public override string Key => KeyPrefix + station.key;
    public override string Label => pod.parent.def.label;
    public override int Rounds => pod.Rounds;
    public override ThingDef? Bullet => pod.Bullet;
    public override ThingDef? Shells => pod.Shells;
    // A pod is about two metres long either side of where it hangs [authored].
    public override (double Aside, double Along)? Muzzle => (station.aside, station.along + 2);

    protected override string NoRounds(NamedArgument weapon) =>
        "PhobosStores_RefusePodEmpty".Translate(weapon, Flight.Vehicle.LabelShort.Named("VEHICLE")).Resolve();

    public override void Take()
    {
        if (!pod.Endless) pod.Take();
    }
}

/// <summary>One place a thing hangs that an aircraft lets go of: its number, where it lies from her middle in cells (to her right, and ahead), and
/// how many of the thing asked for hang there.</summary>
public readonly record struct RunStation(int Id, double Aside, double Along, int Count);

/// <summary>
/// Where an aircraft's bombs, rockets and missiles hang (Framework 0.919.0; docs/development/aircraft-attack-runs.md, slice ar-s2): the small
/// interface an attack run lets things go through. A comp of the vehicle that implements it is found by itself. The run asks what is aboard,
/// lays the run for it, and calls <see cref="Release"/> as each leaves; the fall, the burst and the drawing are the run's.
/// </summary>
public interface IPhobosRunStores
{
    /// <summary>What hangs aboard that a run can let go, each kind of thing once, in a stable order: every Def with a
    /// <see cref="PhobosStoreExtension"/>. Asked for each frame while she is selected, so answer from what is already worked out.</summary>
    IReadOnlyList<ThingDef> StoresAboard { get; }

    /// <summary>Adds the stations that hold this thing, in the order they are to be emptied (left, right, left: a pair leaves from both sides).</summary>
    void Stations(ThingDef store, List<RunStation> into);

    /// <summary>Why this thing cannot leave now, in words for the player, or null.</summary>
    string? Refusal(ThingDef store);

    /// <summary>What is true of letting this thing go that the player should know before the press, in words, or null (Framework 0.931.0).</summary>
    string? Notice(ThingDef store) => null;

    /// <summary>Lets one go from a station: what was aboard is one fewer. False where it did not leave; it then stays aboard, as one held.</summary>
    bool Release(ThingDef store, int station);

    /// <summary>How long until one may leave, once <see cref="MakeReady"/> was called: a bay's doors opening. 0: at once. One due before then is
    /// held.</summary>
    int TicksToReady(ThingDef store) => 0;

    /// <summary>A run will want this thing within <see cref="TicksToReady"/>: open what covers it. Called every tick from then until the last has left.</summary>
    void MakeReady(ThingDef store)
    {
    }
}

/// <summary>Things of one Def that she lets go of on a run.</summary>
public sealed class RunStore : RunWeapon
{
    /// <summary>What a store's key begins with; its Def's name follows.</summary>
    public const string KeyPrefix = "Store:";

    static readonly List<RunStation> asked = new();

    public readonly IPhobosRunStores Holder;
    public readonly ThingDef Def;
    public readonly PhobosStoreExtension Figures;

    public RunStore(CompPhobosFlight flight, IPhobosRunStores holder, ThingDef def, PhobosStoreExtension figures) : base(flight, figures.kind!) =>
        (Holder, Def, Figures) = (holder, def, figures);

    public override string Key => KeyPrefix + Def.defName;
    public override string Label => Def.label;
    public override int PassMost => Kind.Targeted ? Kind.maxTargets : Kind.storesAPass;

    public override int Rounds
    {
        get
        {
            asked.Clear();
            Holder.Stations(Def, asked);
            int count = 0;
            for (int i = 0; i < asked.Count; i++) count += asked[i].Count;
            return count;
        }
    }

    /// <summary>The station of this number; one at her middle where the holder no longer lists it.</summary>
    public RunStation Station(int id)
    {
        asked.Clear();
        Holder.Stations(Def, asked);
        for (int i = 0; i < asked.Count; i++)
        {
            if (asked[i].Id == id) return asked[i];
        }
        return new RunStation(id, 0, 0, 0);
    }

    /// <summary>The station with the most of them, the first of equals; null where none may leave.</summary>
    public RunStation? Fullest()
    {
        asked.Clear();
        Holder.Stations(Def, asked);
        int fullest = ReleaseRule.Fullest(asked.ConvertAll(static s => s.Count));
        return fullest < 0 ? null : asked[fullest];
    }

    public override string? Refusal()
    {
        if (Holder.Refusal(Def) is { } why) return why;
        if (!VehicleSystemsMod.Settings.largeBombs && PhobosLargeBurst.Of(Def) != null) return "PhobosBurst_RefuseNotAllowed".Translate().Resolve();
        return Rounds > 0 ? null : "PhobosAttackRun_RefuseNoStores".Translate(Flight.Vehicle.LabelShort.Named("VEHICLE"), Label.Named("WEAPON")).Resolve();
    }
}

/// <summary>The weapons of an aircraft that take a run, in a stable order: her guns, then what she lets go of.</summary>
public static class AttackRunWeapons
{
    public const string PracticeGunDefName = "Phobos_PracticeRunGun";

    static VehicleTurretDef? practiceGun;
    static bool practiceLooked;

    /// <summary>The practice gun's Def, the Framework's own; null where it did not load.</summary>
    public static VehicleTurretDef? PracticeGun
    {
        get
        {
            if (practiceLooked) return practiceGun;
            practiceLooked = true;
            return practiceGun = DefDatabase<VehicleTurretDef>.GetNamedSilentFail(PracticeGunDefName);
        }
    }

    public static IEnumerable<RunWeapon> Of(CompPhobosFlight flight)
    {
        if (flight.Vehicle.CompVehicleTurrets?.Turrets is { Count: > 0 } turrets)
        {
            for (int i = 0; i < turrets.Count; i++)
            {
                VehicleTurret turret = turrets[i];
                if (turret.def.GetModExtension<PhobosAttackRunExtension>() is { kind: { } kind }) yield return new RunGun(flight, turret.def, kind, turret);
            }
        }
        if (flight.PracticeGunFitted && PracticeGun is { } gun && gun.GetModExtension<PhobosAttackRunExtension>() is { kind: { } practice })
            yield return new RunGun(flight, gun, practice, null);
        if (flight.Stores is { HasPods: true } stores)
        {
            IReadOnlyList<StoreStation> stations = stores.Stations;
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i] is { Spec: { } spec, Pod: { } pod } && pod.Gun.GetModExtension<PhobosAttackRunExtension>() is { kind: { } podKind })
                    yield return new RunPodGun(flight, spec, pod, podKind);
            }
        }
        List<ThingComp> comps = flight.Vehicle.AllComps;
        for (int c = 0; c < comps.Count; c++)
        {
            if (comps[c] is not IPhobosRunStores holder) continue;
            IReadOnlyList<ThingDef> aboard = holder.StoresAboard;
            for (int i = 0; i < aboard.Count; i++)
            {
                if (PhobosStoreExtension.Of(aboard[i]) is { kind: not null } figures) yield return new RunStore(flight, holder, aboard[i], figures);
            }
        }
    }

    public static RunWeapon? Find(CompPhobosFlight flight, string? key)
    {
        if (key == null) return null;
        foreach (RunWeapon weapon in Of(flight))
        {
            if (weapon.Key == key) return weapon;
        }
        return null;
    }
}
