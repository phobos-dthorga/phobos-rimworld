using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Health;
using Phobos.Framework.Interface;
using Phobos.Triage.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Medical.BroughtBack;

/// <summary>
/// A good doctor takes the stack out of a dead body and leaves the head on (SV169), so the body can be mended. About an hour where it lies. No dice: who may do it is asked before.
/// The stack comes out by Altered Carbon's own way.
/// </summary>
public sealed class JobDriver_PhobosTakeStackWithCare : JobDriver
{
    /// <summary>What a doctor learns from it, about as much as from an operation (authored).</summary>
    const float Learns = 175f;

    Corpse? Body => job.targetA.Thing as Corpse;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => NeuralStacks.In(Body?.InnerPawn) == null);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        yield return Toils_General.WaitWith(TargetIndex.A, PhobosReturnRulesDef.Current.carefulTicks, useProgressBar: true, maintainPosture: false, face: TargetIndex.A);
        Toil take = ToilMaker.MakeToil(nameof(JobDriver_PhobosTakeStackWithCare));
        take.initAction = Take;
        take.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return take;
    }

    void Take()
    {
        if (Body is not { InnerPawn: { } dead } body) return;
        Thing? stack = NeuralStacks.TakeOut(dead, Map, pawn.Position);
        pawn.skills?.Learn(SkillDefOf.Medicine, Learns);
        bool held = stack is { Spawned: true } && NeuralStacks.In(dead) == null && dead.health.hediffSet.HasHead && !body.Destroyed;
        if (Seen.WantsResult("medical.back-stack-out", held, body)) Seen.Result("medical.back-stack-out", held, body, dead.LabelShort + " by " + pawn.LabelShort + ", " + (stack?.LabelNoCount ?? "nothing"),
            values: new[] { new KeyValuePair<string, double>("medicine", Doctors.MedicineLevel(pawn)), new KeyValuePair<string, double>("couldMend", Gestators.Work && Gestators.CouldMend(body, null) ? 1 : 0) });
        if (stack == null)
        {
            Messages.Message("PhobosBack_CarefulFailed".Translate(dead.LabelShort.Named("DEAD")), body, MessageTypeDefOf.NegativeEvent);
            return;
        }
        GameComponent_PhobosReturns.Current?.TakenOut(body, stack);
    }
}

/// <summary>Takes the stacks out of those who are to come back, when somebody good enough is free.</summary>
public sealed class WorkGiver_PhobosStackWithCare : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    static List<Thing> Waiting(Pawn pawn) => GameComponent_PhobosReturns.Current?.ToTakeOut(pawn.Map) ?? NoThings;
    static readonly List<Thing> NoThings = new();

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => Waiting(pawn).Count == 0 || !GameComponent_PhobosReturns.GoodEnough(pawn);

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => Waiting(pawn);

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
        t is Corpse { Spawned: true } body && NeuralStacks.In(body.InnerPawn) != null && !body.IsForbidden(pawn) && pawn.CanReserve(body, 1, -1, null, forced);

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false) => JobMaker.MakeJob(BroughtBackDefOf.PhobosMedical_TakeStackWithCare, t);
}

/// <summary>Carries a promised body to the cold (SV170), and an empty one somebody is to wake in to a bed (SV173), by the game's own job and Altered Carbon's.</summary>
public sealed class WorkGiver_PhobosMovePromisedBody : WorkGiver_Scanner
{
    static readonly List<Thing> nothing = new();
    static JobDef? toBed;

    public override PathEndMode PathEndMode => PathEndMode.ClosestTouch;

    static List<Thing> Waiting(Pawn pawn) => GameComponent_PhobosReturns.Current?.ToCarry(pawn.Map) ?? nothing;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => Waiting(pawn).Count == 0;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => Waiting(pawn);

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (!t.Spawned || t.IsForbidden(pawn) || t.IsBurning() || !pawn.CanReserve(t, 1, -1, null, forced)) return null;
        if (t is Pawn empty)
        {
            toBed ??= DefDatabase<JobDef>.GetNamedSilentFail("AC_TakeEmptySleeve");
            if (toBed == null || empty.InBed() || RestUtility.FindBedFor(empty, pawn, checkSocialProperness: false) is not { } bed) return null;
            Job carry = JobMaker.MakeJob(toBed, empty, bed);
            carry.count = 1;
            return carry;
        }
        if (GameComponent_PhobosReturns.IsCold(t.Position, t.Map) || ColdPlaces.For(pawn, t) is not { IsValid: true } place) return null;
        return HaulAIUtility.HaulToCellStorageJob(pawn, t, place, fitInStoreCell: false);
    }
}

/// <summary>The same operation by the player's own order, on any dead body with a stack: the line is there and says why where this person can't.</summary>
public sealed class FloatMenuOptionProvider_PhobosStackWithCare : FloatMenuOptionProvider_PhobosColonistOrder
{
    protected override bool Multiselect => false;

    protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context)
    {
        if (clickedThing is not Corpse { Spawned: true } body || NeuralStacks.In(body.InnerPawn) is not { } stack || NeuralStacks.WhyNot != null) return null!;
        Pawn pawn = context.FirstSelectedPawn;
        NamedArgument dead = body.InnerPawn.LabelShort.Named("DEAD");
        FloatMenuOption No(string why) => new("PhobosBack_CannotCareful".Translate(dead, why.Named("REASON")), null);
        int needs = PhobosReturnRulesDef.Current.carefulMedicine;
        if (!NeuralStacks.Sound(stack)) return No("PhobosBack_NoNeck".Translate());
        if (pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor) || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)) return No("PhobosBack_NoDoctoring".Translate(pawn.LabelShort.Named("PAWN")));
        if (Doctors.MedicineLevel(pawn) < needs) return No("PhobosBack_NoSkill".Translate(needs.Named("LEVEL"), Doctors.MedicineLevel(pawn).Named("HAS")));
        if (!pawn.CanReserveAndReach(body, PathEndMode.Touch, Danger.Deadly, 1, -1, null, true)) return No("PhobosBack_NoWay".Translate());
        return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption("PhobosBack_Careful".Translate(dead), () =>
        {
            body.SetForbidden(false, warnOnFail: false);
            Job job = JobMaker.MakeJob(BroughtBackDefOf.PhobosMedical_TakeStackWithCare, body);
            job.playerForced = true;
            pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }, MenuOptionPriority.High), pawn, body);
    }
}
