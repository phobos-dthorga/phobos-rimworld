using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Ammunition in a burning vehicle's cargo cooking off (cross-links round three, G13; Framework 0.113.0; owner, 13 Nov 2026: on by default,
/// only where Combat Extended's ammunition system is on, else off and the load line says why). Combat Extended already cooks off ammunition
/// lying in a fire on the ground (AmmoThing), but not ammunition stowed in a vehicle, which no fire reaches; this closes that gap with the
/// same ammunition CE marks as able to cook off or detonate. Each blast uses a share of that ammunition and is a game explosion sized by the
/// mass it uses (CookOffRule, figures in the rules Def). Runs on the rare tick for any faction's vehicle, our full tier and the lite tier
/// alike, and only while the vehicle burns; read nothing otherwise. The rule decides; this applies it.
/// </summary>
public static class CookOff
{
    static readonly float RareTickHours = GenTicks.TickRareInterval / (float)ElapsedRule.TicksPerHour;

    /// <summary>Whether cook-off can happen at all now: the player's setting and Combat Extended's ammunition system.</summary>
    public static bool AmmoSystemOn => CombatExtendedAmmo.SystemOn;

    static bool Enabled => VehicleSystemsMod.Settings.ammoCookOff && !VehicleSystemsMod.Settings.showOnly && CombatExtendedAmmo.SystemOn;

    /// <summary>Whether a fire may set off a very large bomb aboard (Framework 0.963.0; RB29): the player's setting alone, as such a bomb needs no ammunition system.</summary>
    public static bool FireMayBurst => VehicleSystemsMod.Settings.ammoCookOff && !VehicleSystemsMod.Settings.showOnly;

    /// <summary>Whether ammunition may go up at all now; the turret-blown-off reaction follows it (Framework 0.116.0, T8).</summary>
    public static bool Allowed => Enabled;

    /// <summary>The kilograms of ammunition aboard that can cook off.</summary>
    public static float AmmoKilograms(VehiclePawn vehicle)
    {
        // Framework 0.929.0 (JW16): what hangs from her stations burns as what lies in her hold does.
        float kilograms = vehicle.GetComp<CompPhobosStores>()?.BurstingKilograms ?? 0f;
        kilograms += RackKilograms(vehicle);
        ThingOwner? cargo = vehicle.inventory?.innerContainer;
        if (cargo == null) return kilograms;
        foreach (Thing thing in cargo)
        {
            if (CombatExtendedAmmo.CooksOff(thing.def)) kilograms += thing.GetStatValue(StatDefOf.Mass) * thing.stackCount;
        }
        return kilograms;
    }

    /// <summary>A gun whose rounds stand in racks inside the vehicle, holding some that can cook off (Framework 0.1008.0, GS12).</summary>
    static bool Racked(VehicleTurret gun) => gun is { shellCount: > 0, loadedAmmo: not null } && gun.def.GetModExtension<PhobosSideGunExtension>()?.roundsInRacks == true
        && CombatExtendedAmmo.CooksOff(gun.loadedAmmo);

    static float RoundKilograms(VehicleTurret gun) => gun.loadedAmmo.BaseMass * gun.def.chargePerAmmoCount;

    static float RackKilograms(VehiclePawn vehicle)
    {
        float kilograms = 0f;
        if (vehicle.CompVehicleTurrets?.Turrets is not { } turrets) return kilograms;
        foreach (VehicleTurret gun in turrets)
        {
            if (Racked(gun)) kilograms += gun.shellCount * RoundKilograms(gun);
        }
        return kilograms;
    }

