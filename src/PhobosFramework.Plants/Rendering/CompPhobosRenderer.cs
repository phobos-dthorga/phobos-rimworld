using System.Collections.Generic;
using Phobos.Framework.Buildings;
using Phobos.Framework.Health;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>How much of an animal is fat and bone, on its race's Def (Framework 0.1046.0): for one fatter or leaner than <see cref="BodyRule.UsualFat"/>. Shares by weight.</summary>
public class PhobosBodyExtension : DefModExtension
{
    public float fat = (float)BodyRule.UsualFat, bone = (float)BodyRule.UsualBone;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (fat is < 0f or > 0.6f || bone is < 0f or > 0.3f) yield return "a body that is more than 60 parts in 100 fat, or 30 bone";
    }
}

/// <summary>On a plant that cooks bodies down: the store they are loaded into, and what each part of one goes in as.</summary>
public class CompProperties_PhobosRenderer : CompProperties
{
    [NoTranslate] public string vessel = "", tallow = "", bone = "", water = "", leavings = "";
    /// <summary>With this many kilograms waiting, no more are loaded.</summary>
    public float enough = 500f;

    public CompProperties_PhobosRenderer() => compClass = typeof(CompPhobosRenderer);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (!typeof(Building_PhobosWorkTable).IsAssignableFrom(parentDef.thingClass)) yield return parentDef.defName + ": a renderer is loaded by bills, so it is a " + typeof(Building_PhobosWorkTable).FullName;
        if (parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant is not { } plant || plant.Vessel(vessel) is not (>= 0 and var at) || !plant.vessels[at].store
            || !plant.substances.Contains(tallow) || !plant.substances.Contains(bone) || !plant.substances.Contains(water) || !plant.substances.Contains(leavings))
            yield return parentDef.defName + ": CompProperties_PhobosRenderer names no store of the building's plant, or a substance it has not";
    }
}

/// <summary>
/// The loading of a bone works (Framework 0.1046.0; docs/development/machines-and-chemistry/works-grim-side.md, HM470 to HM473): a bill says which bodies, a hauler brings one,
/// and it goes in as its fat, bone, water and dry rest; from there the plant's own steps run it. It saves nothing: what is loaded is in the plant's store.
/// </summary>
public class CompPhobosRenderer : ThingComp, IPhobosBillGate, IPhobosTakesTheDead
{
    [Unsaved]
    CompPhobosPlant? plant;

    CompProperties_PhobosRenderer Props => (CompProperties_PhobosRenderer)props;
    CompPhobosPlant? Plant => plant ??= parent.GetComp<CompPhobosPlant>();

    double Waiting
    {
        get
        {
            if (Plant?.Run is not { } run) return 0;
            int at = run.Spec.Vessel(Props.vessel);
            double all = 0;
            foreach (string part in new[] { Props.tallow, Props.bone, Props.water, Props.leavings }) all += run.Stock(at, run.SubstanceOf(part)).held;
            return all;
        }
    }

    public ThingWithComps Parent => parent;

    public bool AllowsBills => Plant?.Run is { Stopped: false } && Waiting < Props.enough;

    /// <summary>A body goes in, whole: what it is made of, by its kind and its state.</summary>
    public void Load(Pawn loader, in BodyParts parts, string label, string kind)
    {
        if (Plant?.Run is not { } run) return;
        int at = run.Spec.Vessel(Props.vessel);
        var by = new Passage(StreamRoute.Hands, kind);
        void In(string substance, double kilograms)
        {
            if (kilograms > 0) run.Put(at, run.SubstanceOf(substance), kilograms, by);
        }
        In(Props.tallow, parts.Tallow);
        In(Props.bone, parts.Bone);
        In(Props.water, parts.Water);
        In(Props.leavings, parts.Leavings);
        if (Seen.Wants("chemistry.renderer", parent, "loaded"))
            Seen.Note("chemistry.renderer", parent, label, "loaded", new[]
            {
                new KeyValuePair<string, double>("kilograms", parts.All), new KeyValuePair<string, double>("tallow", parts.Tallow), new KeyValuePair<string, double>("bone", parts.Bone),
                new KeyValuePair<string, double>("waiting", Waiting),
            });
    }

