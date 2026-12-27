using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// One kind of machine system, a vehicle's or a building's (Framework 0.625.0; docs/development/machine-systems.md, MS1 and MS2): quantities
/// moved by flows, and stages with effects. Everything is data, so another mod adds a system or changes one in XML. Each side's own Def
/// (a vehicle's <c>PhobosVehicleSystemDef</c>) adds what only it has: events, part hits, a service.
/// </summary>
public abstract class PhobosMachineSystemDef : Def
{
    /// <summary>The class that runs the system; a mod whose system needs maths the XML cannot say names its own.</summary>
    public System.Type workerClass = typeof(MachineSystemWorker);
    public ParameterSet parameters = new();
    public List<QuantitySpec> quantities = new();
    public List<FlowSpec> flows = new();

    [Unsaved] MachineSystemWorker? worker;

    public MachineSystemWorker Worker => worker ??= DefWorkers.Make<MachineSystemWorker>(workerClass, typeof(MachineSystemWorker));

    public int QuantityIndex(string name)
    {
        for (int i = 0; i < quantities.Count; i++)
        {
            if (quantities[i].name == name) return i;
        }
        return -1;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<MachineSystemWorker>(workerClass) is { } workerProblem) yield return workerProblem;
        else
        {
            foreach (string error in Worker.ConfigErrors(this)) yield return error;
        }
        var names = new HashSet<string>();
        foreach (QuantitySpec quantity in quantities)
        {
            if (quantity.name.NullOrEmpty()) yield return "a quantity has no name";
            else if (!names.Add(quantity.name)) yield return "two quantities are called " + quantity.name;
            if (quantity.max < quantity.min) yield return quantity.name + ": max is below min";
            var from = new List<double>();
            var to = new List<double>();
            foreach (StageSpec stage in quantity.stages)
            {
                from.Add(stage.from);
                to.Add(stage.to);
            }
            if (!StageRule.Ordered(from, to)) yield return quantity.name + ": stages overlap or are out of order";
            if (quantity.perPart is { } perPart)
            {
                if (perPart.engines == !perPart.role.NullOrEmpty()) yield return quantity.name + ": perPart needs either engines or a role, not both";
                if (quantity.Derived) yield return quantity.name + ": a derived quantity cannot be kept per part";
            }
        }
        foreach (FlowSpec flow in flows)
        {
            if (QuantityIndex(flow.quantity) < 0) yield return "flow " + flow.name + " names no quantity of this system (" + flow.quantity + ")";
            else if (quantities[QuantityIndex(flow.quantity)].Derived) yield return "flow " + flow.name + " moves a derived quantity";
            if (flow.kind == FlowKind.Toward && flow.target == null) yield return "flow " + flow.name + " moves toward nothing";
            foreach (string? parameter in new[] { flow.factorParameter, flow.divideByParameter, flow.openAboveParameter, flow.openBelowParameter })
            {
                if (parameter != null && !parameters.values.ContainsKey(parameter)) yield return "flow " + flow.name + " names an undeclared parameter " + parameter;
            }
        }
    }
}

/// <summary>
/// Runs one system for one machine: the generic stock-and-flow model every shipped system uses (Framework 0.625.0, moved into the core from
/// the vehicles' <c>VehicleSystemWorker</c>, which is now a name for it). A mod whose system needs maths the XML cannot say subclasses this
/// and names it in the system's workerClass; the stages, effects and saving stay the side's.
/// </summary>
public class MachineSystemWorker
{
    /// <summary>Where each quantity starts on a machine that has never run the system.</summary>
    public virtual void Initialise(MachineContext context)
    {
        MachineSystemState state = context.Machine;
        List<QuantitySpec> quantities = state.Spec.quantities;
        for (int i = 0; i < quantities.Count; i++)
        {
            QuantitySpec quantity = quantities[i];
            double value = quantity.startsAt switch
            {
                QuantityStart.Ambient => context.Host.Ambient,
                QuantityStart.Full => quantity.max,
                QuantityStart.Empty => quantity.min,
                _ => quantity.startValue,
            };
            state.values[i] = SystemIntegrator.Clamp(value, quantity.min, quantity.max);
        }
        UpdateDerived(context);
    }

