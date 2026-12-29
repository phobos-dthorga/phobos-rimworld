using System;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A vehicle's fuel tanks when they are holed (Framework 0.977.0; docs/development/aircraft-protection.md, GP12 to GP15): whether the round
/// bursts the tank (<see cref="TankBurstRule"/>), what stops it (foam, or a running machine that fills it with nitrogen), and which holes a
/// self-sealing liner has closed. Works on any faction's vehicle, by what is fitted. Asked when a hit lands; a rare tick reads it only while
/// a hole is sealed. The comp holds one and saves its sealed holes.
/// </summary>
public sealed class VehicleFuelTanks
{
    /// <summary>The role every loadout gives a vehicle's fuel tanks.</summary>
    public const string TankRole = "FuelTank";
    /// <summary>What the three fittings grant (Fittings_FuelTanks.xml).</summary>
    public const string LinerGrant = "SelfSealingTank";
    public const string FoamGrant = "FuelTankFoam";
    public const string InertingGrant = "FuelTankInerting";

    readonly CompPhobosVehicleSystems comp;

    internal VehicleFuelTanks(CompPhobosVehicleSystems comp) => this.comp = comp;

    /// <summary>The health each lined tank lost to holes its liner closed, by part key. Saved by the comp; null while there is none.</summary>
    internal Dictionary<string, float>? sealedHoles;

    /// <summary>What each tank has lost this tick: Combat Extended may hit a part twice with one round, and the two are one hole.</summary>
    readonly Dictionary<string, Blow> blows = new();
    int blowTick = -1;
    /// <summary>When the burst each tank is already lit for goes off, so a second round does not light it twice.</summary>
    readonly Dictionary<string, int> litUntil = new();
    int heldToldAt = int.MinValue;
    int lastHitTick = int.MinValue;

    struct Blow
    {
        public float lost;
        public float closed;
        public bool torn;
    }

    /// <summary>What keeps this vehicle's tanks from bursting now. Foam counts whether or not its mount still stands; the nitrogen machine
    /// only while it stands and runs.</summary>
    public TankGuard Guard =>
        comp.Fittings.Carries(FoamGrant) ? TankGuard.Foam
        : comp.Fittings.GrantsPowered(InertingGrant) ? TankGuard.Inerting
        : TankGuard.None;

    /// <summary>Whether this part is a fuel tank that cannot burst now.</summary>
    public bool Guarded(VehicleComponent part) => comp.PartPlays(part, TankRole) && Guard != TankGuard.None;

    /// <summary>Whether the tank wears a self-sealing liner.</summary>
    public bool Lined(VehicleComponent part) => comp.Fittings.FittedOn(part.props.key)?.grants.Contains(LinerGrant) == true;

    /// <summary>The health the tank lost to holes its liner closed.</summary>
    public float SealedOn(VehicleComponent part) => sealedHoles != null && sealedHoles.TryGetValue(part.props.key, out float closed) ? closed : 0f;

    /// <summary>Whether fuel comes out of this part now: holed past the share its design leaks at, less what its liner has closed. Vehicle
    /// Framework knows only that some tank leaks.</summary>
    public bool Leaks(VehicleComponent part) =>
        part.props.GetReactor<Reactor_FuelLeak>() is { } leak && part.HealthPercent <= LeakPoint(part, leak);

    float LeakPoint(VehicleComponent part, Reactor_FuelLeak design) =>
        (float)TankBurstRule.LeaksAtOrBelow(design.healthPercent, SealedOn(part), part.MaxHealth);

    /// <summary>How full the tanks are, how warm it is outdoors, and the health a tank must lose at once to burst, as they stand now. Null
    /// off a map, where nothing bursts.</summary>
    public (float fullness, float outdoors, float needed)? BurstNow
    {
        get
        {
            VehiclePawn? vehicle = comp.Vehicle;
            if (vehicle is not { Spawned: true }) return null;
            PhobosFuelTankRulesDef rules = PhobosFuelTankRulesDef.Rules;
            float outdoors = vehicle.Map.mapTemperature.OutdoorTemp;
            float fullness = vehicle.CompFueledTravel is { FuelCapacity: > 0f } fuel ? Mathf.Clamp01(fuel.Fuel / fuel.FuelCapacity) : 0f;
            float needed = (float)TankBurstRule.LossToBurst(fullness, rules.burstLossByTemperature.Evaluate(outdoors), rules.burstLossEmpty, rules.burstLossFull);
            return (fullness, outdoors, needed);
        }
    }

