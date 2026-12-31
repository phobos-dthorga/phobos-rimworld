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
    /// <summary>
    /// It is work for hands and not for a head (Framework 0.1053.0; docs/development/machines-and-chemistry/blast-furnace.md, HM203): anybody who does basic work does it, at
    /// their own working speed, and does it wholly. A blast furnace's tapping. It goes on while the plant is being shut down, since what is in it must still come out.
    /// </summary>
    public bool hands;
    /// <summary>For hands: the vessel that must be this hot for the work to be of any use, °C. None, always.</summary>
    [NoTranslate] public string hotVessel = "";
    public float hotAbove;
    /// <summary>For hands: once the plant is shut off, somebody comes at this instead of <see cref="askBelow"/>, so that it empties sooner.</summary>
    public float askBelowOff = 0.7f;
    /// <summary>Its own words, each instead of the usual one about adjusting: the switch and its tip, the tip on the part, the line once it is long overdue, the log's
    /// line and what somebody at it is doing.</summary>
    public string keep = "", keepTip = "", tip = "", longLeft = "", done = "", report = "";

    public IEnumerable<string> ConfigErrors(PlantSpec plant)
    {
        int at = plant.Part(part);
        if (at < 0) yield return "its care is of " + part + ", which is no part of the plant";
        else if (plant.parts[at].catalyst != "") yield return "its care is of " + part + ", a catalyst, which nobody can adjust";
        if (hotVessel != "" && plant.Vessel(hotVessel) < 0) yield return "its care waits for the heat of " + hotVessel + ", which is no vessel of the plant";
        if (hands && (keep == "" || keepTip == "" || tip == "" || longLeft == "" || done == "" || report == "")) yield return "its care is hands' work with no words of its own";
        if (work <= 0f || askBelow is <= 0f or > 1f) yield return "its care takes no work, or is never due";
    }
}

/// <summary>Who sees to a plant's adjustment, and when. The player may stop it; an order by hand is done all the same.</summary>
public sealed class PlantTending
{
    readonly CompPhobosPlant comp;
    bool left;
    float workDone;

    /// <summary>Who alone sees to it, by the player's order (Framework 0.1056.0).</summary>
    public readonly PlantKeeper Keeping;

    public PlantTending(CompPhobosPlant comp) => (this.comp, Keeping) = (comp, new PlantKeeper(comp));

    PlantCare? Care => comp.Props.plant?.care;
    int Part => comp.Run!.Spec.Part(Care!.part);

    public bool Is(string part) => Care?.part == part;
    /// <summary>Whether people see to it by themselves.</summary>
    public bool Kept => !left;
    public void SwitchKeeping() => left = !left;

    /// <summary>Whether it is hands' work, which another work type sees to.</summary>
    public bool ByHand => Care?.hands == true;
    public SkillDef Skill => ByHand ? SkillDefOf.Crafting : SkillDefOf.Intellectual;
    public float Speed(Pawn pawn) => pawn.GetStatValue(ByHand ? StatDefOf.GeneralLaborSpeed : StatDefOf.ResearchSpeed);
    /// <summary>What it says of itself: its own words, or the usual ones about adjusting.</summary>
    public string Words(System.Func<PlantCare, string> own, string usual) => Care is { } care && own(care) != "" ? own(care) : usual.Translate().Resolve();

    /// <summary>Whether the plant is in a state to be seen to at all.</summary>
    bool Open(PlantRun run) => !run.Stopped && (ByHand ? Care!.hotVessel == "" || PlantSpec.Celsius(run.VesselOf(Care.hotVessel).Kelvin) >= Care.hotAbove : !run.ShutOff);

    public float Progress => Care is { } care ? Mathf.Clamp01(workDone / care.work) : 0f;

    /// <summary>The job for somebody who could set it better, or null (with a reason for the right-click menu).</summary>
    public Job? JobFor(Pawn pawn, bool forced)
    {
        if (Care is not { } care || comp.Run is not { } run || !Open(run) || (left && !forced) || (run.Resting && !care.hands) || (!forced && !Keeping.Allows(pawn))) return null;
        double health = run.HealthOf(Part);
        if (!forced && health > AskAt(run)) return null;
        if (!Betters(health, pawn))
        {
            if (!care.hands) JobFailReason.Is("PhobosPlant_CareNoBetter".Translate());
            return null;
        }
        return pawn.CanReserve(comp.parent, 1, -1, null, forced) ? JobMaker.MakeJob(PlantJobDefOf.PhobosFramework_TendPlant, comp.parent) : null;
    }

    /// <summary>The health at which somebody comes by themselves.</summary>
    float AskAt(PlantRun run) => Care!.hands && run.ShutOff ? Care.askBelowOff : Care.askBelow;

    /// <summary>Whether its hand work wants doing now, whoever does it.</summary>
    public bool Due(PlantRun run) => ByHand && !left && Open(run) && run.HealthOf(Part) <= AskAt(run) && PlantCareRule.WantsHands(run.HealthOf(Part));

    public bool WantedBy(Pawn pawn) => Care != null && comp.Run is { } run && Open(run) && Betters(run.HealthOf(Part), pawn);

    bool Betters(double health, Pawn pawn) => ByHand ? PlantCareRule.WantsHands(health) : PlantCareRule.Betters(health, Level(pawn));

    static int Level(Pawn pawn) => pawn.skills?.GetSkill(SkillDefOf.Intellectual).Level ?? 0;

    /// <summary>Somebody's work on it; true when it is done.</summary>
    public bool Work(Pawn pawn, float amount)
    {
        workDone += amount;
        if (workDone < Care!.work) return false;
        workDone = 0f;
        double before = comp.Run!.HealthOf(Part), after = Care.hands ? 1 : PlantCareRule.After(before, Level(pawn));
        comp.Run.SetHealth(Part, after);
        string? variant = Care.hands ? "hands" : null;
        if (Seen.Wants("framework.plant-tended", comp.parent, variant)) Seen.Note("framework.plant-tended", comp.parent, pawn.LabelShort + " " + before.ToString("0.00") + " -> " + after.ToString("0.00"), variant);
        comp.LogMended(Care.part);
        return true;
    }

    /// <summary>The line for the building's own description, once it has been left long.</summary>
    public string? InspectLine() =>
        Care is { } care && comp.Run is { } run && Open(run) && run.HealthOf(Part) < (care.hands ? PlantCareRule.HandsLate : PlantCareRule.LongLeft)
            ? Words(static own => own.longLeft, "PhobosPlant_CareLongLeft") : null;

    public void ExposeData()
    {
        Scribe_Values.Look(ref left, "PhobosPlant_careLeft");
        Scribe_Values.Look(ref workDone, "PhobosPlant_careWork", 0f);
        Keeping.ExposeData();
    }
}
