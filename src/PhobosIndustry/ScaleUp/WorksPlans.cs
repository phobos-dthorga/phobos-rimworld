using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Industry.OwnHalls;
using Phobos.Industry.Rules;
using RimWorld;
using Verse;

namespace Phobos.Industry.ScaleUp;

/// <summary>A thing one of a plant's goods could be, and how many of it a day. Saved.</summary>
public sealed class PlanPick : IExposable
{
    public ThingDef thing = null!;
    public float perDay;

    public PlanPick() { }
    public PlanPick(ThingDef thing, double perDay) => (this.thing, this.perDay) = (thing, (float)perDay);

    public void ExposeData()
    {
        Scribe_Defs.Look(ref thing, "PhobosPlans_Thing");
        Scribe_Values.Look(ref perDay, "PhobosPlans_PerDay");
    }
}

/// <summary>One good of a pilot plant: what it took, by any of the things that will do, or what it made. Saved.</summary>
public sealed class PlanGood : IExposable
{
    public List<PlanPick> picks = new();
    /// <summary>It is burnt for its heat.</summary>
    public bool fuel;

    public PlanGood() { }
    public PlanGood(IEnumerable<PlanPick> picks, bool fuel = false) => (this.picks, this.fuel) = (picks.ToList(), fuel);

    /// <summary>The cheapest of what it could be.</summary>
    public PlanPick? Usual => picks.Count == 0 ? null : picks.MinBy(static pick => pick.perDay * HallGoods.Worth(pick.thing));

    public void ExposeData()
    {
        Scribe_Collections.Look(ref picks, "PhobosPlans_Picks", LookMode.Deep);
        Scribe_Values.Look(ref fuel, "PhobosPlans_Fuel");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) Clean();
    }

    /// <summary>Leaves out what a mod that is gone took with it.</summary>
    internal void Clean()
    {
        picks ??= new List<PlanPick>();
        picks.RemoveAll(static pick => pick?.thing == null || !(pick.perDay > 0f));
    }
}

/// <summary>
/// A pilot plant's figures, set down once (D'thorga Industry 0.30.0; docs/development/world/scale-up.md, HM442): what it took and made in a day of its working year, its stoppages counted in. Nothing here
/// knows a plant: whoever has a machine that keeps such figures may fill one. <b>Every key here is in saves: never rename one.</b>
/// </summary>
public sealed class WorksPlans : IExposable
{
    /// <summary>What the pilot is called: "lime kiln".</summary>
    public string pilot = "";
    public ThingDef? building;
    /// <summary>The game's tick, from the world's first day, when they were drawn.</summary>
    public int drawn;
    /// <summary>The share of its year it was at work.</summary>
    public float worked;
    public List<PlanGood> takes = new();
    /// <summary>What it made, the dearest first: that is what the works is for.</summary>
    public List<PlanGood> makes = new();
    /// <summary>What it drew, in the game's watts, all day long.</summary>
    public float watts;
    /// <summary>The hours a day people spent on it, mending counted in, and the parts worn through in a day.</summary>
    public float hands, worn;
    /// <summary>The heat its reaction gives, in megajoules for each kilogram of what it is for; below 0 it wants heat.</summary>
    public float heat;
    /// <summary>It works by a fire, or wants heat by its reaction.</summary>
    public bool wantsHeat;
    /// <summary>What the pilot itself was built from.</summary>
    public List<ThingDefCountClass> cost = new();

    public ThingDef? Main => makes.Count > 0 && makes[0].picks.Count > 0 ? makes[0].picks[0].thing : null;
    /// <summary>Whether they can be read: a mod that is gone may have taken their goods with it.</summary>
    public bool Whole => Main != null && takes.TrueForAll(static good => good.picks.Count > 0);
    /// <summary>"quicklime works".</summary>
    public string Name => "PhobosGreatWorks_Name".Translate((Main?.label ?? pilot).Named("GOOD")).Resolve();

    public void ExposeData()
    {
        Scribe_Values.Look(ref pilot, "PhobosPlans_Pilot", "");
        Scribe_Defs.Look(ref building, "PhobosPlans_Building");
        Scribe_Values.Look(ref drawn, "PhobosPlans_Drawn");
        Scribe_Values.Look(ref worked, "PhobosPlans_Worked");
        Scribe_Collections.Look(ref takes, "PhobosPlans_Takes", LookMode.Deep);
        Scribe_Collections.Look(ref makes, "PhobosPlans_Makes", LookMode.Deep);
        Scribe_Values.Look(ref watts, "PhobosPlans_Watts");
        Scribe_Values.Look(ref hands, "PhobosPlans_Hands");
        Scribe_Values.Look(ref worn, "PhobosPlans_Worn");
        Scribe_Values.Look(ref heat, "PhobosPlans_Heat");
        Scribe_Values.Look(ref wantsHeat, "PhobosPlans_WantsHeat");
        Scribe_Collections.Look(ref cost, "PhobosPlans_Cost", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) Clean();
    }