    // ---- A hit ----

    /// <summary>
    /// A part lost health to a hit. On a fuel tank, its liner closes a small hole, and a round that lights fuel bursts it if it took enough at
    /// once. Returns whether the hole was closed, so that no part-hit rule makes it leak.
    /// </summary>
    internal bool NoteHit(VehicleComponent part, float lost, DamageDef? damage, ThingDef? weapon)
    {
        if (lost <= 0f || VehicleSystemsMod.Settings.showOnly || !comp.PartPlays(part, TankRole)) return false;
        string key = part.props.key;
        int now = GameNow.Ticks();
        lastHitTick = now;
        if (blowTick != now)
        {
            blowTick = now;
            blows.Clear();
        }
        blows.TryGetValue(key, out Blow blow);
        blow.lost += lost;
        TankRound round = TankRounds.Read(damage, weapon);
        bool closed = Close(part, key, lost, round, ref blow);
        blows[key] = blow;
        if (TankBurstRule.Lights(round)) TryBurst(part, key, blow.lost, round);
        // Combat Extended's part step raises only DamageTaken, and Vehicle Framework looks at a holed tank for leaks on HealthChanged.
        ApplyLeaks(lookAgain: CombatExtendedAmmo.Active);
        return closed;
    }

    /// <summary>Closes the hole if the tank is lined and the hole small enough. The second half of a blow that makes the whole of it too large
    /// opens what the first half closed.</summary>
    bool Close(VehicleComponent part, string key, float lost, TankRound round, ref Blow blow)
    {
        if (!Lined(part)) return false;
        PhobosFuelTankRulesDef rules = PhobosFuelTankRulesDef.Rules;
        float largest = CombatExtendedAmmo.Active ? rules.sealedLossCombatExtended : rules.sealedLoss;
        if (blow.torn || part.Health <= 0f || !TankBurstRule.Seals(round, blow.lost, largest))
        {
            if (blow.closed > 0f) SetSealed(key, SealedOn(part) - blow.closed);
            blow.closed = 0f;
            blow.torn = true;
            return false;
        }
        SetSealed(key, (float)TankBurstRule.SealedAfterRepair(SealedOn(part) + lost, part.Health, part.MaxHealth));
        blow.closed += lost;
        if (Seen.Wants("vehicles.liner-sealed", comp.Vehicle))
            Seen.Note("vehicles.liner-sealed", comp.Vehicle, key, null, new[]
            {
                new KeyValuePair<string, double>("lost", blow.lost), new KeyValuePair<string, double>("sealed", SealedOn(part)),
                new KeyValuePair<string, double>("leaks", Leaks(part) ? 1 : 0),
            });
        return true;
    }

    void SetSealed(string key, float health)
    {
        if (health <= 0.01f)
        {
            sealedHoles?.Remove(key);
            return;
        }
        (sealedHoles ??= new Dictionary<string, float>())[key] = health;
    }

    /// <summary>Lights the tank if it is one of ours that can burst and the round took enough of it, unless foam or nitrogen stops it.</summary>
    void TryBurst(VehicleComponent part, string key, float lost, TankRound round)
    {
        if (part.props.reactors?.OfType<Reactor_PhobosTankBurst>().FirstOrDefault() is not { } burst || BurstNow is not { } state) return;
        VehiclePawn vehicle = comp.Vehicle;
        if (!TankBurstRule.WouldBurst(round, lost, state.needed))
        {
            if (Seen.Wants("vehicles.tank-stood", vehicle)) Seen.Note("vehicles.tank-stood", vehicle, key, null, Figures(lost, state));
            return;
        }
        TankGuard guard = Guard;
        if (guard != TankGuard.None)
        {
            Held(part, guard, "ours");
            return;
        }
        int now = GameNow.Ticks();
        if (litUntil.TryGetValue(key, out int until) && now < until) return;
        litUntil[key] = now + burst.wickTicks;
        if (!burst.Light(vehicle, part)) return;
        if (vehicle.Faction == Faction.OfPlayer)
        {
            VehicleNotices.Send("PhobosFuelTank_Lit".Translate(vehicle.LabelShort.Named("VEHICLE"), part.props.label.Named("PART"),
                (round.Explodes ? "PhobosFuelTank_LitByExplosion" : "PhobosFuelTank_LitByFire").Translate().Named("CAUSE"),
                burst.wickTicks.ToStringSecondsFromTicks().Named("TIME"), state.fullness.ToStringPercent().Named("FULL"),
                state.outdoors.ToStringTemperature("F0").Named("TEMPERATURE")).Resolve(), vehicle, MessageTypeDefOf.NegativeEvent);
        }
        if (Seen.Wants("vehicles.tank-burst", vehicle)) Seen.Note("vehicles.tank-burst", vehicle, key, null, Figures(lost, state));
    }

