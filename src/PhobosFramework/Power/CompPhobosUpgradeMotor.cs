using System.Collections.Generic;
using Phobos.Framework.Buildings;
using Phobos.Framework.Upgrades;
using RimWorld;
using Verse;

namespace Phobos.Framework.Power;

/// <summary>A motor that an upgrade fits to a hand-worked table (Framework 0.619.0; the pulp vat's, docs/development/colony-gazette.md, GZ23).</summary>
public class CompProperties_PhobosUpgradeMotor : CompProperties
{
    /// <summary>The ability the motor upgrade grants (<see cref="PhobosBuildingUpgradeDef.grants"/>).</summary>
    public string grant = "";

    public CompProperties_PhobosUpgradeMotor() => compClass = typeof(CompPhobosUpgradeMotor);
}

/// <summary>
/// A hand-worked table that a motor upgrade drives (Framework 0.619.0; the owner's card of 12 Dec 2026, "Hand crank, motor upgrade"). The table carries the
/// game's power comp (<see cref="CompPhobosMotorPower"/>) and the game's unpowered work speed (<c>unpoweredWorkTableWorkSpeedFactor</c>): without power it is
/// worked by hand at that speed, with power at its full speed. This comp is the game's "wants power" switch: it wants power only while the motor is fitted
/// (and switched on), so the power net never switches on a table with no motor, and it draws nothing. Put it after the power comp.
/// </summary>
public class CompPhobosUpgradeMotor : CompAutoPowered, IPhobosWorkUse
{
    CompPhobosBuildingUpgrades? upgrades;
    bool fitted;

    CompProperties_PhobosUpgradeMotor Props => (CompProperties_PhobosUpgradeMotor)props;

    /// <summary>Whether the motor upgrade is fitted.</summary>
    public bool Fitted => fitted;

    /// <summary>Whether the motor drives it now.</summary>
    public bool Driving => fitted && compPowerCached is { PowerOn: true };

    public override bool WantsToBeOn => fitted && (Flickable == null || Flickable.SwitchIsOn);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        compPowerCached = parent.GetComp<CompPowerTrader>();
        upgrades = parent.GetComp<CompPhobosBuildingUpgrades>();
        Sync();
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal) Sync();
    }

    /// <summary>Reads whether the motor is fitted; one taken off switches the power off, so the table goes back to the hand crank.</summary>
    void Sync()
    {
        fitted = upgrades?.Grants(Props.grant) == true;
        if (!fitted && compPowerCached is { PowerOn: true }) parent.BroadcastCompSignal(AutoPoweredWantsOffSignal);
    }

    public void WorkUsed()
    {
        string variant = Driving ? "motor" : "hand";
        if (!Seen.Wants("framework.upgrade-motor", parent, variant)) return;
        // Test row 2310: the table's work speed as the game gives it now, beside what the crank alone gives.
        double speed = parent.GetStatValue(StatDefOf.WorkTableWorkSpeedFactor);
        double crank = parent.def.GetStatValueAbstract(StatDefOf.WorkTableWorkSpeedFactor) * (parent.def.building?.unpoweredWorkTableWorkSpeedFactor ?? 0f);
        Seen.Note("framework.upgrade-motor", parent, null, variant, new[]
        {
            new KeyValuePair<string, double>("speed", speed), new KeyValuePair<string, double>("crank", crank),
            new KeyValuePair<string, double>("timesCrank", crank > 0 ? speed / crank : 0),
        });
    }

    public override string CompInspectStringExtra() =>
        (!fitted ? "PhobosFramework_MotorNone" : Driving ? "PhobosFramework_MotorDriving" : "PhobosFramework_MotorNoPower").Translate().Resolve();
}

/// <summary>The power comp of a table a motor upgrade drives (Framework 0.619.0): it shows the wires' figures only while the motor is fitted.</summary>
public class CompPhobosMotorPower : CompPowerTrader
{
    public override string CompInspectStringExtra() =>
        parent.GetComp<CompPhobosUpgradeMotor>() is { Fitted: true } ? base.CompInspectStringExtra() : "";
}
