using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldLines;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// A place on the world map that is built in stages from what caravans bring, by whoever is there (Framework 0.457.0; D'thorga Radio Framework's radar sites had it to themselves). The first stage is paid when
/// the place is founded. The place owns one, asks it to <see cref="Work"/> now and then, and saves it under its own keys.
/// </summary>
public sealed class SiteBuild
{
    readonly List<SiteStage> stages;
    readonly string saveAs;
    int done;
    float worked;
    bool paid;
    List<ThingDefCountClass> brought = new();

    /// <param name="stages">The place's stages, from its Def.</param>
    /// <param name="saveAs">What its saved keys begin with.</param>
    public SiteBuild(List<SiteStage> stages, string saveAs) => (this.stages, this.saveAs) = (stages, saveAs);

    public int Done => done;
    public bool Finished => done >= stages.Count;
    public SiteStage? Stage => Finished ? null : stages[done];
    public bool HoldsGoods => brought.Count > 0;
    /// <summary>The last stage that stands, or null.</summary>
    public SiteStage? Standing => done == 0 ? null : stages[Mathf.Min(done, stages.Count) - 1];
    /// <summary>The picture of what stands: each stage adds to it, and before the first one there is its own.</summary>
    public string Picture => stages.Count == 0 ? "" : stages[Mathf.Clamp(done - 1, 0, stages.Count - 1)].picture;

    /// <summary>It has been founded: what its first stage takes was paid.</summary>
    public void Founded() => paid = true;

    // ---- The work ----