    static KeyValuePair<string, double>[] Figures(float lost, (float fullness, float outdoors, float needed) state) => new[]
    {
        new KeyValuePair<string, double>("lost", lost), new KeyValuePair<string, double>("needed", state.needed),
        new KeyValuePair<string, double>("over", lost - state.needed),
        new KeyValuePair<string, double>("full", state.fullness), new KeyValuePair<string, double>("outdoors", state.outdoors),
    };

    /// <summary>A tank that would have burst did not: the player is told, at most once an hour for a vehicle.</summary>
    /// <param name="roll">Whose decision it was: "ours", or "other" for another author's tank, by Vehicle Framework's own chance.</param>
    internal void Held(VehicleComponent part, TankGuard guard, string roll)
    {
        VehiclePawn vehicle = comp.Vehicle;
        string variant = (guard == TankGuard.Foam ? "foam-" : "inerting-") + roll;
        if (Seen.Wants("vehicles.tank-held", vehicle, variant)) Seen.Note("vehicles.tank-held", vehicle, part.props.key, variant);
        if (vehicle.Faction != Faction.OfPlayer) return;
        int now = GameNow.Ticks();
        if (heldToldAt != int.MinValue && now - heldToldAt < PhobosFuelTankRulesDef.Rules.heldMessageHours * GenDate.TicksPerHour) return;
        heldToldAt = now;
        VehicleNotices.Tell(vehicle, (guard == TankGuard.Foam
            ? "PhobosFuelTank_HeldFoam".Translate(vehicle.LabelShort.Named("VEHICLE"), part.props.label.Named("PART"))
            : "PhobosFuelTank_HeldInerting".Translate(vehicle.LabelShort.Named("VEHICLE"), part.props.label.Named("PART"))).Resolve(), MessageTypeDefOf.NeutralEvent);
    }

    // ---- Repairs, fittings and the leak ----

    /// <summary>A tank was repaired: the holes it no longer has are no longer sealed ones.</summary>
    internal void NoteRepair(VehicleComponent part)
    {
        float before = SealedOn(part);
        if (before <= 0f) return;
        SetSealed(part.props.key, (float)TankBurstRule.SealedAfterRepair(before, part.Health, part.MaxHealth));
        ApplyLeaks();
    }

    /// <summary>A liner taken off, or lost with its tank, opens the holes it had closed.</summary>
    internal void FittingsChanged()
    {
        if (sealedHoles is not { Count: > 0 }) return;
        foreach (string key in sealedHoles.Keys.ToList())
        {
            if (comp.Vehicle.statHandler?.GetComponent(key) is { } part && Lined(part)) continue;
            sealedHoles.Remove(key);
        }
        ApplyLeaks();
    }

    /// <summary>On the vehicle's rare tick: Vehicle Framework makes its list of tanks again with each load, so the sealed holes are put back.</summary>
    internal void RareTick()
    {
        if (sealedHoles is { Count: > 0 }) ApplyLeaks();
        if (Seen.On) CheckLeakRate();
    }

    static readonly Func<CompFueledTravel, List<(VehicleComponent component, Reactor_FuelLeak fuelLeak)>>? FuelComponents = Getter();

    static Func<CompFueledTravel, List<(VehicleComponent component, Reactor_FuelLeak fuelLeak)>>? Getter() =>
        AccessTools.PropertyGetter(typeof(CompFueledTravel), "FuelComponents") is { } getter
            ? AccessTools.MethodDelegate<Func<CompFueledTravel, List<(VehicleComponent component, Reactor_FuelLeak fuelLeak)>>>(getter)
            : null;