    /// <summary>The same for all of it. A works asks for it as soon as its plans are read, since it is built by them.</summary>
    internal void Clean()
    {
        pilot ??= "";
        takes ??= new List<PlanGood>();
        makes ??= new List<PlanGood>();
        foreach (List<PlanGood> goods in new[] { takes, makes })
        {
            goods.RemoveAll(static good => good == null);
            goods.ForEach(static good => good.Clean());
        }
        cost ??= new List<ThingDefCountClass>();
        cost.RemoveAll(static one => one?.thingDef == null);
    }
}

/// <summary>What a works of a size would be by its plans (HM445 to HM452): worked out from them, never saved.</summary>
public sealed class WorksDesign
{
    static readonly ScaleUpFigures F = new();

    public WorksPlans Plans { get; }
    public int Size { get; }
    /// <summary>With extra cooling.</summary>
    public bool Cooled { get; }

    public WorksDesign(WorksPlans plans, int size, bool cooled) => (Plans, Size, Cooled) = (plans, size, cooled);

    /// <summary>Whether size costs it anything: then extra cooling is worth a thought.</summary>
    public bool GivesHeat => ScaleUpRule.Lost(Size, Plans.heat, cooled: false, F) > 0.0005;
    /// <summary>The share lost to the heat of a large vessel.</summary>
    public double Lost => ScaleUpRule.Lost(Size, Plans.heat, Cooled, F);
    /// <summary>The share of its fuel that size saves.</summary>
    public double Saved => 1.0 - ScaleUpRule.Burnt(Size, Plans.wantsHeat, F);

    public double Taken(PlanGood good, PlanPick pick) => pick.perDay * Size * (good.fuel ? 1.0 - Saved : 1.0);
    public double Made(PlanPick pick) => pick.perDay * Size * (1.0 - Lost);

    public int Hands => ScaleUpRule.Hands(Plans.hands, Size, F);
    public float Watts => Plans.watts * Size;
    /// <summary>The components it wants each quadrum for what wears out.</summary>
    public int Components => ScaleUpRule.Components(Plans.worn, Size, GenDate.DaysPerQuadrum, F);
    public double Smoke => ScaleUpRule.Smoke(Plans.takes.Where(static good => good.fuel).Sum(good => good.Usual is { } pick ? Taken(good, pick) * pick.thing.BaseMass : 0.0), F);
    public float StageDays => (float)(F.stageDays * ScaleUpRule.Cost(Size, cooled: false, F));

    /// <summary>How many can work in it, which is more than it wants, for those of little skill.</summary>
    public int Places => ScaleUpRule.Places(Hands, F);

    double Kilograms(IEnumerable<PlanGood> goods, Func<PlanGood, PlanPick, double> each) => goods.Sum(good => good.picks.Select(pick => each(good, pick) * pick.thing.BaseMass).DefaultIfEmpty(0.0).Max());

    /// <summary>What it has room for, in kilograms.</summary>
    public double Holds => ScaleUpRule.Holds(Kilograms(Plans.takes, Taken), Plans.makes.SelectMany(static good => good.picks).Sum(pick => Made(pick) * pick.thing.BaseMass), ScaleUpRule.LongestRun, F);

    /// <summary>It in stages (HM447): the goods of walls and frames mostly in the first two, and those of what stands inside in the rest. Only the last has places to work.</summary>
    /// <param name="named">Whose stages give the names, the pictures and the skill.</param>
    internal List<SiteStage> Stages(PhobosHallExtension named, List<ThingDefCountClass> cost)
    {
        var stages = new List<SiteStage>();
        for (int i = 0; i < named.stages.Count; i++)
        {
            SiteStage like = named.stages[i];
            bool last = i == named.stages.Count - 1;
            stages.Add(new HallStage { label = like.label, picture = like.picture, skill = like.skill, personDays = StageDays, places = last ? Places : 0, holds = last ? (float)Holds : 0f });
        }
        foreach (ThingDefCountClass good in cost)
        {
            int[] shares = ScaleUpRule.Share(good.count, good.thingDef.IsStuff || good.thingDef == Cement);
            for (int i = 0; i < stages.Count && i < shares.Length; i++)
                if (shares[i] > 0) stages[i].cost.Add(new ThingDefCountClass(good.thingDef, shares[i]));
        }
        // A stage that took nothing would have nothing to begin it: it takes one of whatever there is most of.
        foreach (SiteStage bare in stages.Where(static stage => stage.cost.Count == 0))
            if (stages.SelectMany(static stage => stage.cost).OrderByDescending(static good => good.count).FirstOrDefault() is { count: > 1 } most)
            {
                most.count--;
                bare.cost.Add(new ThingDefCountClass(most.thingDef, 1));
            }
        return stages;
    }

