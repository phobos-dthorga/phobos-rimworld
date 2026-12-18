using Phobos.Framework.Machines;

// Framework 0.784.0 (docs/development/vehicle-working-machines.md, "One body, two kinds of machine", and "A few generations ahead"): what turns a
// machine's working gear, asked as one input of a system's Def rather than a branch in it, so the same hydraulics serve a vehicle (its engine) and a
// building (its power); and the one question every job asks of a machine, how much of its power to work it has, which hydraulics answer today and
// electric rams could answer later.
namespace Phobos.VehicleSystems;

/// <summary>What drives a machine's working gear, for a system that runs on it (Framework 0.784.0). A host without it reads as stopped.</summary>
public interface IMachineDrive
{
    /// <summary>Whether its drive runs now: a vehicle's engine, or a building switched on with its power and not stopped.</summary>
    bool DriveRunning { get; }

    /// <summary>How hard its working gear worked over the last look, 0 to 1: a vehicle's set-up work (a mast, a boom, a tipping body), the share
    /// of the time a building was worked at. Not its drive alone: an engine idling with nothing to lift works nothing.</summary>
    float WorkShare { get; }

    /// <summary>How many hydraulic jobs its working gear runs at once, sharing the pump's flow (Framework 0.785.0, card wm-flow-sharing): a vehicle's
    /// mast, boom, body or grab each count while they work. One by default, as a building's single job is.</summary>
    int JobsAtOnce => 1;

    /// <summary>How dusty the ground its working gear worked over the last look is, against soil at 1 (Framework 0.787.0; the owner's card
    /// wm-ground-wear, "Read the ground with the Fossor"): a digger in stone reads its ground kind's dust. 1 for a machine whose work reads no
    /// ground (a building, a tipping body), so its oil dirties as before.</summary>
    float GroundDust => 1f;
}

/// <summary>How dusty the ground the machine works is, against soil at 1 (<see cref="IMachineDrive.GroundDust"/>): an input of the hydraulics'
/// dirt (Framework 0.787.0).</summary>
public class Input_GroundDust : MachineInput
{
    protected override float Raw(MachineContext context) => context.Host is IMachineDrive drive ? drive.GroundDust : 1f;
}

/// <summary>Whether the machine's drive runs: <c>running</c> if so, else <c>off</c> (1 and 0 by default). A vehicle's engine, a building's power.</summary>
public class Input_Drive : MachineInput
{
    public float running = 1f;
    public float off;
    protected override float Raw(MachineContext context) => context.Host is IMachineDrive { DriveRunning: true } ? running : off;
}

/// <summary>How hard the machine's working gear worked over the last look, 0 to 1 (<see cref="IMachineDrive.WorkShare"/>).</summary>
public class Input_Work : MachineInput
{
    protected override float Raw(MachineContext context) => context.Host is IMachineDrive drive ? drive.WorkShare : 0f;
}

/// <summary>
/// How much of its power to work a machine has, 0 to 1 (Framework 0.784.0): the one question a job asks of the machine doing it, in place of
/// reading its hydraulic supply. A system answers it by carrying a reading named <see cref="Quantity"/> (the hydraulics body does: its fluid,
/// its oil's heat and its filter); a machine with none works at full power.
/// </summary>
public static class MachineWorkPower
{
    /// <summary>The reading a system gives its answer in.</summary>
    public const string Quantity = "powerToWork";

    /// <summary>The machine's power to work, or 1 for a machine whose systems do not say.</summary>
    public static float Of(IMachineHost? host) => host != null && host.TryGetQuantity(Quantity, out float share) ? share : 1f;

    /// <summary>What one of its jobs gets of that power while it runs as many jobs at once as it says (Framework 0.785.0; the owner's card
    /// wm-flow-sharing of 18 Dec 2026): two jobs at once each go at half, one at a time at full (<see cref="Phobos.Framework.Rules.HydraulicsRule.FlowShare"/>).
    /// A job's pace reads this; a refusal to work at all still reads <see cref="Of"/>.</summary>
    public static float Each(IMachineHost? host) =>
        Of(host) * (float)Phobos.Framework.Rules.HydraulicsRule.FlowShare(host is IMachineDrive drive ? drive.JobsAtOnce : 1);
}

/// <summary>
/// The player's "How hard hydraulics run" step as a factor: 0.5 gentler, 1 as built, 2 harsher (Framework 0.785.0; the owner's card
/// wm-hydraulic-figures of 18 Dec 2026; <see cref="Phobos.Framework.Rules.HydraulicsRule.Pace"/>). An input of the hydraulics body's working heat,
/// dirt and hose ageing, so a vehicle and a building follow it alike, without a branch in the body.
/// </summary>
public class Input_HydraulicPace : MachineInput
{
    protected override float Raw(MachineContext context) =>
        (float)Phobos.Framework.Rules.HydraulicsRule.Pace(Phobos.Framework.FrameworkMod.Settings.hydraulicFigures);
}