    /// <summary>
    /// Tells Vehicle Framework when each tank leaks: it keeps, for each vehicle, a list of its tanks with the reaction that says so. A tank with
    /// sealed holes gets a copy of that reaction with a lower share; the design's own, which every vehicle of the kind shares, is never
    /// changed. Then it looks at the leaks again, if something changed or the caller asks.
    /// </summary>
    internal void ApplyLeaks(bool lookAgain = false)
    {
        VehiclePawn? vehicle = comp.Vehicle;
        if (vehicle?.CompFueledTravel is not { } fuel || FuelComponents?.Invoke(fuel) is not { Count: > 0 } tanks) return;
        bool changed = false;
        for (int i = 0; i < tanks.Count; i++)
        {
            (VehicleComponent part, Reactor_FuelLeak now) = tanks[i];
            if (part.props.GetReactor<Reactor_FuelLeak>() is not { } design) continue;
            float point = LeakPoint(part, design);
            if (Mathf.Approximately(now.healthPercent, point)) continue;
            tanks[i] = (part, Mathf.Approximately(point, design.healthPercent) ? design : new Reactor_FuelLeak { healthPercent = point, rate = design.rate });
            changed = true;
        }
        if ((changed || lookAgain) && !vehicle.Destroyed) vehicle.EventRegistry?[VehicleEventDefOf.HealthChanged]?.ExecuteEvents();
    }

    // ---- What the testing notes measure ----

    float leakFuelBefore = -1f;
    int leakLookedAt = int.MinValue;

    /// <summary>
    /// With testing notes on: the fuel a parked, leaking vehicle lost since the last look, against what its holed tanks should leak in that
    /// time (Vehicle Framework 1.7 also counts one unit a tick for each sound tank, which our patch below stops).
    /// </summary>
    void CheckLeakRate()
    {
        VehiclePawn vehicle = comp.Vehicle;
        int now = GameNow.Ticks();
        float before = leakFuelBefore;
        int since = leakLookedAt;
        bool still = vehicle.Spawned && vehicle.CompFueledTravel is { FuelLeaking: true, EmptyTank: false } && !vehicle.ignition.Drafted
            && comp.FireShare <= 0f && !vehicle.vehiclePather.Moving;
        leakLookedAt = now;
        leakFuelBefore = still ? vehicle.CompFueledTravel!.Fuel : -1f;
        if (!still || before <= 0f || lastHitTick >= since || FuelComponents?.Invoke(vehicle.CompFueledTravel!) is not { } tanks) return;
        double due = 0;
        foreach ((VehicleComponent part, Reactor_FuelLeak leak) in tanks)
        {
            if (part.HealthPercent > leak.healthPercent) continue;
            int ticks = CompFueledTravel.TicksPerLeak(part.HealthPercent, leak.healthPercent, leak.rate);
            if (ticks > 0) due += (now - since) / (double)ticks;
        }
        double lost = before - leakFuelBefore;
        if (lost <= 0) return;
        bool held = lost <= due * 1.1 + 3;
        if (Seen.WantsResult("vehicles.leak-rate", held, vehicle))
            Seen.Result("vehicles.leak-rate", held, vehicle, values: new[] { new KeyValuePair<string, double>("lost", lost), new KeyValuePair<string, double>("due", due) });
    }
}

/// <summary>
/// What a round does to fuel, read from the damage it dealt and from the round itself (Framework 0.977.0): a shell that also burns, or a
/// Combat Extended round with a second effect (armour-piercing incendiary, high explosive incendiary), whose bullet and fire arrive apart.
/// </summary>
public static class TankRounds
{
    static readonly Dictionary<ThingDef, TankRound> byWeapon = new();

    public static TankRound Read(DamageDef? damage, ThingDef? weapon)
    {
        TankRound carried = weapon == null ? default : OfWeapon(weapon);
        return new TankRound(carried.Explodes || damage?.isExplosive == true, carried.Burns || Burns(damage));
    }

    /// <summary>Whether this kind of damage is fire or heat.</summary>
    static bool Burns(DamageDef? damage) =>
        damage != null && (damage.armorCategory?.defName == "Heat" || typeof(DamageWorker_Flame).IsAssignableFrom(damage.workerClass));

    /// <summary>The second effects of what a weapon fires: the game names the gun, Combat Extended the round itself.</summary>
    static TankRound OfWeapon(ThingDef weapon)
    {
        if (byWeapon.TryGetValue(weapon, out TankRound known)) return known;
        bool explodes = false, burns = false;
        void Add(DamageDef? also)
        {
            explodes |= also?.isExplosive == true;
            burns |= Burns(also);
        }
        IEnumerable<ThingDef?> rounds = weapon.projectile != null ? new[] { weapon } : weapon.Verbs.Select(v => v.defaultProjectile);
        foreach (ThingDef? round in rounds)
        {
            if (round?.projectile == null) continue;
            if (round.projectile.extraDamages != null) foreach (ExtraDamage extra in round.projectile.extraDamages) Add(extra.def);
            foreach (DamageDef? also in CombatExtendedEffects(round)) Add(also);
        }
        return byWeapon[weapon] = new TankRound(explodes, burns);
    }