    static bool Builds(Pawn pawn) => pawn.skills != null && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Construction);
    static int SkillOf(Pawn pawn) => pawn.skills.GetSkill(SkillDefOf.Construction).Level;

    /// <summary>The machines of a caravan that has halted there (Framework 0.896.0; docs/development/world-lines.md, WL21), which help its own people as they do along a line.</summary>
    static IEnumerable<(Caravan Caravan, LineCrew Crew)> Machines(PlanetTile at)
    {
        if (!at.Valid) yield break;
        foreach (WorldObject here in Find.WorldObjects.ObjectsAt(at))
            if (here is Caravan { Faction.IsPlayer: true } caravan && CaravanTravel.Halted(caravan) && LineCrew.Of(caravan, PhobosWorldLineRulesDef.Current.site, atSea: false) is { } crew)
                yield return (caravan, crew);
    }

    /// <summary>Whoever is there builds for some days, once what the stage takes has been brought. True when that finishes it: the place then calls <see cref="Finish"/>.</summary>
    /// <param name="at">Where the place is: the machines of caravans there help.</param>
    public bool Work(IReadOnlyList<Pawn> people, float days, PlanetTile at)
    {
        if (Stage is not { } stage || !paid && !Pay(stage) || !people.Any(pawn => Builds(pawn) && SkillOf(pawn) >= stage.skill)) return false;
        // The valley telescope's own rule: one person of middling skill does about a day's work in a day.
        static float Pace(IEnumerable<Pawn> hands) => hands.Where(Builds).Sum(static pawn => 0.4f + 0.075f * SkillOf(pawn));
        float pace = Pace(people);
        foreach ((Caravan caravan, LineCrew crew) in Machines(at))
        {
            if (!crew.Any || Pace(CaravanHands.All(caravan)) is not (> 0f and float own)) continue;
            pace += own * (crew.SpeedUp - 1f);
            crew.Work(days * GenDate.HoursPerDay);
            if (Seen.Wants("framework.site-machines")) Seen.Note("framework.site-machines", null, WorldPlaces.Describe(at) + ": " + crew.Text());
        }
        worked += pace * days / stage.personDays;
        return worked >= 1f;
    }

    /// <summary>The same with nobody's machines counted, for code built before Framework 0.896.0.</summary>
    public bool Work(IReadOnlyList<Pawn> people, float days) => Work(people, days, PlanetTile.Invalid);

    public void Finish() => (done, worked, paid) = (done + 1, 0f, false);

    /// <summary>It is knocked down to its first stages, and what had been brought for the next is gone.</summary>
    public void FallBackTo(int left)
    {
        done = Mathf.Min(done, left);
        (worked, paid) = (0f, false);
        brought.Clear();
    }

    // ---- What it takes ----

    int Brought(ThingDef what) => brought.FirstOrDefault(pile => pile.thingDef == what)?.count ?? 0;

    void Put(ThingDef what, int count)
    {
        if (brought.FirstOrDefault(pile => pile.thingDef == what) is { } pile) pile.count += count;
        else brought.Add(new ThingDefCountClass(what, count));
    }

    bool Pay(SiteStage stage)
    {
        if (stage.cost.Any(cost => Brought(cost.thingDef) < cost.count)) return false;
        foreach (ThingDefCountClass cost in stage.cost) Put(cost.thingDef, -cost.count);
        brought.RemoveAll(static pile => pile.count <= 0);
        return paid = true;
    }

    /// <summary>What the stages not yet begun still want, beyond what has been brought.</summary>
    public IEnumerable<ThingDefCountClass> Wanting(bool nextStageOnly)
    {
        IEnumerable<SiteStage> open = stages.Skip(paid ? done + 1 : done);
        if (nextStageOnly) open = open.Take(paid ? 0 : 1);
        foreach (IGrouping<ThingDef, ThingDefCountClass> what in open.SelectMany(static stage => stage.cost).GroupBy(static cost => cost.thingDef))
            if (what.Sum(static cost => cost.count) - Brought(what.Key) is > 0 and int more) yield return new ThingDefCountClass(what.Key, more);
    }

    /// <summary>
    /// What was brought beyond all that the stages not yet begun want (Framework 0.1024.0; docs/development/machines-and-chemistry/kiln-and-cement.md, HM277): a hand-over
    /// never takes too much, so this is only ever what a place holds from before its stages' prices changed.
    /// </summary>
    public IEnumerable<ThingDefCountClass> Spare()
    {
        Dictionary<ThingDef, int> wanted = stages.Skip(paid ? done + 1 : done).SelectMany(static stage => stage.cost).GroupBy(static cost => cost.thingDef)
            .ToDictionary(static what => what.Key, static what => what.Sum(static cost => cost.count));
        foreach (ThingDefCountClass pile in brought)
            if (pile.count - wanted.GetValueOrDefault(pile.thingDef) is > 0 and int more) yield return new ThingDefCountClass(pile.thingDef, more);
    }

    /// <summary>A caravan takes back all that is spare. Returns what it took, in words, or null for nothing.</summary>
    public string? TakeBack(Caravan caravan)
    {
        List<ThingDefCountClass> spare = Spare().ToList();
        if (spare.Count == 0) return null;
        bool held = true;
        foreach (ThingDefCountClass good in spare)
        {
            int before = Stacks.Count(Carried(caravan, good.thingDef));
            for (int left = good.count; left > 0;)
            {
                Thing pile = ThingMaker.MakeThing(good.thingDef);
                pile.stackCount = Mathf.Min(left, good.thingDef.stackLimit);
                left -= pile.stackCount;
                CaravanInventoryUtility.GiveThing(caravan, pile);
            }
            Put(good.thingDef, -good.count);
            held &= Stacks.Count(Carried(caravan, good.thingDef)) - before == good.count;
        }
        brought.RemoveAll(static pile => pile.count <= 0);
        held &= !Spare().Any();
        if (Seen.WantsResult("framework.site-spare", held)) Seen.Result("framework.site-spare", held, null, Text(spare));
        return Text(spare);
    }

    static string Text(IEnumerable<ThingDefCountClass> goods) => goods.Select(static want => want.count + " " + want.thingDef.label).ToCommaList(useAnd: true);

    public static IEnumerable<Thing> Carried(Caravan caravan, ThingDef what) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == what);

    /// <summary>Whether a caravan carries all that founding one takes.</summary>
    public static bool CanPay(Caravan caravan, SiteStage first) => first.cost.All(cost => Stacks.Count(Carried(caravan, cost.thingDef)) >= cost.count);

    public static void PayFirst(Caravan caravan, SiteStage first)
    {
        foreach (ThingDefCountClass cost in first.cost) Stacks.Spend(Carried(caravan, cost.thingDef), cost.count);
    }

    /// <summary>A caravan hands over what it carries of it, for this stage and the next ones. Returns what it gave, in words, or null for nothing.</summary>
    public string? HandOver(Caravan caravan)
    {
        var gave = new List<string>();
        foreach (ThingDefCountClass want in Wanting(nextStageOnly: false).ToList())
        {
            int spent = Stacks.Spend(Carried(caravan, want.thingDef), want.count);
            if (spent <= 0) continue;
            Put(want.thingDef, spent);
            gave.Add(spent + " " + want.thingDef.label);
        }
        if (gave.Count == 0) return null;
        if (Stage is { } stage && !paid) Pay(stage);
        return gave.ToCommaList(useAnd: true);
    }

    // ---- What the player sees ----

    /// <summary>The button of a caravan at the place, to hand over what it carries of what the place still wants; null when it wants nothing more.</summary>
    public Command_Action? HandOverButton(Caravan caravan, WorldObject place, Texture2D icon)
    {
        List<ThingDefCountClass> wants = Wanting(nextStageOnly: false).ToList();
        if (wants.Count == 0) return null;
        var give = new Command_Action
        {
            defaultLabel = "PhobosSite_HandOver".Translate(),
            defaultDesc = "PhobosSite_HandOverDesc".Translate(place.Label.Named("SITE"), Text(wants).Named("WANTS")),
            icon = icon,
            action = () =>
            {
                if (HandOver(caravan) is { } gave)
                    Messages.Message("PhobosSite_HandedOver".Translate(gave.Named("GOODS"), place.Label.Named("SITE")), place, MessageTypeDefOf.TaskCompletion, historical: false);
            },
        };
        if (!wants.Any(want => Carried(caravan, want.thingDef).Any())) give.Disable("PhobosSite_HandOverNone".Translate());
        return give;
    }

    /// <summary>The button of a caravan at the place, to take back what is spare; null while nothing is, as then there is nothing it could ever do.</summary>
    public Command_Action? TakeBackButton(Caravan caravan, WorldObject place)
    {
        List<ThingDefCountClass> spare = Spare().ToList();
        if (spare.Count == 0) return null;
        return new Command_Action
        {
            defaultLabel = "PhobosSite_TakeBack".Translate(),
            defaultDesc = "PhobosSite_TakeBackDesc".Translate(place.Label.Named("SITE"), Text(spare).Named("GOODS")),
            icon = KitIcons.Get("UI/Designators/Haul"),
            action = () =>
            {
                if (TakeBack(caravan) is { } took)
                    Messages.Message("PhobosSite_TookBack".Translate(took.Named("GOODS"), place.Label.Named("SITE")), place, MessageTypeDefOf.TaskCompletion, historical: false);
            },
        };
    }

    /// <summary>How the stage that is being built stands, or what it waits for, and what was brought that no stage needs.</summary>
    public string StageText(IReadOnlyList<Pawn> people, PlanetTile at)
    {
        string text = StageNow(people, at);
        return text.Length > 0 && Spare().ToList() is { Count: > 0 } spare ? text + "\n" + "PhobosSite_SpareLine".Translate(Text(spare).Named("GOODS")).Resolve() : text;
    }

    string StageNow(IReadOnlyList<Pawn> people, PlanetTile at)
    {
        if (Stage is not { } stage) return "";
        NamedArgument label = stage.label.Named("STAGE"), number = (done + 1).Named("NUMBER"), all = stages.Count.Named("ALL"), part = worked.ToStringPercent().Named("DONE");
        if (!paid) return "PhobosSite_Lacks".Translate(label, number, all, Text(Wanting(nextStageOnly: true)).Named("MISSING")).Resolve();
        if (!people.Any(Builds)) return "PhobosSite_NoPeople".Translate(label, number, all, part).Resolve();
        return people.Any(pawn => Builds(pawn) && SkillOf(pawn) >= stage.skill) ? string.Join("\n", Machines(at).Select(static one => one.Crew.Text()).Where(static text => text != null).Prepend("PhobosSite_Building".Translate(label, number, all, part).Resolve()))
            : "PhobosSite_NoSkill".Translate(label, number, all, stage.skill.Named("SKILL")).Resolve();
    }

    public string StageText(IReadOnlyList<Pawn> people) => StageText(people, PlanetTile.Invalid);

    /// <summary>The stages, a line each, for what is said before one is founded.</summary>
    public static string StagesText(List<SiteStage> stages) => string.Concat(stages.Select(static stage => "\n  - " + "PhobosSite_FoundStage".Translate(stage.label.CapitalizeFirst().Named("STAGE"),
        stage.CostText.Named("COST"), stage.personDays.ToString("0.#").Named("DAYS"), stage.skill.Named("SKILL")).Resolve()));

    // ---- Saving ----

    public void ExposeData()
    {
        Scribe_Values.Look(ref done, saveAs + "Done");
        Scribe_Values.Look(ref worked, saveAs + "Worked");
        Scribe_Values.Look(ref paid, saveAs + "Paid");
        Scribe_Collections.Look(ref brought, saveAs + "Brought", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        brought ??= new List<ThingDefCountClass>();
        brought.RemoveAll(static pile => pile?.thingDef == null);
    }
}
