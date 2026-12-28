using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Initiatives;

/// <summary>One stage of a choice's work: its key (saved by name in the ledger: never rename one), its days, and more days for each level.</summary>
public sealed class PhobosInitiativeStage
{
    /// <summary>The stage's key, saved by name in the ledger, as an attack plan's stages are.</summary>
    public string key = "";
    /// <summary>What the stage is called where it is told (plans, builds, opens).</summary>
    [MustTranslate] public string label = "";
    /// <summary>Its days at the first level.</summary>
    public float days = 1f;
    /// <summary>More days for each level above the first (a bigger hall takes longer to build).</summary>
    public float daysPerLevel;
}

/// <summary>
/// A choice an actor may take of its own accord (Framework 0.820.0; IN1, IN2 in docs/development/world-industry.md, slice 3 piece 2): what it
/// costs, the least score that starts it, the stages its work runs through, and the worker that scores it and does it. Another mod adds a choice
/// in XML with a worker of its own (IN52). <b>No field names an incident, a raid or a threat</b> (IN6): a choice is an actor's own work, never a
/// call on the storyteller; <c>tests/test_initiative_save_keys.py</c> and the code guard <c>initiative-no-threat</c> hold it.
/// </summary>
public class PhobosInitiativeDef : Def
{
    /// <summary>The worker that scores, explains and does this choice: an <see cref="InitiativeWorker"/>.</summary>
    public Type? workerClass;
    /// <summary>The least score that starts it [A, for the replay to set]: a choice scored below its line waits, and says why not.</summary>
    public float line = 1f;
    /// <summary>Its cost in silver, paid from the actor's purse when it starts.</summary>
    public int cost;
    /// <summary>
    /// Whether it waits for the actor's pace (how busy towns are) and counts as its start (Framework 0.860.0). False for work that only gives something up,
    /// as closing a hall does; with the pace off nothing starts either way.
    /// </summary>
    public bool paced = true;
    /// <summary>The stages its work runs through, in order; past the last, the work is done.</summary>
    public List<PhobosInitiativeStage> stages = new();

    [Unsaved] InitiativeWorker? worker;

    /// <summary>Its worker, made on first use.</summary>
    public InitiativeWorker Worker => DefWorkers.Made(ref worker, workerClass, null, this, static (w, d) => w.def = d);

    /// <summary>Whether its worker can be made: a choice whose worker cannot is never scored (its load check has said why).</summary>
    public bool Usable => DefWorkers.CanMake<InitiativeWorker>(workerClass) && stages.Count > 0;

    /// <summary>The place of the stage with this key, or -1.</summary>
    public int StageIndex(string key)
    {
        for (int i = 0; i < stages.Count; i++)
            if (stages[i].key == key) return i;
        return -1;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<InitiativeWorker>(workerClass) is { } problem) yield return problem;
        if (stages.Count == 0) yield return "has no stages: its work could never run";
        if (cost < 0) yield return "cost " + cost + " is below 0";
        var keys = new HashSet<string>();
        foreach (PhobosInitiativeStage stage in stages)
        {
            if (stage.key.NullOrEmpty()) yield return "a stage has no key";
            else if (!keys.Add(stage.key)) yield return "stage key " + stage.key + " is given twice";
            if (stage.days < 0f || stage.daysPerLevel < 0f) yield return "stage " + stage.key + " has fewer than no days";
        }
    }
}
