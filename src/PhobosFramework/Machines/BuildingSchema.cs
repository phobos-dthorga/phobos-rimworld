using RimWorld;
using Verse;

// Framework 0.629.0 (docs/development/machine-systems.md, MS5 and MS6): what a building's machine reads and does that a vehicle's has no
// use for. Each reads the building through its BuildingContext, and stands down (reads 0, holds false, does nothing) on any other host.
namespace Phobos.Framework.Machines;

/// <summary>The share of the time since the last look it was worked at, 0 to 1: a chipper's blades dull only while wood goes through.</summary>
public class Input_Worked : MachineInput
{
    protected override float Raw(MachineContext context) => context is BuildingContext building ? building.Comp.WorkedShare : 0f;
}

/// <summary>1 while its power is on, else 0.</summary>
public class Input_PowerOn : MachineInput
{
    protected override float Raw(MachineContext context) => context is BuildingContext { Comp.PowerOn: true } ? 1f : 0f;
}

/// <summary>
/// The power its power comp carries now, given or drawn alike, as a share of <see cref="ratedWatts"/> (Framework 0.900.0): a transformer's oil
/// warms by the load on it. 0 while its power is off. It may pass 1: what is overloaded reads so.
/// </summary>
public class Input_PowerCarried : MachineInput
{
    /// <summary>What it carries at a full load, in watts.</summary>
    public float ratedWatts = 1000f;

    protected override float Raw(MachineContext context) => context is BuildingContext building && ratedWatts > 0f ? building.Comp.WattsCarried / ratedWatts : 0f;
}

/// <summary>Its fuel as a share of its tank, 0 to 1 (0 without a tank). Since Framework 0.916.0 a vehicle's too, an electric one's being the
/// charge of its drive battery: the one input here that reads any host.</summary>
public class Input_Fuel : MachineInput
{
    protected override float Raw(MachineContext context) => context.Host.FuelShare;
}

/// <summary>Whether it was worked at in the last look's span.</summary>
public class When_Worked : MachineCondition
{
    protected override bool HoldsRaw(MachineContext context) => context is BuildingContext { Comp.WorkingNow: true };
}

/// <summary>Whether its switch is on (always, without a switch).</summary>
public class When_SwitchedOn : MachineCondition
{
    protected override bool HoldsRaw(MachineContext context) => context is BuildingContext { Comp.SwitchedOn: true };
}

/// <summary>
/// While the stage lasts, work at the building goes at this factor of its speed: a chipper's dull blades. Through the game's own work-speed
/// stat for work tables (<see cref="StatPart_PhobosMachine"/>), so the bill's speed and its explanation agree. With figures only, it stands down.
/// </summary>
public class Effect_WorkSpeed : MachineEffect
{
    public float factor = 1f;
}

/// <summary>
/// While the stage lasts the machine stops (Framework 0.631.0, MS6): it draws nothing from its net and work at it goes at nothing, as a
/// computer shut down by its own heat. It starts again by itself when the stage ends. With figures only, it stands down.
/// </summary>
public class Effect_StopMachine : MachineEffect
{
    public override bool Severe => true;
}

/// <summary>
/// While the stage lasts, a generator gives this factor of its rated output (Framework 0.722.0, MS14): a worn engine, an engine running hot
/// in a hot room. Read by <see cref="CompPhobosMachine.OwnOutput"/>. With figures only, it stands down.
/// </summary>
public class Effect_PowerOutput : MachineEffect
{
    public float factor = 1f;
}

/// <summary>What a generator gives now as a share of its rated output, 0 to 1 (Framework 0.722.0): its engine works, and wears, only while
/// it gives power.</summary>
public class Input_Generating : MachineInput
{
    protected override float Raw(MachineContext context) => context is BuildingContext building ? building.Comp.OutputShare : 0f;
}

/// <summary>The share of its power net's supply that is used, 0 to 1, from the power-net ledger (Framework 0.722.0, MS7): a generator's
/// engine works harder, and wears and heats more, on a heavily loaded net.</summary>
public class Input_NetLoad : MachineInput
{
    protected override float Raw(MachineContext context) => context is BuildingContext building ? (float)building.Comp.NetLoad : 0f;
}

/// <summary>1 while the machine is stopped (by a stage, or switched off to save its net's batteries), else 0 (Framework 0.631.0).</summary>
public class Input_Stopped : MachineInput
{
    protected override float Raw(MachineContext context) => context is BuildingContext { Comp.Stopped: true } ? 1f : 0f;
}

/// <summary>
/// A building machine's work speed (Framework 0.629.0): added to the game's work-speed stat for work tables by XML. Acts only on a building
/// whose machine has a stage slowing it; every other work table is untouched.
/// </summary>
public class StatPart_PhobosMachine : StatPart
{
    static float Factor(StatRequest req) => req.Thing is ThingWithComps thing && thing.GetComp<CompPhobosMachine>() is { } machine ? machine.WorkSpeedFactor : 1f;

    public override void TransformValue(StatRequest req, ref float val) => val *= Factor(req);

    public override string? ExplanationPart(StatRequest req)
    {
        float factor = Factor(req);
        return factor == 1f ? null : "PhobosFramework_MachineWorkSpeed".Translate() + ": x" + factor.ToStringPercent();
    }
}