    static readonly FieldInfo? SecondaryDamage = AccessTools.Field("CombatExtended.ProjectilePropertiesCE:secondaryDamage");
    static readonly FieldInfo? SecondaryDamageDef = AccessTools.Field("CombatExtended.SecondaryDamage:def");

    /// <summary>The second effects Combat Extended gives a round, by name only (read from its source, 29 Dec 2026: a public list of public
    /// fields). None without it, or if an update moves them: the damage itself still says whether it burns.</summary>
    static IEnumerable<DamageDef?> CombatExtendedEffects(ThingDef round)
    {
        if (SecondaryDamage == null || SecondaryDamageDef == null || !SecondaryDamage.DeclaringType!.IsInstanceOfType(round.projectile)) yield break;
        if (SecondaryDamage.GetValue(round.projectile) is not IEnumerable effects) yield break;
        foreach (object? effect in effects) if (effect != null) yield return SecondaryDamageDef.GetValue(effect) as DamageDef;
    }
}

/// <summary>
/// A fuel tank that can burst (Framework 0.977.0), in place of Vehicle Framework's own <see cref="Reactor_Explosive"/> on our aircraft: the
/// same blast after the same fuse, but lit by <see cref="VehicleFuelTanks"/> when a round that burns or explodes takes enough of the tank,
/// never by a chance on every hit. Its <c>chance</c> and <c>healthPercent</c> are not read.
/// </summary>
public class Reactor_PhobosTankBurst : Reactor_Explosive
{
    /// <summary>Nothing by itself: the systems count what the hit took first.</summary>
    public override void Hit(VehiclePawn vehicle, VehicleComponent component, ref DamageInfo dinfo, VehicleComponent.Penetration penetration)
    {
    }

    /// <summary>Lights the fuse. Returns whether it is burning.</summary>
    internal bool Light(VehiclePawn vehicle, VehicleComponent component)
    {
        if (CreateExploder(vehicle, component) is not { } exploder) return false;
        vehicle.AddTimedExplosion(exploder);
        return true;
    }
}

/// <summary>
/// Another author's fuel tank keeps Vehicle Framework's own chance to blow up when it is hit, unless this vehicle carries our foam or a running
/// inerting machine (Framework 0.977.0; the owner's card gp-tank-fittings, 29 Dec 2026: fittings for any vehicle, and one patch that quiets
/// the roll only where one is fitted). It sits on the step that lights the fuse, reached only once that chance has come up, so another
/// author's figures are never touched, and nothing is asked on an ordinary hit.
/// It skips the original on purpose, as nothing else can stop a fuse being lit: the reaction has no hook of its own and belongs to the
/// design, which every vehicle of that kind shares. It stands down for a part that is no fuel tank (an engine), for any other class (a turret
/// blown off by its ammunition, ours above), and for a vehicle without the fittings.
/// </summary>
[HarmonyPatch(typeof(Reactor_Explosive), "SpawnExploder")]
public static class TankFoamHoldsPatch
{
    public static bool Prefix(Reactor_Explosive __instance, VehiclePawn vehicle, VehicleComponent component)
    {
        if (__instance.GetType() != typeof(Reactor_Explosive) || CompPhobosVehicleSystems.Of(vehicle) is not { } comp) return true;
        if (VehicleSystemsMod.Settings.showOnly || !comp.FuelTanks.Guarded(component)) return true;
        comp.FuelTanks.Held(component, comp.FuelTanks.Guard, "other");
        return false;
    }
}

/// <summary>
/// Only a holed tank leaks (Framework 0.977.0; temporary-patches.md, row 35). Vehicle Framework answers -1 for the ticks between two leaks of a
/// tank that does not leak, and its leak step then asks whether the game's tick divides by it, which it always does: so while any tank of a
/// vehicle leaks, every sound one loses a unit of fuel each tick, sixty a second. A self-sealing liner would be worth nothing beside one holed
/// tank. A postfix: no tank answers "never" as the longest wait there is. Temporary: once Vehicle Framework skips such a tank itself, this
/// changes nothing.
/// </summary>
[HarmonyPatch(typeof(CompFueledTravel), nameof(CompFueledTravel.TicksPerLeak))]
public static class LeakOnlyWhereHoledPatch
{
    public static void Postfix(ref int __result)
    {
        if (__result <= 0) __result = int.MaxValue;
    }
}
