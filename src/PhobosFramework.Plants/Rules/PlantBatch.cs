using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// The batch a works is doing (Framework 0.1022.0, FC66): which step, how far through it, and what it waits for. The step moves by the one step rule
/// (<see cref="StepRule"/>); what the step does to the devices is laid on by <see cref="PlantRun.Tune"/>. Game-free; a game saves it through <see cref="PlantRecord"/>.
/// </summary>
public sealed class PlantBatch
{
    readonly PlantRun run;
    /// <summary>Every kind it makes, and how many steps come before each one's first in the step reading (Framework 0.1067.0).</summary>
    readonly List<PlantBatchSpec> kinds;
    readonly int[] before;
    /// <summary>The kind under way; between batches, the kind that was last.</summary>
    int kind;
    /// <summary>The kind whose make is still in the vessels and pipes, or -1 for a works that has been washed or never used (Framework 0.1072.0).</summary>
    int madeLast = -1;

    public PlantBatch(PlantRun run, List<PlantBatchSpec> kinds)
    {
        (this.run, this.kinds) = (run, kinds);
        before = new int[kinds.Count];
        for (int k = 1; k < before.Length; k++) before[k] = before[k - 1] + kinds[k - 1].steps.Count;
    }

    /// <summary>The kind under way or, between batches, the one a control asks for next.</summary>
    public int Kind => At > 0 ? kind : run.NextBatch;
    PlantBatchSpec spec => kinds[Kind];
    /// <summary>Which of all the plant's steps is under way, counted over every kind from 1, or 0 for none: how its changes are found.</summary>
    public int StepOfAll => Step is var step and > 0 ? before[kind] + step : 0;
    /// <summary>Where it stands over every kind's steps: what the step reading shows.</summary>
    public double AtOfAll => At > 0 ? before[kind] + At : 0;
    /// <summary>What is being made, or would be next, where the plant makes more than one thing; else none.</summary>
    public string Making => kinds.Count > 1 ? spec.label : "";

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

    /// <summary>Everything is there for a batch and nobody has begun it (Framework 0.1069.0).</summary>
    public bool WaitsToBegin { get; private set; }

    /// <summary>Whether somebody must begin each batch.</summary>
    public bool ByHand => spec.byHand;

    /// <summary>
    /// The last kind whose make is still in the works, or "" for one washed or never used (Framework 0.1072.0; FC85). A save keeps it by key, so a kind the
    /// blueprint no longer has reads back as washed.
    /// </summary>
    public string MadeLast => madeLast >= 0 && madeLast < kinds.Count ? kinds[madeLast].key : "";

    /// <summary>
    /// Whether the works must be washed out before the kind now asked for (Framework 0.1072.0; FC85): what it made last is another kind. Staying with one kind never
    /// asks for a wash.
    /// </summary>
    public bool NeedsWash => madeLast >= 0 && madeLast != Kind;

    /// <summary>Somebody has washed it out: the next kind may begin, whichever it is.</summary>
    public void Wash() => madeLast = -1;

    /// <summary>Puts back the kind whose make a save says is still in the works; a key it does not know leaves it washed.</summary>
    public void RestoreMadeLast(string key) => madeLast = kinds.FindIndex(each => each.key == key);

    /// <summary>
    /// Whether a batch that somebody must begin could be begun now. A works that must be washed first says so through that kind's own needs, in its XML, so the words
    /// are its own: the rule is written once, there.
    /// </summary>
    public bool CanBegin => spec.byHand && Now == null && !run.ShutOff && !run.NoMoreBatches && Unmet(spec.needs) == null;

    /// <summary>Somebody begins a batch. False, and nothing begun, where none could be.</summary>
    public bool Begin()
    {
        if (!CanBegin) return false;
        Start();
        run.Tune();
        return true;
    }

    void Start()
    {
        kind = run.NextBatch;
        At = 1;
        (Stands, WaitsToBegin) = (false, false);
    }

    /// <summary>Puts back what a save held: a step by its key and how far through it. A step the blueprint no longer has leaves no batch under way.</summary>
    public void Restore(string step, double share)
    {
        At = 0;
        Stands = false;
        for (int k = 0; k < kinds.Count; k++)
        {
            int found = kinds[k].steps.FindIndex(each => each.key == step);
            if (found < 0) continue;
            kind = k;
            At = found + 1 + System.Math.Clamp(share, 0, StepRule.AlmostDone);
            return;
        }
    }

    /// <summary>
    /// Moves it on after the plant has worked for a span. It stands still while the plant is shut off or has no electricity: its valves and its clock are
    /// electric. A batch under way is finished though no more are wanted.
    /// </summary>
    public void Move(double hours, bool powered)
    {
        Waiting = null;
        WaitsToBegin = false;
        Stands = true;
        if (!powered || run.ShutOff) return;
        if (Now is not { } step)
        {
            if (run.NoMoreBatches || (Waiting = Unmet(spec.needs)) != null) return;
            if (spec.byHand) WaitsToBegin = true;
            else Start();
            return;
        }
        if (run.Skips(step.key))
        {
            At = StepRule.After(At, step.hours + 1, 0, true, true, spec.steps.Count);
            if (At == 0) Done();
            Stands = false;
            return;
        }
        Waiting = Unmet(step.needs);
        bool ends = true;
        foreach (ReadingTest test in step.until) ends &= Holds(test);
        At = StepRule.After(At, hours, step.hours, Waiting == null, ends, spec.steps.Count);
        if (At == 0) Done();
        Stands = Waiting != null;
    }

    /// <summary>A batch has come to its end: it is counted, and what it made is what is now in the works (Framework 0.1072.0).</summary>
    void Done()
    {
        Finished++;
        madeLast = kind;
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
