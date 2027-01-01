using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Rules;
using Phobos.Industry.ScaleUp;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>
/// A works: a hall that is a pilot plant copied large (D'thorga Industry 0.31.0; docs/development/world/scale-up.md, HM445 to HM457 and HM464 to HM469). Its plans say what it takes, makes and costs, so what it makes needs
/// no choosing and no skill; people, power, goods, trade, war and taking down are a hall's. Work is counted in days of full work, never in silver, so the setting "How well your own halls pay" does not touch it.
/// <para><b>Cost</b>: a hall's own. Its figures are worked out when its plans change and kept.</para>
/// <para><b>Every key here is in saves: never rename one.</b></para>
/// </summary>
public partial class WorldObject_PhobosHall
{
    static readonly ScaleUpFigures Scale = new();

    WorksPlans? plans;
    int size;
    bool cooled;
    // What it was ordered to cost: newer plans never change what was built by the older ones.
    List<ThingDefCountClass> worksCost = new();
    // What its work has worn and nobody has mended, in components; and the days of a refit still to come.
    double wearDue;
    int refitLeft;

    readonly List<SiteStage> worksStages = new(); // not saved: worked out from the plans
    WorksDesign? design; // not saved: worked out from the plans
    HallWork? worksRuns; // not saved: worked out from the plans

    public bool IsWorks => Hall.works;

    /// <summary>What it would do at full work, by its plans; null for a hall.</summary>
    public WorksDesign? Design => plans == null ? null : design ??= new WorksDesign(plans, size, cooled);

    /// <summary>A run of it; null for a hall, and where a mod that is gone took its goods with it.</summary>
    HallWork? WorksRuns => plans is not { Whole: true } ? null : worksRuns ??= new HallWork(Design!);

    List<SiteStage> Stages
    {
        get
        {
            if (!IsWorks) return Hall.stages;
            if (worksStages.Count == 0) PlanStages();
            return worksStages;
        }
    }

    /// <summary>Its stages by its plans. The list itself stays, since what builds it holds on to it.</summary>
    void PlanStages()
    {
        worksStages.Clear();
        if (Design is { } works) worksStages.AddRange(works.Stages(Hall, worksCost));
    }

    /// <summary>Its figures are worked out again when next asked for.</summary>
    void Replan()
    {
        (design, worksRuns) = (null, null);
        PlanStages();
    }

    /// <summary>A works is begun on a tile, by these plans and at this size. Nothing is paid for it yet: what its first stage takes is brought like the rest.</summary>
    public static WorldObject_PhobosHall FoundWorks(WorldObjectDef def, PlanetTile tile, WorksDesign by)
    {
        var works = (WorldObject_PhobosHall)WorldObjectMaker.MakeWorldObject(def);
        works.Tile = tile;
        works.SetFaction(Faction.OfPlayer);
        (works.plans, works.size, works.cooled, works.worksCost) = (by.Plans, by.Size, by.Cooled, by.Cost);
        works.Replan();
        Find.WorldObjects.Add(works);
        works.Learn();
        return works;
    }

    // ---- Its day ----

    /// <summary>How much of a full day's work was done: by the people there and the power that reached it.</summary>
    double FullDay => Work is { Design: not null } work && Hands(work, Places) is var hands ? DayWorth(hands, work) * Powered(hands, work) : 0.0;

    /// <summary>Whether a good is a part to mend it with, and not one it works up.</summary>
    bool IsPart(ThingDef good) => good == ThingDefOf.ComponentIndustrial && Design is { Components: > 0 } && Work is { } work && !work.Ingredients.Any(options => options.Any(need => need.Good == good.defName));

    bool Mended => Design is not { } works || ScaleUpRule.Mended(wearDue, works.Components);

    /// <summary>What a day's work wears out.</summary>
    void Wears()
    {
        if (Design is { Components: > 0 } works) wearDue = ScaleUpRule.Worn(wearDue, works.Components, GenDate.DaysPerQuadrum, FullDay);
    }

