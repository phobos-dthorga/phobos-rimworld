using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using RimWorld;
using Verse;

namespace Phobos.Framework.Machines;

// Framework 0.903.0 (docs/development/machine-systems.md, MS21; slice ms-s11): work with a beginning and an end. A step is a stage of one reading, so the Machine
// tab, the log, the graphs and the stages' effects show and do it as they do any stage; the reading is saved as any is.

/// <summary>What a step cannot go on without, and the words said while it waits.</summary>
public class StepNeed
{
    public MachineCondition? when;
    /// <summary>What the machine waits for while it does not hold: "it waits for water".</summary>
    [MustTranslate] public string waits = "";
}

/// <summary>One step of stepped work: a stage of the step reading. The first runs from 1 to 2, the second from 2 to 3, and so on.</summary>
public class StepSpec : StageSpec
{
    /// <summary>What conditions and code call it: "heat". Kept once a mod uses it.</summary>
    public string name = "";
    /// <summary>The least time it takes, in hours; with none it ends as soon as <see cref="until"/> holds.</summary>
    public float hours;
    /// <summary>What ends it once its time is done; none: its time alone.</summary>
    public MachineCondition? until;
    /// <summary>What it cannot go on without. While one does not hold, the step stands still, and the machine says that one thing.</summary>
    public List<StepNeed> needs = new();

    /// <summary>The first thing it waits for now, or null when it can go on.</summary>
    public StepNeed? Waiting(MachineContext context)
    {
        for (int i = 0; i < needs.Count; i++)
        {
            if (needs[i].when is { } when && !when.Holds(context)) return needs[i];
        }
        return null;
    }
}

/// <summary>
/// A system that works through steps in a set order (MS21): name it as the system's <c>workerClass</c>, and give one reading whose stages are all
/// <see cref="StepSpec"/>. Somebody starts the run (<see cref="Start"/>, by a job or a button of the mod's own); the steps then follow while their conditions hold.
/// A flow runs in some steps only through <see cref="When_Step"/>: dirt that builds as it works, and is drained by a cleaning step.
/// </summary>
public class SteppedWorker : MachineSystemWorker
{
    /// <summary>Which of a system's readings is its steps, or -1.</summary>
    public static int StepReading(PhobosMachineSystemDef spec)
    {
        for (int i = 0; i < spec.quantities.Count; i++)
        {
            if (spec.quantities[i].stages.Count > 0 && spec.quantities[i].stages[0] is StepSpec) return i;
        }
        return -1;
    }

    /// <summary>The step a system is in now, or null while nothing runs.</summary>
    public static StepSpec? StepNow(MachineContext context)
    {
        int reading = StepReading(context.Machine.Spec);
        if (reading < 0) return null;
        List<StageSpec> steps = context.Machine.Spec.quantities[reading].stages;
        int step = StepRule.StepOf(context.Machine.values[reading], steps.Count);
        return step > 0 ? steps[step - 1] as StepSpec : null;
    }

    /// <summary>Whether a run is under way.</summary>
    public static bool Running(MachineContext context) => StepNow(context) != null;

    /// <summary>Begins a run at its first step. False when one is under way.</summary>
    public static bool Start(MachineContext context)
    {
        int reading = StepReading(context.Machine.Spec);
        if (reading < 0 || Running(context)) return false;
        context.Host.SetQuantity(context.Machine.Spec.quantities[reading].name, 1);
        return true;
    }

    /// <summary>Ends a run where it stands. What it had made or dirtied stays as it is.</summary>
    public static void Abandon(MachineContext context)
    {
        int reading = StepReading(context.Machine.Spec);
        if (reading >= 0) context.Host.SetQuantity(context.Machine.Spec.quantities[reading].name, 0);
    }

