using Verse;

// Framework 0.625.0 (docs/development/machine-systems.md, MS1 to MS3): what a machine's flows and stages read and do, shared by vehicles and
// buildings. The bases are new; the generic inputs, conditions and effects moved here from D'thorga Framework's vehicles, keeping their
// namespace and names, so every Def that names them reads as before. They read the machine through its host (IMachineHost), never a
// vehicle's comp. What only a vehicle has (its engine, drive, flight, refusals) stays in the vehicles' own Schema folder.
namespace Phobos.Framework.Machines;

/// <summary>
/// A number a flow or a derived quantity reads from the machine or the world. Subclass it in any mod and name it in XML with
/// Class="Namespace.ClassName". The optional curve maps the raw reading; the factor multiplies the result.
/// </summary>
public abstract class MachineInput
{
    public SimpleCurve? curve;
    public float factor = 1f;

    public float Evaluate(MachineContext context)
    {
        float value = Raw(context);
        if (curve != null) value = curve.Evaluate(value);
        return value * factor;
    }

    protected abstract float Raw(MachineContext context);
}

/// <summary>A yes or no about the machine or the world. Subclass it in any mod; <c>invert</c> turns it round.</summary>
public abstract class MachineCondition
{
    public bool invert;

    public bool Holds(MachineContext context) => HoldsRaw(context) != invert;

    protected abstract bool HoldsRaw(MachineContext context);
}

/// <summary>
/// What a stage (or an event) does to the machine. Subclass it in any mod. OnEnter and OnExit run when the stage starts and ends, Apply
/// every interval while it lasts (with the hours that passed). <c>when</c> limits the effect to a condition. Effects with consequences
/// are skipped when the player chooses figures only (<see cref="IMachineHost.FiguresOnly"/>).
/// </summary>
public abstract class MachineEffect
{
    public MachineCondition? when;

    /// <summary>Whether the effect changes what the machine can do. Figures, messages and flecks are not consequences.</summary>
    public virtual bool Consequential => true;

    /// <summary>Whether the stage it stands in stops the machine or harms it: a red lamp, and the warning chime when a lamp lights.</summary>
    public virtual bool Severe => false;

    /// <summary>An effect that reads its own <c>when</c> in its updates (a sound loop, which must stop as soon as <c>when</c> turns false
    /// mid-stage and start again when it turns true: Framework, the owner's card of 28 Nov 2026). Its OnEnter, Apply and OnExit then run
    /// whatever <c>when</c> says; the figures-only setting still skips a consequence.</summary>
    protected virtual bool ReadsOwnWhen => false;

    public bool Active(MachineContext context) =>
        (!Consequential || !context.Host.FiguresOnly) && (when == null || ReadsOwnWhen || when.Holds(context));

    public virtual void OnEnter(MachineContext context) { }
    public virtual void OnExit(MachineContext context) { }
    public virtual void Apply(MachineContext context, float hours) { }
}