    /// <summary>What wore out is mended with the components that lie there, whole ones at a time.</summary>
    void Mend()
    {
        int wants = ScaleUpRule.Wants(wearDue);
        if (wants == 0 || Design is null || refitLeft > 0) return;
        double before = wearDue;
        int had = store.Count(ThingDefOf.ComponentIndustrial), used = store.Take(ThingDefOf.ComponentIndustrial, null, wants);
        if (used == 0) return;
        wearDue -= used;
        ThisQuadrum.used += used * HallGoods.Worth(ThingDefOf.ComponentIndustrial);
        bool held = had - store.Count(ThingDefOf.ComponentIndustrial) == used && Math.Abs(before - wearDue - used) < 1e-6;
        if (Seen.WantsResult("industry.works-parts", held)) Seen.Result("industry.works-parts", held, null, Label, null, new[] { new KeyValuePair<string, double>("used", used), new KeyValuePair<string, double>("due", before) });
    }

    /// <summary>By-products nobody fetches or buys are tipped once there are some days' make of them, so that they never fill it.</summary>
    void Tip()
    {
        if (Work is not { Design: not null } work) return;
        foreach (IGrouping<ThingDef, ThingDefCountClass> good in ByProducts(work).GroupBy(static product => product.thingDef))
        {
            int over = store.CountAll(good.Key) - TipOver(work, good.Sum(static one => one.count));
            if (over > 0) store.Take(good.Key, null, over);
        }
    }

    /// <summary>What comes out beside what it is for, and does not go in again.</summary>
    static IEnumerable<ThingDefCountClass> ByProducts(HallWork work) => work.Products.Where(product => product.thingDef != work.Makes && !work.Uses(product.thingDef));

    /// <summary>Over how many of a by-product the rest is tipped.</summary>
    static int TipOver(HallWork work, int each) => Math.Max(each, (int)Math.Ceiling(each * (double)Scale.tipDays / Math.Max(1, work.Days)));

    // ---- A refit to newer plans (HM443) ----

    public int RefitLeft => refitLeft;

    /// <summary>Whether these are later plans of the same pilot as its own.</summary>
    internal bool Later(WorksPlans other) => plans != null && other.Whole && other.building != null && other.building == plans.building && other.drawn > plans.drawn;

    internal string? RefitRefusal() => !Build.Finished ? "PhobosGreatWorks_RefitUnfinished".Translate().Resolve() : refitLeft > 0 ? "PhobosGreatWorks_RefitNow".Translate(refitLeft.Named("DAYS")).Resolve() : null;

