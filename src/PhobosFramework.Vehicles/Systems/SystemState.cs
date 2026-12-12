using System.Collections.Generic;
using Phobos.Framework.Machines;
using Vehicles;

namespace Phobos.VehicleSystems;

/// <summary>A system as one vehicle design runs it: the Def and its parameters after the loadout's overrides.</summary>
public sealed class ResolvedSystem
{
    public readonly PhobosVehicleSystemDef def;
    public readonly Dictionary<string, double> parameters;

    public ResolvedSystem(PhobosVehicleSystemDef def, Dictionary<string, double> parameters)
    {
        this.def = def;
        this.parameters = parameters;
    }
}

/// <summary>One vehicle's running state of one system. The values are saved; the stages are worked out again on load. Since Framework 0.625.0
/// a kind of the core's <see cref="MachineSystemState"/>, which holds the values, limits, stages and samples (the one systems model).</summary>
public sealed class SystemState : MachineSystemState
{
    public readonly ResolvedSystem system;

    public SystemState(ResolvedSystem system) : base(system.def, system.parameters) => this.system = system;

    // Performance U2 (Framework 0.625.0): the contexts a look reuses. The reading one is never given a stage key; the staging one is the
    // per-look stage path's alone (EvaluateStages), and a stage path that runs while it is in use makes its own.
    internal SystemContext? reading;
    internal SystemContext? staging;
    internal bool stagingInUse;
    /// <summary>Performance U1: the values at the last full look, to judge whether the vehicle rests.</summary>
    internal double[]? lastLook;

    public PhobosVehicleSystemDef Def => system.def;
}

/// <summary>What a vehicle's input, condition or effect may read: the vehicle's comp, the system being run and the stage being entered. Since
/// Framework 0.625.0 a kind of the core's <see cref="MachineContext"/>, whose host the comp is; the stage key and direction live there.</summary>
public sealed class SystemContext : MachineContext
{
    public readonly CompPhobosVehicleSystems Comp;
    public readonly SystemState State;

    public SystemContext(CompPhobosVehicleSystems comp, SystemState state) : base(comp, state)
    {
        Comp = comp;
        State = state;
    }

    public VehiclePawn Vehicle => Comp.Vehicle;

    /// <summary>A parameter after the loadout's overrides, the player's tuning in Vehicle Framework's window, and the vehicle's fittings and tunes.</summary>
    public override float Parameter(string name)
    {
        if (!State.system.parameters.TryGetValue(name, out double value)) return 0f;
        float tuned = (float)Tuning.Value(Vehicle?.VehicleDef, State.Def.defName, name, value) * Comp.Fittings.ParameterFactor(State.Def.defName, name);
        // A kit's capability (aircraft service-life upgrades): the figure is at least the fitting's while it is fitted.
        float kit = Comp.Fittings.ParameterFloor(State.Def.defName, name);
        if (kit > tuned) tuned = kit;
        return Comp.ParameterFloors != null && Comp.ParameterFloors.TryGetValue(name, out float floor) && floor > tuned ? floor : tuned;
    }
}
