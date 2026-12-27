using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using Verse;

namespace Phobos.Framework.Machines;

// Framework 0.625.0 (docs/development/machine-systems.md, slice 1: MS1 to MS3). The one systems model vehicles and buildings share: the host a
// machine's inputs, conditions and effects read, the running state of one system, and what an input reads it through. A vehicle's comp is a
// host today; the building comp of slice 2 will be one too. Each side keeps only what is its own.

/// <summary>
/// What a machine's inputs, conditions and effects may ask of the thing that carries it (MS3): the air around it, its quantities, its parts,
/// the player's settings for it, and where it stands. A vehicle's systems comp fills it now; a building's comp will in slice 2. Something
/// only one side has (a vehicle's engine, a building's power net) is asked of that side's own context, never added here.
/// </summary>
public interface IMachineHost
{
    /// <summary>The thing the machine is: what a message points at, where heat and gas go, what a seen-in-play note is about.</summary>
    Thing Thing { get; }

    /// <summary>The temperature around it in degrees Celsius, as read at this look.</summary>
    float Ambient { get; }

    /// <summary>Its fuel as a share of its tank, 0 to 1, or an electric vehicle's charge as a share of its drive battery; 0 without either.</summary>
    float FuelShare { get; }

    /// <summary>A quantity of any of its running systems by name.</summary>
    bool TryGetQuantity(string name, out float value);

    void AddToQuantity(string name, float amount);

    void SetQuantity(string name, float value);

    /// <summary>How sound the parts playing a role are: their average share of full health, or <paramref name="missing"/> with none.</summary>
    float PartHealthShare(string role, float missing);

    /// <summary>How well the parts playing a role do their work, 0 to 1, or <paramref name="missing"/> with none.</summary>
    float RoleEfficiency(string role, float missing);

    /// <summary>Takes health from a part playing the role: so many points, and so much of its whole health.</summary>
    void WearRole(string role, float amount, float shareOfHealth);

    /// <summary>Whether the player's setting of this name, for this kind of machine, is on.</summary>
    bool FlagOn(string setting);

    /// <summary>Whether the player chose figures only for this kind of machine: effects with consequences then stand down.</summary>
    bool FiguresOnly { get; }

    /// <summary>The longest step the integrator takes, in hours.</summary>
    double StepHours { get; }
}

/// <summary>
/// Whether a setting XML names exists for the machines that read it (a load check): each side that has settings registers its own check.
/// Only the vehicles have such settings today; an unregistered name is let pass.
/// </summary>
public static class MachineFlags
{
    static readonly List<Func<string, string, string?>> checks = new();

    /// <summary>Adds a side's check: given a setting's name and what names it, the error to give, or null when the setting is known.</summary>
    public static void Register(Func<string, string, string?> check)
    {
        if (!checks.Contains(check)) checks.Add(check);
    }

    /// <summary>The config error for a setting no side knows, or null: none named, any side knowing it, or no side registered.</summary>
    public static string? Unknown(string? name, string holder)
    {
        if (name == null || checks.Count == 0) return null;
        string? first = null;
        foreach (Func<string, string, string?> check in checks)
        {
            string? error = check(name, holder);
            if (error == null) return null;
            first ??= error;
        }
        return first;
    }
}

/// <summary>
/// One machine's running state of one system: its quantities' values and limits, which stage each is in, and the flows as sampled at the
/// last look. The values are saved by the side that carries it; the stages are worked out again on load.
/// </summary>
public class MachineSystemState
{
    public readonly PhobosMachineSystemDef Spec;
    /// <summary>The system's parameters after this machine's overrides (a vehicle's loadout).</summary>
    public readonly Dictionary<string, double> Parameters;
    public readonly double[] values;
    public readonly double[] min;
    public readonly double[] max;
    public readonly int[] stage;
    /// <summary>The flows as sampled at the last look, the ones that ran. Read by the windows; rewritten each look.</summary>
    public readonly List<FlowSample> samples = new();
    /// <summary>Whether its stages have been worked out once since it was made or loaded: only a change after that is an event (not saved).</summary>
    public bool staged;

    // Performance U2 (Framework 0.625.0): what a look reuses rather than makes afresh.
    readonly List<FlowSample> samplePool = new();
    internal readonly double[] change;
    /// <summary>Performance U1: the values at the last full look, to judge whether the machine rests (<see cref="MachineRest"/>).</summary>
    internal double[]? lastLook;

    public MachineSystemState(PhobosMachineSystemDef spec, Dictionary<string, double> parameters)
    {
        Spec = spec;
        Parameters = parameters;
        int count = spec.quantities.Count;
        values = new double[count];
        min = new double[count];
        max = new double[count];
        stage = new int[count];
        change = new double[count];
        for (int i = 0; i < count; i++)
        {
            QuantitySpec quantity = spec.quantities[i];
            min[i] = quantity.min;
            max[i] = quantity.max;
            stage[i] = -1;
        }
    }

    public StageSpec? CurrentStage(int quantity)
    {
        int index = stage[quantity];
        List<StageSpec> stages = Spec.quantities[quantity].stages;
        return index >= 0 && index < stages.Count ? stages[index] : null;
    }

    /// <summary>The <paramref name="index"/>th sample of this look, kept from earlier looks where there is one (every field is set again).</summary>
    internal FlowSample Sample(int index)
    {
        while (samplePool.Count <= index) samplePool.Add(new FlowSample());
        return samplePool[index];
    }
}

/// <summary>
/// What an input, condition or effect reads: the machine's host, the system being run and the stage being entered. A side's own context
/// (a vehicle's <c>SystemContext</c>) adds what only it has.
/// </summary>
public class MachineContext
{
    public readonly IMachineHost Host;
    public readonly MachineSystemState Machine;
    /// <summary>A stable name for the stage being entered or applied, for message cooldowns.</summary>
    public string StageKey = "";
    /// <summary>While a stage is being entered, whether the quantity came down into it (Framework 0.383.1, <c>StageRule.EnteredFalling</c>);
    /// true at every other time, so <c>When_Falling</c> holds anywhere but a stage entered on the way up.</summary>
    public bool StageFalling = true;

    public MachineContext(IMachineHost host, MachineSystemState machine)
    {
        Host = host;
        Machine = machine;
    }

    /// <summary>A parameter after this machine's overrides; a side may fold in more (a vehicle's tuning, fittings and tunes).</summary>
    public virtual float Parameter(string name) => Machine.Parameters.TryGetValue(name, out double value) ? (float)value : 0f;
}