    /// <summary>It is changed to newer plans at its own size: it stands still for some days, and then does what they say. What it was built from stays as it was.</summary>
    internal void Refit(WorksPlans to)
    {
        if (!Later(to) || RefitRefusal() != null) return;
        double before = Work is { } old ? old.Count / (double)Math.Max(1, old.Days) : 0.0;
        (plans, begun, refitLeft) = (to, 0.0, Scale.refitDays);
        Replan();
        AskTowns();
        Learn();
        Messages.Message("PhobosGreatWorks_RefitBegun".Translate(Label.Named("WORKS"), refitLeft.Named("DAYS")).Resolve(), Look, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("industry.works-refit"))
            Seen.Note("industry.works-refit", null, Label, null, new[] { new KeyValuePair<string, double>("days", refitLeft), new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", Work is { } now ? now.Count / (double)Math.Max(1, now.Days) : 0.0) });
    }

    /// <summary>A day of a refit goes by.</summary>
    void RefitDay()
    {
        if (refitLeft <= 0 || --refitLeft > 0) return;
        if (Speaks) Messages.Message("PhobosGreatWorks_RefitDone".Translate(Label.Named("WORKS")).Resolve(), Look, MessageTypeDefOf.PositiveEvent, historical: false);
    }

    // ---- Words ----

    /// <summary>What its page says of it, in place of a hall's lines on batches, skill and power.</summary>
    internal IEnumerable<string> WorksLines()
    {
        if (Design is not { } works || Work is not { } work) yield break;
        yield return works.Title + ".";
        string made = HallWords.Goods(work.Products), takes = HallWords.Takes(work) is { Length: > 0 } goods ? goods : "PhobosGreatWorks_Nothing".Translate().Resolve();
        yield return (work.Days == 1 ? "PhobosGreatWorks_RunDay".Translate(takes.Named("GOODS"), made.Named("MADE")) : "PhobosGreatWorks_RunDays".Translate(work.Days.Named("DAYS"), takes.Named("GOODS"), made.Named("MADE"))).Resolve();
        if (works.Watts > 0f) yield return "PhobosGreatWorks_FullPower".Translate(Framework.PowerLines.LineText.Watts(works.Watts).Named("WATTS")).Resolve();
        if (works.Components > 0) yield return "PhobosGreatWorks_WearLine".Translate(works.Components.Named("COUNT"), store.Count(ThingDefOf.ComponentIndustrial).Named("HERE")).Resolve();
        if (ByProducts(work).Any()) yield return "PhobosGreatWorks_TipLine".Translate(Scale.tipDays.Named("DAYS")).Resolve();
    }

    /// <summary>How many people it wants, and how much of its work those there do.</summary>
    internal string? WorksPeople()
    {
        if (Design is not { } works || Work is not { } work || Places == 0) return null;
        return "PhobosGreatWorks_Wants".Translate(works.Hands.Named("COUNT"), Places.Named("PLACES"), ((float)DayWorth(Hands(work, Places), work)).ToStringPercent().Named("SHARE")).Resolve();
    }

    /// <summary>The button of a caravan with newer plans of its pilot; null with none.</summary>
    Command_Action? RefitButton(Caravan caravan, string? moving)
    {
        if (!IsWorks || PlansOnTheRoad.Carried(caravan).Where(Later).OrderByDescending(static other => other.drawn).FirstOrDefault() is not { } newer) return null;
        var refit = new Command_Action
        {
            defaultLabel = "PhobosGreatWorks_Refit".Translate(),
            defaultDesc = "PhobosGreatWorks_RefitDesc".Translate(Scale.refitDays.Named("DAYS")).Resolve(),
            icon = Framework.Kit.KitIcons.Get("Things/Item/Book/Schematic/Schematic"),
            action = () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosGreatWorks_RefitConfirm".Translate(Label.Named("WORKS"), CompPhobosPlans.DrawnOn(newer).Named("DATE"), Scale.refitDays.Named("DAYS"),
                PlansWords.ADay(Design!).Named("NOW"), PlansWords.ADay(new WorksDesign(newer, size, cooled)).Named("THEN")), () => { Refit(newer); Said(); })),
        };
        if ((moving ?? RefitRefusal()) is { } why) refit.Disable(why);
        return refit;
    }

    // ---- Saving ----

    /// <summary>Before its building is saved: its stages come from its plans.</summary>
    void ExposeWorks()
    {
        if (!IsWorks) return;
        Scribe_Deep.Look(ref plans, "PhobosHall_WorksPlans");
        Scribe_Values.Look(ref size, "PhobosHall_WorksSize");
        Scribe_Values.Look(ref cooled, "PhobosHall_WorksCooled");
        Scribe_Collections.Look(ref worksCost, "PhobosHall_WorksCost", LookMode.Deep);
        Scribe_Values.Look(ref wearDue, "PhobosHall_WorksWear");
        Scribe_Values.Look(ref refitLeft, "PhobosHall_WorksRefit");
        // Worked out at once, since its building is read next, and again at the end.
        if (Scribe.mode is not (LoadSaveMode.LoadingVars or LoadSaveMode.PostLoadInit)) return;
        worksCost ??= new List<ThingDefCountClass>();
        worksCost.RemoveAll(static one => one?.thingDef == null);
        size = Mathf.Max(1, size);
        plans?.Clean();
        Replan();
    }

    // For trying it.
    internal void DevWear()
    {
        if (Design is { } works) wearDue += works.Components;
    }
}
