using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Rules;
using Phobos.Industry.ScaleUp;
using RimWorld;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>
/// What a hall makes, as a day's sum reads it (D'thorga Industry 0.27.0; IN56): goods in, goods out, work, skill and power. Made from a recipe of a bench, or from a pilot plant's plans (0.31.0); the sum never
/// asks where it came from.
/// </summary>
public sealed class HallWork
{
    /// <summary>The recipe of a bench, or null for a works'.</summary>
    public RecipeDef? Recipe { get; }
    /// <summary>The works it is a run of, or null for a hall's.</summary>
    public WorksDesign? Design { get; }
    /// <summary>How many days at full work one run of a works takes; 0 for a hall's batch, whose work is its worth.</summary>
    public int Days { get; }
    /// <summary>What a batch gives, what it is for first.</summary>
    public IReadOnlyList<ThingDefCountClass> Products { get; }
    public ThingDef Makes => Products[0].thingDef;
    public int Count => Products[0].count;
    /// <summary>For each ingredient, the goods it could be.</summary>
    public IReadOnlyList<IReadOnlyList<HallNeed>> Ingredients { get; }
    public SkillDef Skill => Recipe?.workSkill ?? SkillDefOf.Crafting;
    /// <summary>What a working place draws, in watts: nothing where one of the benches that make it needs no power.</summary>
    public float WattsEach { get; }

    readonly HashSet<ThingDef> uses = new();

    internal HallWork(RecipeDef recipe, IEnumerable<ThingDef> benches)
    {
        Recipe = recipe;
        Products = recipe.products;
        var all = new List<IReadOnlyList<HallNeed>>();
        foreach (IngredientCount ingredient in recipe.ingredients)
        {
            var options = new List<HallNeed>();
            foreach (ThingDef good in ingredient.filter.AllowedThingDefs)
            {
                if (good.category != ThingCategory.Item || good.IsCorpse) continue;
                // As a bench is set when it is new: what a bill leaves out until it is asked for stays out here.
                if (!ingredient.IsFixedIngredient && (!recipe.fixedIngredientFilter.Allows(good) || recipe.defaultIngredientFilter is { } usual && !usual.Allows(good))) continue;
                int each = ingredient.CountRequiredOfFor(good, recipe);
                if (each <= 0) continue;
                options.Add(new HallNeed(good.defName, each, HallGoods.Worth(good), good.BaseMass));
                uses.Add(good);
            }
            all.Add(options);
        }
        Ingredients = all;
        WattsEach = benches.Select(static bench => bench.GetCompProperties<CompProperties_Power>()?.PowerConsumption ?? 0f).Select(static watts => Math.Max(0f, watts)).DefaultIfEmpty(0f).Min();
    }

    /// <summary>
    /// A works' run, by its plans (0.31.0; HM453): the shortest in which everything comes out in whole pieces, or near enough, so that what it takes and makes is what its plans say.
    /// </summary>
    internal HallWork(WorksDesign design)
    {
        Design = design;
        List<PlanPick> makes = design.Plans.makes.SelectMany(static good => good.picks).ToList();
        List<PlanGood> takes = design.Plans.takes.Where(static good => good.Usual != null).ToList();
        WorksRun run = ScaleUpRule.Run(makes.Select(design.Made).Concat(takes.Select(good => design.Taken(good, good.Usual!))).ToList());
        Days = run.Days;
        Products = makes.Select((pick, at) => new ThingDefCountClass(pick.thing, run.Pieces[at])).ToList();
        Ingredients = takes.Select(good => (IReadOnlyList<HallNeed>)good.picks.Select(pick =>
            new HallNeed(pick.thing.defName, (int)Math.Clamp(Math.Round(design.Taken(good, pick) * Days), 1.0, int.MaxValue / 4), HallGoods.Worth(pick.thing), pick.thing.BaseMass)).ToList()).ToList();
        uses.AddRange(takes.SelectMany(static good => good.picks).Select(static pick => pick.thing));
        if (design.Components > 0) uses.Add(ThingDefOf.ComponentIndustrial);
    }

    /// <summary>Whether a good could go into it, or mend it.</summary>
    public bool Uses(ThingDef good) => uses.Contains(good);

    /// <summary>What the goods are made of when a batch is made from these: null for one that is always made of the same.</summary>
    public ThingDef? StuffOf(ThingDef product, HallBatch batch)
    {
        if (!product.MadeFromStuff) return null;
        if (Recipe?.productHasIngredientStuff == true)
            foreach (HallNeed take in batch.Takes)
                if (DefDatabase<ThingDef>.GetNamedSilentFail(take.Good) is { IsStuff: true } stuff) return stuff;
        return GenStuff.DefaultStuffFor(product);
    }

    public double WorthOut(HallBatch batch) => Products.Sum(one => one.count * HallGoods.Worth(one.thingDef, StuffOf(one.thingDef, batch)));
    public double KilogramsOut(HallBatch batch) => Products.Sum(one => one.count * (double)HallGoods.Mass(one.thingDef, StuffOf(one.thingDef, batch)));