    /// <summary>A body brought by an order goes in whole and is gone (Framework 0.1047.0).</summary>
    public void LoadBody(Pawn loader, Corpse corpse)
    {
        Loaded body = Weigh(corpse, parent.Map);
        corpse.Destroy();
        TakeIn(loader, body);
    }

    /// <summary>A body as it went in: what it came apart into, and who it was, where it was a person.</summary>
    internal readonly record struct Loaded(BodyParts Parts, string Label, string Kind, DeadPerson? Person);

    /// <summary>Weighs a body while there is still one. What it wore and carried is laid down beside it first.</summary>
    internal static Loaded Weigh(Corpse corpse, Map map)
    {
        bool person = HumanDead.IsPerson(corpse);
        // A mind kept in the neck is somebody, not bone: it is laid beside the works (Framework 0.1060.0).
        if (person) NeuralStacks.KeepFrom(corpse.InnerPawn, map, corpse.PositionHeld, "bone works");
        if (person) corpse.Strip(notifyFaction: false);
        // What a pack animal carried is not cooked with it.
        else corpse.InnerPawn.inventory?.DropAllNearPawn(corpse.PositionHeld);
        return new Loaded(Parts(corpse), corpse.LabelShort, corpse.InnerPawn.def.defName, person ? new DeadPerson(corpse.InnerPawn, map) : null);
    }

    internal void TakeIn(Pawn loader, in Loaded body)
    {
        Load(loader, body.Parts, body.Label, body.Kind);
        if (body.Person is { } dead) HumanDead.WentIn(loader, parent, dead);
    }

    public override string CompInspectStringExtra() =>
        parent.Spawned && Waiting >= Props.enough ? "PhobosRenderer_Enough".Translate(Mathf.RoundToInt((float)Waiting).Named("KILOGRAMS")).Resolve() : "";

    /// <summary>What a body comes apart into: by its race's own figures where it has them, else as an insect or a lean animal.</summary>
    public static BodyParts Parts(Corpse corpse)
    {
        Pawn dead = corpse.InnerPawn;
        bool insect = dead.RaceProps.FleshType == FleshTypeDefOf.Insectoid, dried = corpse.CurRotDrawMode == RotDrawMode.Dessicated;
        double fat = insect ? BodyRule.InsectFat : BodyRule.UsualFat, bone = insect ? BodyRule.InsectBone : BodyRule.UsualBone;
        if (dead.def.GetModExtension<PhobosBodyExtension>() is { } own) (fat, bone) = (own.fat, own.bone);
        return BodyRule.Of(dead.GetStatValue(StatDefOf.Mass), fat, bone, dried);
    }
}

/// <summary>
/// Loading a body into a bone works. The game hands a recipe its ingredients one at a time as it uses them up, and only then says who did it: so the body is weighed at the first,
/// while there is still one, and goes in at the second. One recipe worker serves every works, and both happen in one call, so what is weighed is always the body just loaded.
/// </summary>
public class RecipeWorker_PhobosRender : RecipeWorker, IPhobosDeadRecipe
{
    readonly List<CompPhobosRenderer.Loaded> weighed = new();

    public override void ConsumeIngredient(Thing ingredient, RecipeDef recipe, Map map)
    {
        if (ingredient is Corpse { InnerPawn: not null } corpse) weighed.Add(CompPhobosRenderer.Weigh(corpse, map));
        base.ConsumeIngredient(ingredient, recipe, map);
    }

    public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
    {
        base.Notify_IterationCompleted(billDoer, ingredients);
        CompPhobosRenderer? renderer = (billDoer.CurJob?.GetTarget(Verse.AI.TargetIndex.A).Thing as ThingWithComps)?.GetComp<CompPhobosRenderer>();
        foreach (CompPhobosRenderer.Loaded body in weighed) renderer?.TakeIn(billDoer, body);
        weighed.Clear();
    }
}
