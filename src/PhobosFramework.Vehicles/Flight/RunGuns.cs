using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A gun that is not the crew's to aim because of attack runs (Framework 0.879.0, slice ar-s5): Vehicle Framework's own way to say a turret
/// may not work now, and why. It greys the turret's button with the reason and stops it seeking, taking and firing at targets; the run, which
/// fires the gun itself, looks past it (<see cref="RunGuns.IsDisabled"/>).
/// </summary>
public abstract class PhobosRunRestriction : TurretRestrictions
{
    public override bool Disabled => true;
}

/// <summary>A gun that turns, held ahead while the run it fires is flown. Never saved: the run holds it again after a load.</summary>
public sealed class TurretRestrictions_PhobosHeldForRun : PhobosRunRestriction
{
    public override string DisableReason => "PhobosAttackRun_GunHeld".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
}

/// <summary>A gun fixed to point ahead, which fires on attack runs and in no other way: named as <c>restrictionType</c> on its turret Def.</summary>
public sealed class TurretRestrictions_PhobosRunsOnly : PhobosRunRestriction
{
    public override string DisableReason => "PhobosAttackRun_GunFixed".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
}

/// <summary>
/// The guns of an attack run (AR42; docs/development/aircraft-attack-runs.md): holding one that turns so that it points ahead of her, and
/// giving it back. A fixed gun points ahead by itself.
/// </summary>
public static class RunGuns
{
    /// <summary>
    /// One tick of holding a gun ahead: its target is dropped, it takes none and fires at none, and it swings toward her heading at its own
    /// rate, slowed as any swing of it is by a damaged mount, a hurt gunner or a drive without power. The swing is ours, not Vehicle
    /// Framework's: that one turns a gun only toward a target, and lets go of the angle asked for whenever the gun is drawn.
    /// </summary>
    public static void Hold(VehicleTurret turret, float heading)
    {
        // Another author's own restriction on the gun is left in place; the target is dropped all the same.
        if (turret.restrictions == null) turret.SetTurretRestriction(typeof(TurretRestrictions_PhobosHeldForRun));
        if (turret.targetInfo.IsValid) turret.SetTarget(LocalTargetInfo.Invalid);
        if (!turret.IsTargetable || turret.ComponentDisabled) return;
        TurretPace.Pace pace = TurretPace.For(turret);
        if (pace.stoppedNoPower) return;
        float next = Mathf.MoveTowardsAngle(turret.TurretRotation, heading, turret.def.rotationSpeed * pace.traverse);
        turret.TurretRotation = next;
        turret.TurretRotationTargeted = next;
    }

    /// <summary>Gives a gun back to its crew, and to its own aim where that was on.</summary>
    public static void Release(VehicleTurret turret)
    {
        if (turret.restrictions is not TurretRestrictions_PhobosHeldForRun) return;
        turret.RemoveTurretRestriction();
        if (Seen.Wants("aircraft.attack-run-gun-back", turret.vehicle, turret.key))
        {
            Seen.Note("aircraft.attack-run-gun-back", turret.vehicle, variant: turret.key,
                values: new List<KeyValuePair<string, double>> { new("stillHeld", turret.restrictions is PhobosRunRestriction ? 1 : 0) });
        }
    }

    /// <summary>Whether a gun points far enough ahead to fire down her line. One that does not turn always does.</summary>
    public static bool PointsAhead(VehicleTurret turret, float heading, double maxDegreesOff) =>
        !turret.IsTargetable || AttackRunRule.GunAhead(turret.TurretRotation, heading, maxDegreesOff);

    /// <summary>Whether a gun cannot fire on a run, and why: as Vehicle Framework answers, but looking past a restriction of the runs' own.</summary>
    public static bool IsDisabled(VehicleTurret turret, out string? reason)
    {
        reason = null;
        if (TurretPace.For(turret).stoppedNoPower)
        {
            reason = "PhobosAttackRun_GunNoPower".Translate().Resolve();
            return true;
        }
        if (turret.restrictions is not PhobosRunRestriction) return turret.IsDisabled(out reason);
        if (turret.ComponentDisabled)
        {
            // The part it hangs on, where it is the gun's own; Vehicle Framework's words.
            if (turret.component is { MeetsRequirements: false } part) reason = "VF_TurretComponentDisabled".Translate(part.Label).Resolve();
            return true;
        }
        return !turret.DeploymentSatisfied;
    }
}