    /// <summary>The flows, then the step, a quarter of an hour at a time at the most: a run far away is caught up step by step.</summary>
    public override void Advance(MachineContext context, double hours)
    {
        int reading = StepReading(context.Machine.Spec);
        while (hours > 0)
        {
            if (!Running(context))
            {
                base.Advance(context, hours);
                return;
            }
            double now = System.Math.Min(hours, StepRule.LongestMove);
            base.Advance(context, now);
            hours -= now;
            if (StepNow(context) is not { } step) continue;
            double[] values = context.Machine.values;
            values[reading] = StepRule.After(values[reading], now, step.hours, step.Waiting(context) == null, step.until?.Holds(context) ?? true,
                context.Machine.Spec.quantities[reading].stages.Count);
        }
        UpdateDerived(context);
    }

    /// <summary>A machine at work never rests, nor one that waits: what it waits for may come at any look.</summary>
    public override bool Busy(MachineContext context) => Running(context);

    public override string? Line(MachineContext context) => StepNow(context)?.Waiting(context)?.waits.CapitalizeFirst();

    public override string? Words(MachineContext context, int quantity, double value)
    {
        if (quantity != StepReading(context.Machine.Spec)) return null;
        List<StageSpec> steps = context.Machine.Spec.quantities[quantity].stages;
        int step = StepRule.StepOf(value, steps.Count);
        if (step == 0) return "PhobosFramework_StepsIdle".Translate().Resolve();
        var spec = (StepSpec)steps[step - 1];
        return spec.hours > 0f
            ? "PhobosFramework_StepsAtShare".Translate(spec.label.Named("STEP"), ((float)StepRule.Share(value)).ToStringPercent().Named("SHARE")).Resolve()
            : spec.label;
    }

    public override IEnumerable<string> ConfigErrors(PhobosMachineSystemDef spec)
    {
        foreach (string error in base.ConfigErrors(spec)) yield return error;
        int reading = StepReading(spec);
        if (reading < 0)
        {
            yield return "stepped work needs a reading whose stages are steps (Class=\"Phobos.Framework.Machines.StepSpec\")";
            yield break;
        }
        QuantitySpec steps = spec.quantities[reading];
        if (steps.startsAt != QuantityStart.Empty || steps.min != 0f) yield return steps.name + ": a step reading starts Empty at a min of 0, where nothing runs";
        if (steps.max < steps.stages.Count + 1) yield return steps.name + ": max must be at least " + (steps.stages.Count + 1) + " for its " + steps.stages.Count + " steps";
        var names = new HashSet<string>();
        for (int i = 0; i < steps.stages.Count; i++)
        {
            if (steps.stages[i] is not StepSpec step) yield return steps.name + ": stage " + (i + 1) + " is not a step";
            else
            {
                if (step.from != i + 1 || step.to != i + 2) yield return steps.name + ": step " + (i + 1) + " must run from " + (i + 1) + " to " + (i + 2);
                if (step.name.NullOrEmpty() || !names.Add(step.name)) yield return steps.name + ": step " + (i + 1) + " needs a name of its own";
                if (step.hours <= 0f && step.until == null) yield return steps.name + ": step " + step.name + " needs hours, or until, or both";
                foreach (StepNeed need in step.needs)
                {
                    if (need.when == null || need.waits.NullOrEmpty()) yield return steps.name + ": a need of step " + step.name + " wants both when and waits";
                }
            }
        }
        foreach (FlowSpec flow in spec.flows)
        {
            if (flow.quantity == steps.name) yield return "flow " + flow.name + " moves the step reading, which moves itself";
            if (flow.when is When_Step inStep)
            {
                foreach (string name in inStep.steps)
                {
                    if (!names.Contains(name)) yield return "flow " + flow.name + " names a step this system has not got: " + name;
                }
            }
        }
    }
}

/// <summary>Whether its own system is in one of these steps, and going on: a step that waits for something moves nothing, unless <see cref="evenWaiting"/>.</summary>
public class When_Step : MachineCondition
{
    public List<string> steps = new();
    public bool evenWaiting;

    protected override bool HoldsRaw(MachineContext context) =>
        SteppedWorker.StepNow(context) is { } step && steps.Contains(step.name) && (evenWaiting || step.Waiting(context) == null);
}