    /// <summary>What the work on one batch is worth (<see cref="OwnHallRule.WorkOn"/>), or for a works how many days it takes.</summary>
    public double WorkOn(HallBatch batch) => Recipe == null ? Days : OwnHallRule.WorkOn(WorthOut(batch), batch.Worth, Recipe.WorkAmountForStuff(StuffOf(Makes, batch)));

    /// <summary>Whether somebody is skilled enough for it.</summary>
    public bool Masters(Pawn pawn) => Recipe?.skillRequirements is not { Count: > 0 } asks || asks.TrueForAll(ask => pawn.skills?.GetSkill(ask.skill) is { TotallyDisabled: false } has && has.Level >= ask.minLevel);
    public bool HiredMaster(OwnHallFigures f) => Recipe?.skillRequirements is not { Count: > 0 } asks || asks.TrueForAll(ask => f.hiredSkill >= ask.minLevel);
    public string? SkillText => Recipe?.skillRequirements is not { Count: > 0 } asks ? null : asks.Select(static ask => ask.skill.LabelCap + " " + ask.minLevel).ToCommaList(useAnd: true);
}

/// <summary>
/// What the colony's halls can make (D'thorga Industry 0.27.0; IN57): the recipes of the benches whose goods are of a kind of hall's family. <b>Only what the colony could make at home</b>: the research for it is
/// done, and a bench for it can be built. So a hall is never a way round research.
/// </summary>
public static class HallGoods
{
    static Dictionary<PhobosGoodsFamilyDef, List<RecipeDef>>? byFamily;
    static readonly Dictionary<RecipeDef, List<ThingDef>> benches = new();
    static readonly Dictionary<RecipeDef, HallWork> works = new();

    public static double Worth(ThingDef good, ThingDef? stuff = null) => stuff == null ? good.BaseMarketValue : good.GetStatValueAbstract(StatDefOf.MarketValue, stuff);
    public static float Mass(ThingDef good, ThingDef? stuff = null) => stuff == null ? good.BaseMass : good.GetStatValueAbstract(StatDefOf.Mass, stuff);

    /// <summary>Whether a recipe is ordinary work at a bench: goods in, goods out, and nothing of a living body.</summary>
    static bool Ordinary(RecipeDef recipe) => recipe is { products.Count: > 0, ingredients.Count: > 0, specialProducts: null or { Count: 0 }, mechanitorOnlyRecipe: false, gestationCycles: 0, formingTicks: 0, mechResurrection: false,
            ignoreIngredientCountTakeEntireStacks: false }
        && !recipe.IsSurgery && recipe.products.TrueForAll(static one => one.count > 0 && one.thingDef is { } made && !made.IsCorpse && (made.category == ThingCategory.Item || made.Minifiable));

    static void Ensure()
    {
        if (byFamily != null) return;
        byFamily = new Dictionary<PhobosGoodsFamilyDef, List<RecipeDef>>();
        void At(RecipeDef recipe, ThingDef bench)
        {
            if (bench.category != ThingCategory.Building) return;
            if (!benches.TryGetValue(recipe, out List<ThingDef>? list)) benches[recipe] = list = new List<ThingDef>();
            if (!list.Contains(bench)) list.Add(bench);
        }
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            foreach (RecipeDef recipe in def.recipes ?? Enumerable.Empty<RecipeDef>()) At(recipe, def);
        foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
        {
            foreach (ThingDef bench in recipe.recipeUsers ?? Enumerable.Empty<ThingDef>()) At(recipe, bench);
            if (!benches.ContainsKey(recipe) || !Ordinary(recipe) || GoodsFamilies.FamilyOf(recipe.products[0].thingDef) is not { } family) continue;
            if (!byFamily.TryGetValue(family, out List<RecipeDef>? made)) byFamily[family] = made = new List<RecipeDef>();
            made.Add(recipe);
        }
        foreach (List<RecipeDef> made in byFamily.Values) made.SortBy(static recipe => recipe.products[0].thingDef.label, static recipe => recipe.products[0].count);
    }

    /// <summary>Everything a kind of hall could ever make, by name, known to the colony or not.</summary>
    public static IReadOnlyList<RecipeDef> Of(PhobosHallKindDef kind)
    {
        Ensure();
        return kind.family != null && byFamily!.TryGetValue(kind.family, out List<RecipeDef>? made) ? made : Array.Empty<RecipeDef>();
    }

    static IEnumerable<ThingDef> KnownBenches(RecipeDef recipe) => benches.TryGetValue(recipe, out List<ThingDef>? at) ? at.Where(static bench => bench.BuildableByPlayer && bench.IsResearchFinished) : Enumerable.Empty<ThingDef>();

    /// <summary>Whether the colony knows how to make it: its research is done, and a bench for it can be built.</summary>
    public static bool Known(RecipeDef recipe)
    {
        Ensure();
        return recipe.AvailableNow && KnownBenches(recipe).Any();
    }

    /// <summary>A recipe as a hall works at it. Kept until the game is loaded again or a new bench is known, which may need no power.</summary>
    public static HallWork Work(RecipeDef recipe)
    {
        Ensure();
        if (works.TryGetValue(recipe, out HallWork? work)) return work;
        return works[recipe] = new HallWork(recipe, KnownBenches(recipe));
    }

    /// <summary>Research was done or another game loaded: what a hall works at may have another bench now.</summary>
    public static void Forget() => works.Clear();
}
