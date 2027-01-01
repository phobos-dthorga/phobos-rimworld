using HarmonyLib;
using Phobos.Framework.Health;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Plants;

/// <summary>
/// A bone works' bill, with one tick more than the game's (Framework 0.1047.0; HM481): whether it takes the human dead, off on every new bill. It takes only enemies and those
/// of no side; the colony's own, guests and the dead of a side at peace go in by an order on that body.
/// </summary>
public class Bill_PhobosRender : Bill_Production
{
    bool humanDead;

    public Bill_PhobosRender() { }
    public Bill_PhobosRender(RecipeDef recipe, Precept_ThingStyle? precept = null) : base(recipe, precept) { }

    /// <summary>The tick. The game's own search for a body asks the bill's list by kind as well, so the kinds are let in there with it.</summary>
    public bool HumanDead
    {
        get => humanDead;
        set
        {
            humanDead = value;
            ingredientFilter.SetAllow(ThingCategoryDefOf.CorpsesHumanlike, value);
        }
    }

    public override bool IsFixedOrAllowedIngredient(Thing thing)
    {
        if (thing is not Corpse corpse || !Plants.HumanDead.IsPerson(corpse)) return base.IsFixedOrAllowedIngredient(thing);
        if (!humanDead || !Plants.HumanDead.Allowed || !DeadUseRule.ByBill(Plants.HumanDead.SideOf(corpse.InnerPawn))) return false;
        // "Clear all" and "Allow all" empty the list of kinds; the tick still stands.
        if (!ingredientFilter.Allows(thing.def)) ingredientFilter.SetAllow(ThingCategoryDefOf.CorpsesHumanlike, true);
        return true;
    }

    protected override Window GetBillDialog() => new Dialog_PhobosRenderBill(this, ((Thing)billStack.billGiver).Position);

    public override Bill Clone()
    {
        var copy = (Bill_PhobosRender)base.Clone();
        copy.humanDead = humanDead;
        return copy;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref humanDead, "phobosHumanDead");
    }
}

/// <summary>The bill's own window: the game's, with the tick under the list of bodies, and what it will mean beside it.</summary>
public class Dialog_PhobosRenderBill : Dialog_BillConfig
{
    const float Room = 128f;

    public Dialog_PhobosRenderBill(Bill_Production bill, IntVec3 billGiverPos) : base(bill, billGiverPos) { }

    protected override void DoIngredientConfigPane(float x, ref float y, float width, float height)
    {
        if (!HumanDead.Allowed || bill is not Bill_PhobosRender render)
        {
            base.DoIngredientConfigPane(x, ref y, width, height);
            return;
        }
        base.DoIngredientConfigPane(x, ref y, width, height - Room);
        var line = new Rect(x, y, width, 24f);
        bool on = render.HumanDead;
        Widgets.CheckboxLabeled(line, "PhobosHumanDead_Tick".Translate(), ref on);
        if (on != render.HumanDead) render.HumanDead = on;
        Text.Font = GameFont.Tiny;
        GUI.color = ColoredText.SubtleGrayColor;
        Widgets.Label(new Rect(x, line.yMax, width, Room - line.height), "PhobosHumanDead_TickMeans".Translate());
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        y += Room;
    }
}

/// <summary>Makes the bill of a works that takes the dead one of ours: the game chooses a bill's class by the recipe's own fields, and has no part of its own a recipe could name one by.</summary>
[HarmonyPatch(typeof(BillUtility), nameof(BillUtility.MakeNewBill))]
static class RenderBillPatch
{
    static void Postfix(RecipeDef recipe, Precept_ThingStyle precept, ref Bill __result)
    {
        if (recipe.Worker is IPhobosDeadRecipe && __result is not Bill_PhobosRender) __result = new Bill_PhobosRender(recipe, precept);
    }
}

/// <summary>The order on one body (HM482): right-click it with somebody chosen, and that person takes it to a bone works.</summary>
public class FloatMenuOptionProvider_PhobosLoadTheDead : FloatMenuOptionProvider_PhobosColonistOrder
{
    protected override bool Multiselect => false;

    protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context)
    {
        if (clickedThing is not Corpse corpse || !HumanDead.Allowed || !HumanDead.IsPerson(corpse)) return null!;
        List<IPhobosTakesTheDead> works = corpse.Map.listerBuildings.allBuildingsColonist.SelectMany(static one => one.AllComps).OfType<IPhobosTakesTheDead>().ToList();
        if (works.Count == 0) return null!;
        Pawn pawn = context.FirstSelectedPawn;
        NamedArgument dead = corpse.InnerPawn.LabelShort.Named("DEAD");
        FloatMenuOption No(string why) => new("PhobosHumanDead_Cannot".Translate(dead, why.Named("REASON")), null);
        if (PromisedBodies.For(corpse) is { } whom) return No("PhobosHumanDead_Promised".Translate(whom.Named("NAME")));
        if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)) return No("PhobosHumanDead_NoHands".Translate(pawn.LabelShort.Named("PAWN")));
        if (!pawn.CanReserveAndReach(corpse, PathEndMode.ClosestTouch, Danger.Deadly, 1, -1, null, true)) return No("PhobosHumanDead_NoWay".Translate());
        IPhobosTakesTheDead? to = works.Where(one => one.AllowsBills && !one.Parent.IsForbidden(pawn) && pawn.CanReserveAndReach(one.Parent, PathEndMode.InteractionCell, Danger.Deadly, 1, -1, null, true))
            .OrderBy(one => one.Parent.Position.DistanceToSquared(corpse.Position)).FirstOrDefault();
        if (to == null) return No("PhobosHumanDead_NoWorks".Translate());
        string means = (HumanDead.SideOf(corpse.InnerPawn) switch
        {
            DeadSide.Ours => "PhobosHumanDead_AskOurs",
            DeadSide.Guest or DeadSide.Peace => "PhobosHumanDead_AskPeace",
            _ => "PhobosHumanDead_AskOther",
        }).Translate(dead, pawn.LabelShort.Named("PAWN"));
        return new FloatMenuOption("PhobosHumanDead_Order".Translate(dead), () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(means, () =>
        {
            Job job = JobMaker.MakeJob(HumanDeadDefOf.PhobosFramework_LoadTheDead, corpse, to.Parent);
            job.count = 1;
            job.playerForced = true;
            pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }, destructive: true)));
    }
}

/// <summary>Lays aside what the dead wore and carried, takes the body to a works that takes them and loads it. One pair of hands: it is one body.</summary>
public class JobDriver_PhobosLoadTheDead : JobDriver
{
    const int LoadTicks = 240;

    Corpse? Body => job.GetTarget(TargetIndex.A).Thing as Corpse;
    IPhobosTakesTheDead? Works => (job.GetTarget(TargetIndex.B).Thing as ThingWithComps)?.AllComps.OfType<IPhobosTakesTheDead>().FirstOrDefault();

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed) && pawn.Reserve(job.targetB, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedNullOrForbidden(TargetIndex.B);
        this.FailOn(() => !HumanDead.Allowed);
        AddFinishAction(_ => PlantBooks.HandsLeft(job.GetTarget(TargetIndex.B).Thing?.TryGetComp<CompPhobosPlant>(), startTick));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch).FailOnDespawnedOrNull(TargetIndex.A);
        Toil aside = ToilMaker.MakeToil(nameof(JobDriver_PhobosLoadTheDead));
        aside.initAction = () => Body?.Strip(notifyFaction: false);
        aside.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return aside;
        yield return Toils_Haul.StartCarryThing(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.InteractionCell);
        yield return Toils_General.WaitWith(TargetIndex.B, LoadTicks, useProgressBar: true, maintainPosture: true);
        Toil load = ToilMaker.MakeToil(nameof(JobDriver_PhobosLoadTheDead));
        load.initAction = () =>
        {
            if (pawn.carryTracker.CarriedThing is not Corpse { InnerPawn: not null } corpse || Works is not { } works) return;
            if (!works.AllowsBills)
            {
                Messages.Message("PhobosHumanDead_Full".Translate(corpse.InnerPawn.LabelShort.Named("DEAD")), works.Parent, MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            works.LoadBody(pawn, corpse);
        };
        load.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return load;
    }
}
