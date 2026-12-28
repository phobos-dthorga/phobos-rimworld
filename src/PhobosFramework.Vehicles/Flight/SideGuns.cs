using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Marks a turret as a side-firing gun (Framework 0.329.0; the owner's card of 26 Nov 2026 for the C-27J's MC-27J gun kit: "Circle left, gun
/// on the centre"). An aircraft with one fitted circles toward the gun's side, as a real gunship flies its pylon turn, so the gun faces the
/// circle's centre and fires on what is inside it; its arc is the turret's own (Vehicle Framework's angleRestricted). Another author may put
/// it on a turret of theirs in XML.
/// </summary>
public class PhobosSideGunExtension : DefModExtension
{
    /// <summary>The gun fires out of the left side (the default; the MC-27J's left jump door), else the right.</summary>
    public bool left = true;
}

/// <summary>Which way an aircraft's fitted side gun makes it circle, whether it aims by itself, and why it is silent.</summary>
public static class SideGuns
{
    /// <summary>
    /// Whether the aircraft must circle clockwise (seen from above: turning right) for its side gun to face the centre: false for a gun on the
    /// left, true for one on the right; null with no side gun fitted, when the player's own choice stands. A list of one to three turrets,
    /// read when it circles.
    /// </summary>
    public static bool? CirclesClockwise(VehiclePawn vehicle) =>
        Of(vehicle)?.def.GetModExtension<PhobosSideGunExtension>() is { } side ? !side.left : null;

    /// <summary>The aircraft's side gun, or null with none fitted.</summary>
    public static VehicleTurret? Of(VehiclePawn vehicle)
    {
        if (vehicle.CompVehicleTurrets?.Turrets is not { Count: > 0 } turrets) return null;
        foreach (VehicleTurret turret in turrets)
        {
            if (turret.def?.HasModExtension<PhobosSideGunExtension>() == true) return turret;
        }
        return null;
    }

    /// <summary>
    /// Switches the side gun's automatic aim on the first time its aircraft is told to circle (Framework 0.966.0; the owner's report of 29 Dec
    /// 2026): one fitted before its kit switched it on had it off, and Vehicle Framework then never looks for a target. Once for each
    /// aircraft, so the player's later choice stands. Returns whether it is settled for good, for the aircraft to remember.
    /// </summary>
    public static bool AimOnce(VehiclePawn vehicle)
    {
        if (Of(vehicle) is not { } gun) return false;
        if (gun.AutoTarget) return true;
        gun.AutoTarget = true;
        if (!gun.AutoTarget) return false;
        if (vehicle.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosFlight_MsgSideGunAims".Translate(vehicle.LabelShort.Named("VEHICLE"), Label(gun).Named("GUN")), vehicle,
                MessageTypeDefOf.NeutralEvent, historical: false);
        }
        Seen.Note("aircraft.side-gun-aims", vehicle, gun.key);
        return true;
    }

    static string Label(VehicleTurret gun) => gun.gizmoLabel.NullOrEmpty() ? gun.def.label : gun.gizmoLabel;

    /// <summary>What the side gun of a circling aircraft is doing, or what keeps it silent; null with none fitted. For the inspect pane.</summary>
    public static string? Inspect(VehiclePawn vehicle)
    {
        if (Of(vehicle) is not { } gun) return null;
        NamedArgument name = Label(gun).CapitalizeFirst().Named("GUN");
        if (gun.TurretDisabled) return "PhobosFlight_SideGunOut".Translate(name, (gun.IsDisabled(out string reason) ? reason : "").Named("REASON")).Resolve();
        if (!gun.HasAmmo) return "PhobosFlight_SideGunEmpty".Translate(name).Resolve();
        if (gun.targetInfo.IsValid) return "PhobosFlight_SideGunFiring".Translate(name).Resolve();
        return (gun.AutoTarget ? "PhobosFlight_SideGunLooking".Translate(name) : "PhobosFlight_SideGunByHand".Translate(name)).Resolve();
    }
}