    /// <summary>Moves the quantities on by the hours that passed. Makes no new objects (performance U2): the samples are the state's own.</summary>
    public virtual void Advance(MachineContext context, double hours)
    {
        MachineSystemState state = context.Machine;
        PhobosMachineSystemDef spec = state.Spec;
        UpdateDerived(context);
        state.samples.Clear();
        List<FlowSpec> flows = spec.flows;
        double wearFactor = -1;
        for (int f = 0; f < flows.Count; f++)
        {
            FlowSpec flow = flows[f];
            if (flow.when != null && !flow.when.Holds(context)) continue;
            int quantity = spec.QuantityIndex(flow.quantity);
            if (quantity < 0) continue;
            double rate = flow.factor;
            if (flow.factorParameter != null) rate *= context.Parameter(flow.factorParameter);
            if (flow.divideByParameter != null)
            {
                double divisor = context.Parameter(flow.divideByParameter);
                if (divisor == 0) continue;
                rate /= divisor;
            }
            List<MachineInput> inputs = flow.inputs;
            for (int i = 0; i < inputs.Count; i++)
            {
                rate *= inputs[i].Evaluate(context);
                if (rate == 0) break;
            }
            if (flow.kind != FlowKind.Toward && MachineWear.Spends(spec.quantities[quantity].wears, flow.kind == FlowKind.Into))
            {
                if (wearFactor < 0) wearFactor = MachineWear.Factor;
                rate *= wearFactor;
            }
            if (rate <= 0) continue;
            FlowSample sample = state.Sample(state.samples.Count);
            sample.Quantity = quantity;
            sample.Kind = flow.kind;
            sample.Rate = rate;
            sample.Target = flow.target?.Evaluate(context) ?? 0f;
            sample.OpenAbove = flow.openAboveParameter != null ? context.Parameter(flow.openAboveParameter) : flow.openAbove;
            sample.OpenBelow = flow.openBelowParameter != null ? context.Parameter(flow.openBelowParameter) : flow.openBelow;
            sample.Band = flow.band;
            state.samples.Add(sample);
        }
        SystemIntegrator.Advance(state.values, state.min, state.max, state.samples, state.samples.Count, hours, context.Host.StepHours, state.change);
        UpdateDerived(context);
    }

    /// <summary>What this system's worker needs of its Def (the readings it sets by name), as load errors (Framework 0.631.0).</summary>
    public virtual IEnumerable<string> ConfigErrors(PhobosMachineSystemDef spec)
    {
        yield break;
    }

    /// <summary>What this system says the machine waits for or why it does not run, in one line for its inspect text and window (Framework
    /// 0.631.0: "no power supply fitted"), or null when nothing is wrong. Read only while the machine is inspected.</summary>
    public virtual string? Line(MachineContext context) => null;

    /// <summary>Whether its card is shown on a building's Machine tab now (Framework 0.795.0): false for a system with nothing fitted to read, as
    /// a station with no standby battery. Its readings still run.</summary>
    public virtual bool Shown(MachineContext context) => true;

    /// <summary>Whether it is at work of its own, so the machine must not rest however steady its readings (Framework 0.903.0, stepped work).</summary>
    public virtual bool Busy(MachineContext context) => false;

    // Framework 0.831.0 (card ms-plant-readings-as-quantities): what a system whose readings are worked out elsewhere (a Chemistry works') may say
    // for itself. Each default is what every other system does.

    /// <summary>Whether its readings hold figures yet, so their stages may be walked: false before what they mirror has first been looked at.</summary>
    public virtual bool Ready(MachineContext context) => true;

    /// <summary>A reading in words as its own system words it, or null for the model's own words (<see cref="MachineWords.Reading"/>).</summary>
    public virtual string? Words(MachineContext context, int quantity, double value) => null;

    /// <summary>A reading's graph, where the system keeps its own, or null: the machine keeps an hourly one, saved with it.</summary>
    public virtual HistoryRing? History(MachineContext context, int quantity) => null;

    /// <summary>Whether it keeps its readings' graphs itself, so the machine keeps and saves none for them.</summary>
    public virtual bool KeepsOwnHistory => false;

    /// <summary>
    /// A reading came into another stage after the first walk: true when the system has recorded it itself (its own log words, its own sound), so the
    /// machine writes no line of its own.
    /// </summary>
    public virtual bool StageChanged(MachineContext context, int quantity, StageSpec? entered, int index) => false;

    /// <summary>
    /// Its most telling readings as dials for the top of a building's Machine tab (Framework 0.910.0). Unless a system says otherwise, each shown
    /// reading that is a share of something, in the colour of the stage it stands in.
    /// </summary>
    public virtual void Dials(MachineContext context, List<Phobos.Framework.Kit.KitDial> into) => MachineDials.OfShares(context, into);

    /// <summary>Sets every derived quantity to the product of its inputs.</summary>
    public virtual void UpdateDerived(MachineContext context)
    {
        MachineSystemState state = context.Machine;
        List<QuantitySpec> quantities = state.Spec.quantities;
        for (int i = 0; i < quantities.Count; i++)
        {
            List<MachineInput>? inputs = quantities[i].derivedFrom;
            if (inputs == null) continue;
            double value = 1;
            for (int j = 0; j < inputs.Count; j++) value *= inputs[j].Evaluate(context);
            state.values[i] = SystemIntegrator.Clamp(value, state.min[i], state.max[i]);
        }
    }
}