    /// <summary>All it costs: the pilot's goods by the six-tenths rule, and its foundations in cement where the pilot had none.</summary>
    public List<ThingDefCountClass> Cost
    {
        get
        {
            double times = ScaleUpRule.Cost(Size, Cooled, F);
            var all = Plans.cost.GroupBy(static one => one.thingDef).ToDictionary(static same => same.Key, static same => (double)same.Sum(static one => one.count));
            if (Cement is { } cement && !all.ContainsKey(cement) && all.TryGetValue(ThingDefOf.Steel, out double steel)) all[cement] = steel * F.cementEachSteel;
            return all.Select(one => new ThingDefCountClass(one.Key, Math.Max(1, (int)Math.Round(one.Value * times)))).OrderByDescending(static one => one.count).ToList();
        }
    }

    /// <summary>D'thorga Chemistry's cement, where it is there.</summary>
    static ThingDef? Cement => DefDatabase<ThingDef>.GetNamedSilentFail("PhobosCement");

    /// <summary>"Thirty times your lime kiln, with extra cooling".</summary>
    public string Title => (Cooled ? "PhobosGreatWorks_TitleCooled" : "PhobosGreatWorks_Title").Translate(Size.Named("SIZE"), Plans.pilot.Named("PILOT")).Resolve();
}

/// <summary>A roll of plans: the thing that carries a <see cref="WorksPlans"/>.</summary>
public class CompProperties_PhobosPlans : CompProperties
{
    public CompProperties_PhobosPlans() => compClass = typeof(CompPhobosPlans);
}

/// <summary>A roll of plans (D'thorga Industry 0.30.0; HM442): named for what it makes, and read by its button, from a stockpile or a caravan.</summary>
public class CompPhobosPlans : ThingComp
{
    public WorksPlans? plans;

    public override string TransformLabel(string label) => plans is { Whole: true } drawn ? "PhobosGreatWorks_PlansLabel".Translate(drawn.Name.Named("WORKS")).Resolve() : label;

    public override string CompInspectStringExtra() => plans is not { Whole: true } drawn ? "PhobosGreatWorks_PlansBlank".Translate().Resolve() : "PhobosGreatWorks_PlansOf".Translate(drawn.pilot.Named("PILOT"), DrawnOn(drawn).Named("DATE")).Resolve();

    public override string GetDescriptionPart() => CompInspectStringExtra();

    internal static string DrawnOn(WorksPlans plans) => GenDate.DateFullStringAt(plans.drawn, UnityEngine.Vector2.zero);

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        yield return ReadButton(plans, parent.MapHeld?.Tile ?? RimWorld.Planet.PlanetTile.Invalid);
    }

    /// <summary>The button that opens plans; the towns near <paramref name="at"/> are those asked.</summary>
    internal static Command_Action ReadButton(WorksPlans? plans, RimWorld.Planet.PlanetTile at, RimWorld.Planet.Caravan? caravan = null)
    {
        var read = new Command_Action
        {
            defaultLabel = "PhobosGreatWorks_Read".Translate(),
            defaultDesc = "PhobosGreatWorks_ReadDesc".Translate().Resolve(),
            icon = Framework.Kit.KitIcons.Get("Things/Item/Book/Schematic/Schematic"),
            action = () => Framework.Kit.KitWindow.Open(new Dialog_PhobosPlans(plans!, at, caravan)),
        };
        if (plans is not { Whole: true }) read.Disable("PhobosGreatWorks_PlansBlank".Translate().Resolve());
        return read;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref plans, "PhobosPlans");
    }

    /// <summary>A roll of these plans, held by nobody yet.</summary>
    public static Thing? Roll(WorksPlans plans)
    {
        if (DefDatabase<ThingDef>.GetNamedSilentFail("PhobosIndustry_WorksPlans") is not { } def) return null;
        Thing roll = ThingMaker.MakeThing(def);
        if (roll.TryGetComp<CompPhobosPlans>() is not { } comp) return null;
        comp.plans = plans;
        return roll;
    }
}
