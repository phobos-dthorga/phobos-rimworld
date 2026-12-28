using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// One number of a person's, as a figure in a paper may be made of (Radio 0.586.0): what the game's own record of them holds, by itself or as so much for each of another record; a skill; a stat;
/// their age; or how content they are now. One of these is given.
/// </summary>
public class PersonFigure
{
    /// <summary>One of the game's records, such as PlantsHarvested; and the record it is counted against, such as TimeSowingAndHarvesting. Times are kept in ticks.</summary>
    public RecordDef? record, per;
    /// <summary>What that is multiplied by: 2,500 makes it "an hour" and 60,000 "a day" where <see cref="per"/> is a time.</summary>
    public float times = 1f;
    /// <summary>Whoever has less than this of <see cref="per"/> (or of <see cref="record"/> with no per) has done too little of it to count.</summary>
    public float least;
    public SkillDef? skill;
    public StatDef? stat;
    /// <summary>Their age in years; and how content they are now, in a hundred.</summary>
    public bool age, mood;

    /// <summary>The number, or null where this person has none.</summary>
    public float? Of(Pawn pawn)
    {
        if (record != null)
        {
            if (pawn.records is not { } kept) return null;
            float done = kept.GetValue(record), of = per == null ? 1f : kept.GetValue(per);
            return (per == null ? done : of) < least || of <= 0f ? null : done * times / of;
        }
        if (skill != null) return pawn.skills?.GetSkill(skill) is { TotallyDisabled: false } known ? known.Level : null;
        if (stat != null) return pawn.GetStatValue(stat);
        if (mood) return pawn.needs?.mood is { } now ? now.CurLevelPercentage * 100f : null;
        return pawn.ageTracker?.AgeBiologicalYearsFloat;
    }

    public string? Problem() => new[] { record != null, skill != null, stat != null, age, mood }.Count(static each => each) == 1 ? null
        : "one of record, skill, stat, age or mood must be given, and no more";
}

/// <summary>
/// Where a joint paper's figure may come from (Radio 0.586.0; docs/development/research-letters-and-payback.md, RW19; the owner, 29 Dec 2026: real figures "yes, wherever the game has them"):
/// something the game really keeps, for the fields of research it says something about. A paper takes one that has enough to show when it is written, and keeps the figures. A field with none keeps
/// its sketch, and the paper says so. A modder adds one in XML with a shipped worker (<see cref="FigureOfPeople"/>), or with a worker of their own.
/// </summary>
public class JointFigureSourceDef : Def
{
    public Type? workerClass;
    public List<JointFieldDef> fields = new();
    /// <summary>What it shows up the figure's side, and against what along its foot.</summary>
    [MustTranslate] public string measure = "", against = "";
    /// <summary>What was counted, for under the figure: {COUNT} and {HOME} may stand in it.</summary>
    [MustTranslate] public string counted = "";
    public JointFigure figure = JointFigure.Scatter;
    /// <summary>The fewest measurements it is worth a figure.</summary>
    public int least = FigureFitRule.Least;
    /// <summary>For <see cref="FigureOfPeople"/>: each person's place up the side, and along the foot.</summary>
    public PersonFigure? up, along;

    [Unsaved] JointFigureWorker? worker;

    public JointFigureWorker Worker => DefWorkers.Made(ref worker, workerClass, null, this, static (w, d) => w.Def = d);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<JointFigureWorker>(workerClass) is { } problem) yield return problem;
        if (fields.Count == 0) yield return "it serves no field, so no paper ever uses it";
        if (measure.NullOrEmpty() || against.NullOrEmpty() || counted.NullOrEmpty()) yield return "a figure needs measure, against and counted, to be read";
        if (least < 3) yield return "fewer than 3 measurements show nothing";
        if (workerClass != null && typeof(FigureOfPeople).IsAssignableFrom(workerClass))
        {
            if (up == null || along == null) yield return "a figure of people needs both up and along";
            else if ((up.Problem() ?? along.Problem()) is { } wrong) yield return wrong;
        }
    }
}

/// <summary>Reads what the game keeps for a paper's figure.</summary>
public abstract class JointFigureWorker
{
    public JointFigureSourceDef Def = null!;

    /// <summary>What there is to measure at a home now: how far along the foot, and how high. Asked once, when a paper is written. As many as there are; a paper prints <see cref="FigureFitRule.Most"/>.</summary>
    public abstract IEnumerable<(float Along, float Height)> Measure(Map home);
}
