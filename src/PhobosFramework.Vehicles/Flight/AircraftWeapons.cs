using System.Collections.Generic;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Marks a turret Def as no weapon when an aircraft looks whether it has run dry (Framework 0.891.0; docs/development/aircraft-orders.md, AO3): a
/// smoke discharger or a flare launcher does not keep it in the fight, and emptying it does not send it home. Our smoke dischargers' own marker is one.
/// </summary>
public class PhobosNotAWeaponExtension : DefModExtension
{
}

/// <summary>What an aircraft still has to fire. Read from the game's own turrets and hold; nothing is kept.</summary>
public static class AircraftWeapons
{
    /// <summary>Whether a turret counts as a weapon that can run dry: it takes ammunition, and its Def is not marked as none.</summary>
    static bool Counts(VehicleTurretDef def) => def.ammunition != null && !def.HasModExtension<PhobosNotAWeaponExtension>();

    /// <summary>Whether it carries any weapon that can run dry.</summary>
    public static bool Armed(CompPhobosFlight flight)
    {
        // Framework 0.929.0 (JW15): one meant to carry bombs or missiles is armed, and dry once the last has left.
        if (flight.PracticeGunFitted || flight.Stores is { MeantArmed: true }) return true;
        IReadOnlyList<VehicleTurret>? turrets = flight.Vehicle.CompVehicleTurrets?.Turrets;
        if (turrets == null) return false;
        for (int i = 0; i < turrets.Count; i++)
        {
            if (Counts(turrets[i].def)) return true;
        }
        return false;
    }

    /// <summary>Whether any weapon of it still has rounds: in the gun, or in the hold for its crew to load.</summary>
    public static bool AnyRounds(CompPhobosFlight flight)
    {
        if (flight.PracticeRounds > 0 || flight.Stores is { ArmedNow: true }) return true;
        VehiclePawn vehicle = flight.Vehicle;
        IReadOnlyList<VehicleTurret>? turrets = vehicle.CompVehicleTurrets?.Turrets;
        if (turrets == null) return false;
        for (int i = 0; i < turrets.Count; i++)
        {
            VehicleTurret turret = turrets[i];
            if (Counts(turret.def) && (turret.shellCount > 0 || InHold(vehicle, turret.def))) return true;
        }
        return false;
    }

    static bool InHold(VehiclePawn vehicle, VehicleTurretDef gun)
    {
        ThingOwner<Thing>? hold = vehicle.inventory?.innerContainer;
        if (hold == null) return false;
        for (int i = 0; i < hold.Count; i++)
        {
            if (gun.ammunition.Allows(hold[i])) return true;
        }
        return false;
    }
}
