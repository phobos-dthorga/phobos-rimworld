using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

/// <summary>
/// How a plant is kept well set (Framework 0.438.0; docs/development/chemistry.md, CH8): one of its parts is no piece of metal but how its valves and feeds are adjusted.
/// It drifts as the machine works, and somebody with a head for it puts it right, with no materials.
/// </summary>
public class PlantCare
{
    /// <summary>The part that is an adjustment.</summary>
    [NoTranslate] public string part = "";
    /// <summary>The ticks it takes at the usual research speed.</summary>
    public float work = 1500f;
    /// <summary>Somebody comes by themselves once it has drifted to this.</summary>
    public float askBelow = 0.7f;

    public IEnumerable<string> ConfigErrors(PlantSpec plant)
    {
        int at = plant.Part(part);
        if (at < 0) yield return "its care is of " + part + ", which is no part of the plant";
        else if (plant.parts[at].catalyst != "") yield return "its care is of " + part + ", a catalyst, which nobody can adjust";
        if (work <= 0f || askBelow is <= 0f or > 1f) yield return "its care takes no work, or is never due";
    }
}

/// <summary>Who sees to a plant's adjustment, and when. The player may stop it; an order by hand is done all the same.</summary>
public sealed class PlantTending
{
    readonly CompPhobosPlant comp;
    bool left;
    float workDone;

    public PlantTending(CompPhobosPlant comp) => this.comp = comp;

    PlantCare? Care => comp.Props.plant?.care;
    int Part => comp.Run!.Spec.Part(Care!.part);

    public bool Is(string part) => Care?.part == part;
    /// <summary>Whether people see to it by themselves.</summary>
    public bool Kept => !left;
    public void SwitchKeeping() => left = !left;

    public float Progress => Care is { } care ? Mathf.Clamp01(workDone / care.work) : 0f;

    /// <summary>The job for somebody who could set it better, or null (with a reason for the right-click menu).</summary>
    public Job? JobFor(Pawn pawn, bool forced)
    {
        if (Care is not { } care || comp.Run is not { ShutOff: false, Resting: false, Stopped: false } run || (left && !forced)) return null;
        double health = run.HealthOf(Part);
        if (!forced && health > care.askBelow) return null;
        if (!PlantCareRule.Betters(health, Level(pawn)))
        {
            JobFailReason.Is("PhobosPlant_CareNoBetter".Translate());
            return null;
        }
        return pawn.CanReserve(comp.parent, 1, -1, null, forced) ? JobMaker.MakeJob(PlantJobDefOf.PhobosFramework_TendPlant, comp.parent) : null;
    }

    public bool WantedBy(Pawn pawn) => Care != null && comp.Run is { ShutOff: false, Stopped: false } run && PlantCareRule.Betters(run.HealthOf(Part), Level(pawn));

    static int Level(Pawn pawn) => pawn.skills?.GetSkill(SkillDefOf.Intellectual).Level ?? 0;

    /// <summary>Somebody's work on it; true when it is done.</summary>
    public bool Work(Pawn pawn, float amount)
    {
        workDone += amount;
        if (workDone < Care!.work) return false;
        workDone = 0f;
        double before = comp.Run!.HealthOf(Part), after = PlantCareRule.After(before, Level(pawn));
        comp.Run.SetHealth(Part, after);
        if (Seen.Wants("framework.plant-tended", comp.parent)) Seen.Note("framework.plant-tended", comp.parent, pawn.LabelShort + " " + before.ToString("0.00") + " -> " + after.ToString("0.00"));
        comp.LogMended(Care.part);
        return true;
    }

    /// <summary>The line for the building's own description, once it has been left long.</summary>
    public string? InspectLine() =>
        Care != null && comp.Run is { ShutOff: false, Stopped: false } run && run.HealthOf(Part) < PlantCareRule.LongLeft ? "PhobosPlant_CareLongLeft".Translate().Resolve() : null;

    public void ExposeData()
    {
        Scribe_Values.Look(ref left, "PhobosPlant_careLeft");
        Scribe_Values.Look(ref workDone, "PhobosPlant_careWork", 0f);
    }
}
