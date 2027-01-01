using System.Collections.Generic;
using Phobos.Framework.Buildings;
using Phobos.Framework.Health;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>On a works that is fed raw food and bodies by a bill: the store they go into, and what they go in as.</summary>
public class CompProperties_PhobosFoodFeeder : CompProperties
{
    /// <summary>The store the food goes into, and the substance it goes in as: the protein of it.</summary>
    [NoTranslate] public string vessel = "", protein = "";
    /// <summary>With this many kilograms of protein waiting, no more is brought.</summary>
    public float enough = 2f;

    public CompProperties_PhobosFoodFeeder() => compClass = typeof(CompPhobosFoodFeeder);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (!typeof(Building_PhobosWorkTable).IsAssignableFrom(parentDef.thingClass))
            yield return parentDef.defName + ": a feeder is loaded by bills, so it is a " + typeof(Building_PhobosWorkTable).FullName;
        if (parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant is not { } plant)
        {
            yield return parentDef.defName + ": CompProperties_PhobosFoodFeeder is on no works";
            yield break;
        }
        if (plant.Vessel(vessel) is var at && (at < 0 || !plant.vessels[at].store)) yield return parentDef.defName + ": a feeder fills " + vessel + ", which is no store of its works";
        if (!plant.substances.Contains(protein)) yield return parentDef.defName + ": a feeder brings " + protein + ", which its works has not";
        if (enough <= 0f) yield return parentDef.defName + ": a feeder is full at nothing";
    }
}

/// <summary>
/// The feeding of a works that keeps something alive (Framework 0.1072.0; docs/development/machines-and-chemistry/fine-chemicals-medicines.md, FC82): a bill says which food
/// and which bodies, a hauler brings one, and it goes into the hopper as the protein in it, by <see cref="FoodFeedRule"/>. Flesh goes twice as far as grain or greens, and how
/// rotten it is makes no difference. The human dead follow the same rules as in a bone works (<see cref="HumanDead"/>): nobody is asked twice. It saves nothing; what is
/// waiting is in the works' own store.
/// </summary>
public class CompPhobosFoodFeeder : ThingComp, IPhobosBillGate, IPhobosTakesTheDead
{
    [Unsaved]
    CompPhobosPlant? plant;

    CompProperties_PhobosFoodFeeder Props => (CompProperties_PhobosFoodFeeder)props;
    CompPhobosPlant? Plant => plant ??= parent.GetComp<CompPhobosPlant>();

    /// <summary>The kilograms of protein already waiting in the hopper.</summary>
    double Waiting
    {
        get
        {
            if (Plant?.Run is not { } run) return 0;
            int at = run.Spec.Vessel(Props.vessel);
            return at < 0 ? 0 : run.Stock(at, run.SubstanceOf(Props.protein)).held;
        }
    }

    public ThingWithComps Parent => parent;

    public bool AllowsBills => Plant?.Run is { Stopped: false } && Waiting < Props.enough;

    /// <summary>So much protein goes into the hopper.</summary>
    void Put(Pawn loader, double kilograms, string label, string kind)
    {
        if (kilograms <= 0 || Plant?.Run is not { } run) return;
        int at = run.Spec.Vessel(Props.vessel);
        if (at < 0) return;
        run.Put(at, run.SubstanceOf(Props.protein), kilograms, new Passage(StreamRoute.Hands, kind));
        if (Seen.Wants("chemistry.feeder", parent, "loaded"))
            Seen.Note("chemistry.feeder", parent, label, "loaded", new[]
            {
                new KeyValuePair<string, double>("protein", kilograms), new KeyValuePair<string, double>("waiting", Waiting),
            });
    }

    /// <summary>A body brought by an order goes in whole and is gone: its protein is what is left of it once water, fat and bone are out.</summary>
    public void LoadBody(Pawn loader, Corpse corpse)
    {
        Loaded body = Weigh(corpse, parent.Map);
        corpse.Destroy();
        TakeIn(loader, body);
    }

    /// <summary>What went in: its protein, who it was, and what to call it.</summary>
    internal readonly record struct Loaded(double Protein, string Label, string Kind, DeadPerson? Person);

    /// <summary>
    /// Weighs what a bill is about to use up, while there is still some of it. A body is weighed as a bone works weighs one, and what it wore and carried is laid down beside
    /// it first; anything else is weighed as raw food, by the nutrition of the stack being used up, with flesh going twice as far as grain or greens.
    /// </summary>
    internal static Loaded Weigh(Thing thing, Map map)
    {
        if (thing is not Corpse { InnerPawn: not null } corpse)
        {
            float nutrition = thing.def.GetStatValueAbstract(StatDefOf.Nutrition) * thing.stackCount;
            bool meat = thing.def.ingestible is { } food && (food.foodType & (FoodTypeFlags.Meat | FoodTypeFlags.Corpse)) != 0;
            return new Loaded(FoodFeedRule.OfFood(nutrition, meat), thing.LabelShortCap, thing.def.defName, null);
        }
        bool person = HumanDead.IsPerson(corpse);
        if (person)
        {
            NeuralStacks.KeepFrom(corpse.InnerPawn, map, corpse.PositionHeld, "fermenter");
            corpse.Strip(notifyFaction: false);
        }
        else corpse.InnerPawn.inventory?.DropAllNearPawn(corpse.PositionHeld);
        BodyParts parts = CompPhobosRenderer.Parts(corpse);
        return new Loaded(FoodFeedRule.OfBody(parts.Leavings), corpse.LabelShort, corpse.InnerPawn.def.defName, person ? new DeadPerson(corpse.InnerPawn, map) : null);
    }

    internal void TakeIn(Pawn loader, in Loaded body)
    {
        Put(loader, body.Protein, body.Label, body.Kind);
        if (body.Person is { } dead) HumanDead.WentIn(loader, parent, dead);
    }

    public override string CompInspectStringExtra() =>
        parent.Spawned && Waiting >= Props.enough ? "PhobosFoodFeeder_Enough".Translate((Mathf.Round((float)Waiting * 10f) / 10f).Named("KILOGRAMS")).Resolve() : "";
}

/// <summary>
/// Loading food or a body into a works that keeps something alive. As in a bone works, the game hands a recipe its ingredients one at a time and only then says who did it,
/// so a body is weighed at the first, while there is still one, and goes in at the second; food needs no such care.
/// </summary>
public class RecipeWorker_PhobosFeed : RecipeWorker, IPhobosDeadRecipe
{
    readonly List<CompPhobosFoodFeeder.Loaded> weighed = new();

    public override void ConsumeIngredient(Thing ingredient, RecipeDef recipe, Map map)
    {
        weighed.Add(CompPhobosFoodFeeder.Weigh(ingredient, map));
        base.ConsumeIngredient(ingredient, recipe, map);
    }

    public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
    {
        base.Notify_IterationCompleted(billDoer, ingredients);
        CompPhobosFoodFeeder? feeder = (billDoer.CurJob?.GetTarget(Verse.AI.TargetIndex.A).Thing as ThingWithComps)?.GetComp<CompPhobosFoodFeeder>();
        foreach (CompPhobosFoodFeeder.Loaded went in weighed) feeder?.TakeIn(billDoer, went);
        weighed.Clear();
    }
}
