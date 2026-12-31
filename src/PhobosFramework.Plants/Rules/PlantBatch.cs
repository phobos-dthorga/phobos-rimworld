using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// The batch a works is doing (Framework 0.1022.0, FC66): which step, how far through it, and what it waits for. The step moves by the one step rule
/// (<see cref="StepRule"/>); what the step does to the devices is laid on by <see cref="PlantRun.Tune"/>. Game-free; a game saves it through <see cref="PlantRecord"/>.
/// </summary>
public sealed class PlantBatch
{
    readonly PlantRun run;
    readonly PlantBatchSpec spec;

    public PlantBatch(PlantRun run, PlantBatchSpec spec) => (this.run, this.spec) = (run, spec);

    /// <summary>Where it stands, as <see cref="StepRule"/> counts: 0 for no batch, 2.5 half-way through the second step.</summary>
    public double At { get; private set; }
    /// <summary>The step under way, from 1, or 0 for none.</summary>
    public int Step => StepRule.StepOf(At, spec.steps.Count);
    /// <summary>The step under way, or null between batches.</summary>
    public PlantStepSpec? Now => Step is var step and > 0 ? spec.steps[step - 1] : null;
    public IReadOnlyList<PlantStepSpec> Steps => spec.steps;
    /// <summary>What it waits for, before a batch or in the middle of one; null while nothing is wanting.</summary>
    public PlantStepNeed? Waiting { get; private set; }
    /// <summary>The batches finished since the plant was made or loaded; not saved.</summary>
    public int Finished { get; private set; }
    /// <summary>Nothing about it will change until something else does, so the plant may rest.</summary>
    public bool Stands { get; private set; } = true;

    /// <summary>Puts back what a save held: a step by its key and how far through it. A step the blueprint no longer has leaves no batch under way.</summary>
    public void Restore(string step, double share)
    {
        int found = spec.steps.FindIndex(each => each.key == step);
        At = found < 0 ? 0 : found + 1 + System.Math.Clamp(share, 0, StepRule.AlmostDone);
        Stands = false;
    }

    /// <summary>
    /// Moves it on after the plant has worked for a span. It stands still while the plant is shut off or has no electricity: its valves and its clock are
    /// electric. A batch under way is finished though no more are wanted.
    /// </summary>
    public void Move(double hours, bool powered)
    {
        Waiting = null;
        Stands = true;
        if (!powered || run.ShutOff) return;
        if (Now is not { } step)
        {
            if (run.NoMoreBatches || (Waiting = Unmet(spec.needs)) != null) return;
            At = 1;
            Stands = false;
            return;
        }
        if (run.Skips(step.key))
        {
            At = StepRule.After(At, step.hours + 1, 0, true, true, spec.steps.Count);
            if (At == 0) Finished++;
            Stands = false;
            return;
        }
        Waiting = Unmet(step.needs);
        bool ends = true;
        foreach (ReadingTest test in step.until) ends &= Holds(test);
        At = StepRule.After(At, hours, step.hours, Waiting == null, ends, spec.steps.Count);
        if (At == 0) Finished++;
        Stands = Waiting != null;
    }

    PlantStepNeed? Unmet(List<PlantStepNeed> needs)
    {
        foreach (PlantStepNeed need in needs)
        {
            if (!Holds(need)) return need;
        }
        return null;
    }

    bool Holds(ReadingTest test) => test.Holds(PlantReading.Read(run, run.Spec.readings[run.Spec.Reading(test.reading)]));
}