    /// <summary>Takes that much out of her guns' racks, whole rounds, the first gun's before the next's. Returns what is still owed.</summary>
    static double ConsumeRacks(VehiclePawn vehicle, double kilograms)
    {
        if (vehicle.CompVehicleTurrets?.Turrets is not { } turrets) return kilograms;
        foreach (VehicleTurret gun in turrets)
        {
            if (kilograms <= 0) break;
            if (!Racked(gun)) continue;
            float each = Mathf.Max(0.001f, RoundKilograms(gun));
            int before = gun.shellCount, count = Mathf.Clamp(Mathf.CeilToInt((float)(kilograms / each)), 1, before);
            gun.SetMagazineCount(before - count);
            kilograms -= count * each;
            if (Seen.Wants("vehicles.rack-cook-off", vehicle, gun.key))
            {
                Seen.Note("vehicles.rack-cook-off", vehicle, gun.key, gun.key,
                    new[] { new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", gun.shellCount) });
            }
        }
        return kilograms;
    }

    /// <summary>Called on the vehicle's rare tick.</summary>
    public static void RareTick(CompPhobosVehicleSystems comp)
    {
        VehiclePawn vehicle = comp.Vehicle;
        if (vehicle == null || !vehicle.Spawned) return;
        float fire = comp.FireShare;
        vehicle.GetComp<CompPhobosStores>()?.FireLook(fire > 0f);
        if (fire <= 0f || !Enabled || !vehicle.Spawned) return;
        float kilograms = AmmoKilograms(vehicle);
        PhobosVehicleRulesDef rules = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();
        double mtb = CookOffRule.MeanHoursBetween(fire, kilograms, rules.cookOffMtbHours);
        if (double.IsInfinity(mtb) || !Rand.Chance((float)WearRule.ChanceIn(RareTickHours, mtb))) return;
        Blast(comp, kilograms, rules);
    }

    static void Blast(CompPhobosVehicleSystems comp, float aboardKg, PhobosVehicleRulesDef rules)
    {
        VehiclePawn vehicle = comp.Vehicle;
        double used = CookOffRule.KilogramsPerBlast(aboardKg, rules.cookOffShare, rules.cookOffLeastKg);
        Consume(vehicle, used);
        (float radius, int damage) = Size(used, rules);
        // Seen in play (Framework 0.293.0, row 111): ammunition aboard cooked off in the fire.
        if (Seen.Wants("vehicles.cook-off", vehicle))
            Seen.Note("vehicles.cook-off", vehicle, null, null, new[]
            {
                new System.Collections.Generic.KeyValuePair<string, double>("aboardKg", aboardKg), new System.Collections.Generic.KeyValuePair<string, double>("usedKg", used),
            });
        if (VehicleSystemsMod.StagesLog.DebugEnabled)
        {
            VehicleSystemsMod.StagesLog.Debug(vehicle.LabelShort + " (" + vehicle.ThingID + ") cook-off: " + aboardKg.ToString("0.#") + " kg aboard, " + used.ToString("0.#")
                + " kg used, radius " + radius.ToString("0.#") + ", damage " + damage + ", fire " + comp.FireShare.ToStringPercent());
        }
        if (vehicle.Faction == Faction.OfPlayer && comp.MayNotify(NoticeKey, rules.messageCooldownHours))
        {
            Messages.Message("PhobosVehicleSystems_MsgCookOff".Translate(vehicle.LabelShort.Named("VEHICLE")), vehicle, MessageTypeDefOf.ThreatSmall);
        }
        Explode(vehicle, radius, damage);
        // A tank's ammunition rack may go up with it, and the turret with that (Framework 0.116.0, T8).
        if (vehicle.Spawned) TurretPopping.AfterCookOff(comp);
    }

    static (float Radius, int Damage) Size(double kilograms, PhobosVehicleRulesDef rules) =>
        ((float)CookOffRule.Radius(kilograms, rules.cookOffRadiusBase, rules.cookOffRadiusPerCubeRootKg, rules.cookOffRadiusMax),
            CookOffRule.Damage(kilograms, rules.cookOffDamageBase, rules.cookOffDamagePerCubeRootKg, rules.cookOffDamageMax));

    static void Explode(VehiclePawn vehicle, float radius, int damage) =>
        GenExplosion.DoExplosion(vehicle.Position, vehicle.Map, radius, DamageDefOf.Bomb, vehicle, damage,
            // The same test as every other blast of ours (Framework 0.140.1). Cook-off only runs with Combat Extended's ammunition system on,
            // so this was always true here; it now says so by asking, not by assuming.
            CombatExtendedRules.BlastPenetrationForDamage(damage, OptionalMods.IsActive(OptionalMods.CombatExtended)));

    /// <summary>One thing hanging on her goes off where she is, finished by a hit (Framework 0.929.0, JW16): sized as ammunition of that weight
    /// going up in a fire is. The caller has taken it off, and asked <see cref="Allowed"/>.</summary>
    public static void Burst(VehiclePawn vehicle, double kilograms)
    {
        if (!vehicle.Spawned) return;
        (float radius, int damage) = Size(kilograms, PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>());
        Explode(vehicle, radius, damage);
    }

    const string NoticeKey = "PhobosCookOff";

    /// <summary>Takes <paramref name="kilograms"/> of cook-off-prone ammunition out of the cargo, stack by stack in random order, whole rounds only.</summary>
    static void Consume(VehiclePawn vehicle, double kilograms)
    {
        double left = kilograms;
        ThingOwner? cargo = vehicle.inventory?.innerContainer;
        List<Thing> stacks = cargo == null ? new List<Thing>() : cargo.Where(t => CombatExtendedAmmo.CooksOff(t.def)).InRandomOrder().ToList();
        foreach (Thing stack in stacks)
        {
            if (left <= 0) break;
            float each = Mathf.Max(0.001f, stack.GetStatValue(StatDefOf.Mass));
            int count = Mathf.Clamp(Mathf.CeilToInt((float)(left / each)), 1, stack.stackCount);
            left -= count * each;
            if (count >= stack.stackCount) stack.Destroy();
            else stack.SplitOff(count).Destroy();
        }
        // Then what stands in her guns' racks, and last what hangs outside the hold.
        left = ConsumeRacks(vehicle, left);
        if (left > 0) vehicle.GetComp<CompPhobosStores>()?.Consume(left);
    }
}
