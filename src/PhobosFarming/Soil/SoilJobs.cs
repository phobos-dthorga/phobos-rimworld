using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Soil;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Farming;

[DefOf]
public static class SoilJobDefOf
{
    public static JobDef PhobosFarming_SpreadOnField = null!;
    public static JobDef PhobosFarming_TestSoil = null!;
    public static ReservationLayerDef PhobosFarming_SoilCare = null!;

    static SoilJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SoilJobDefOf));
}

/// <summary>
/// Growing work on a field's soil. The spots are held in a layer of their own, so nobody sowing or cutting there is in the way. It is done on a paddock machines alone
/// work too: no machine of ours spreads or tests yet, and the player's button asked for it.
/// </summary>
public abstract class WorkGiver_PhobosSoil : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.OnCell;

    public override ReservationLayerDef GetReservationLayer(Pawn pawn, LocalTargetInfo target) => SoilJobDefOf.PhobosFarming_SoilCare;

    protected static IEnumerable<(Zone_Growing zone, FieldSoil soil)> Fields(Map map)
    {
        List<Zone> zones = map.zoneManager.AllZones;
        for (int i = 0; i < zones.Count; i++)
        {
            if (zones[i] is Zone_Growing growing && !growing.ContainsStaticFire && SoilCare.Field(growing) is { } soil) yield return (growing, soil);
        }
    }

    // Not skipped with the soil rules off (Farming 0.14.0): a mulched field still wants its mulch; with them off, only fields somebody ordered mulched have a record.
    public override bool ShouldSkip(Pawn pawn, bool forced = false) => pawn.Map == null || !PotentialWorkCellsGlobal(pawn).Any();

    protected static bool CanHold(Pawn pawn, IntVec3 spot, bool forced) =>
        !spot.IsForbidden(pawn) && pawn.CanReserve(spot, 1, -1, SoilJobDefOf.PhobosFarming_SoilCare, forced);

    // The last "where is the nearest" answer, good for one tick: a scan asks for every block of a field, and the answer does not depend on the block.
    static Pawn? askedPawn;
    static ThingDef? askedDef;
    static int askedTick = -1, askedUnits;
    static Thing? askedStack;

    /// <summary>The nearest stack this person may take, of at least so many units.</summary>
    protected static Thing? Nearest(Pawn pawn, ThingDef what, int units)
    {
        int now = Find.TickManager.TicksGame;
        if (pawn == askedPawn && what == askedDef && units == askedUnits && now == askedTick && askedStack is not { Destroyed: true }) return askedStack;
        askedPawn = pawn;
        askedDef = what;
        askedTick = now;
        askedUnits = units;
        return askedStack = GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(what), PathEndMode.ClosestTouch, TraverseParms.For(pawn), 9999f,
            t => t.stackCount >= units && !t.IsForbidden(pawn) && pawn.CanReserve(t, 10, units));
    }
}

/// <summary>Spreads urea, lime, potash or mulch over a field, block by block.</summary>
public class WorkGiver_PhobosSpreadOnField : WorkGiver_PhobosSoil
{
    /// <summary>How many blocks one walk does at most. Authored [A]: about a day's sowing for one pair of hands, so others join in on a large field.</summary>
    const int BlocksAWalk = 16;

    public override IEnumerable<IntVec3> PotentialWorkCellsGlobal(Pawn pawn)
    {
        foreach ((Zone_Growing zone, FieldSoil soil) in Fields(pawn.Map))
        {
            if (SoilCare.WorkOn(zone, soil) is not { } work) continue;
            foreach (FieldBlocks.Block block in SoilCare.Left(zone, soil, work)) yield return block.Spot;
        }
    }

    public override bool HasJobOnCell(Pawn pawn, IntVec3 cell, bool forced = false) => Ready(pawn, cell, forced, out _, out _, out _, out _);

    static bool Ready(Pawn pawn, IntVec3 cell, bool forced, out Zone_Growing zone, out FieldSoil soil, out SpreadWork work, out Thing? stack)
    {
        zone = null!;
        work = null!;
        stack = null;
        soil = SoilCare.At(pawn.Map, cell, out Zone_Growing? field)!;
        if (soil == null || field == null || SoilCare.WorkOn(field, soil) is not { what: { } what } wanted) return false;
        zone = field;
        work = wanted;
        if (soil.BlocksOf(field, field.Map).At(cell) is not { } block || block.Spot != cell || wanted.done.Contains(block.Key) || !CanHold(pawn, cell, forced)) return false;
        int units = Units(SoilCare.KilogramsFor(block, wanted), soil, what);
        if (units == 0) return true;
        stack = Nearest(pawn, what, units);
        if (stack != null) return true;
        JobFailReason.Is("PhobosFarming_NoneToSpread".Translate(what.label.Named("GOODS")).Resolve());
        return false;
    }

    public override Job? JobOnCell(Pawn pawn, IntVec3 cell, bool forced = false)
    {
        if (!Ready(pawn, cell, forced, out Zone_Growing zone, out FieldSoil soil, out SpreadWork work, out Thing? stack)) return null;
        ThingDef what = work.what!;
        Job job = JobMaker.MakeJob(SoilJobDefOf.PhobosFarming_SpreadOnField, cell);
        job.targetQueueA = new List<LocalTargetInfo>();
        float wanted = 0f;
        int most = stack == null ? 0 : Mathf.Min(stack.stackCount, pawn.carryTracker.MaxStackSpaceEver(what));
        // Each block from the one before it, so the walk goes up and down the field and not across it.
        List<FieldBlocks.Block> left = SoilCare.Left(zone, soil, work).Where(b => CanHold(pawn, b.Spot, forced)).ToList();
        IntVec3 from = cell;
        while (left.Count > 0 && job.targetQueueA.Count < BlocksAWalk)
        {
            FieldBlocks.Block next = left.MinBy(b => b.Spot.DistanceToSquared(from))!;
            float then = wanted + SoilCare.KilogramsFor(next, work);
            if (Units(then, soil, what) > most) break;
            wanted = then;
            job.targetQueueA.Add(next.Spot);
            from = next.Spot;
            left.Remove(next);
        }
        if (job.targetQueueA.Count == 0) return null;
        job.count = Units(wanted, soil, what);
        if (job.count > 0) job.targetB = stack;
        return job;
    }

    static int Units(float kilograms, FieldSoil soil, ThingDef what) => SoilCare.UnitsFor(kilograms, soil.Opened(what), what);
}

/// <summary>Fetches what is to be spread, then walks from block to block throwing it over the squares around.</summary>
public class JobDriver_PhobosSpreadOnField : JobDriver
{
    const TargetIndex Spot = TargetIndex.A, Goods = TargetIndex.B;
    /// <summary>The work in one block, at a colonist's ordinary speed with plants, ticks. Authored [A]: less than sowing one square, as throwing is quick.</summary>
    const float WorkPerBlock = 150f;
    /// <summary>What sowing teaches in a tick.</summary>
    const float ExperiencePerTick = 0.085f;
    const int PuffTicks = 18;

    static readonly Color Dust = new(0.93f, 0.92f, 0.88f);

    float done;

    FieldSoil? Soil(out Zone_Growing? zone) => SoilCare.At(Map, TargetA.Cell, out zone);

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        if (job.count > 0 && job.GetTarget(Goods).HasThing && !pawn.Reserve(job.GetTarget(Goods), job, 10, job.count, null, errorOnFailed)) return false;
        pawn.ReserveAsManyAsPossible(job.GetTargetQueue(Spot), job, 1, -1, SoilJobDefOf.PhobosFarming_SoilCare);
        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        if (job.count > 0)
        {
            yield return Toils_Goto.GotoThing(Goods, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(Goods).FailOnSomeonePhysicallyInteracting(Goods);
            yield return Toils_Haul.StartCarryThing(Goods, putRemainderInQueue: false, subtractNumTakenFromJobCount: false);
        }
        Toil next = ToilMaker.MakeToil("PhobosNextBlock");
        next.initAction = () =>
        {
            List<LocalTargetInfo> queue = job.GetTargetQueue(Spot);
            if (queue.NullOrEmpty())
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }
            job.SetTarget(Spot, queue[0]);
            queue.RemoveAt(0);
            done = 0f;
            if (Soil(out _) is { } soil) soil.heldUntil = Find.TickManager.TicksGame + GenDate.TicksPerHour;
        };
        next.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return next;

        yield return Toils_Goto.GotoCell(Spot, PathEndMode.OnCell).FailOn(() => !StillWanted());

        Toil spread = ToilMaker.MakeToil("PhobosSpread");
        spread.tickIntervalAction = delta =>
        {
            pawn.skills?.Learn(SkillDefOf.Plants, ExperiencePerTick * delta);
            done += pawn.GetStatValue(StatDefOf.PlantWorkSpeed) * delta;
            if (pawn.IsHashIntervalTick(PuffTicks, delta)) FleckMaker.ThrowDustPuff(pawn.DrawPos + Rand.InsideUnitCircleVec3 * 1.2f, Map, 0.7f);
            if (done >= WorkPerBlock) ReadyForNextToil();
        };
        spread.defaultCompleteMode = ToilCompleteMode.Never;
        spread.activeSkill = () => SkillDefOf.Plants;
        spread.FailOn(() => !StillWanted());
        spread.WithProgressBar(Spot, () => done / WorkPerBlock);
        spread.PlaySustainerOrSound(() => SoundDefOf.Interact_Sow);
        yield return spread;

        Toil finish = ToilMaker.MakeToil("PhobosSpreadDone");
        finish.initAction = () =>
        {
            if (Soil(out Zone_Growing? zone) is not { work: { } work } soil || soil.BlocksOf(zone!, Map).At(TargetA.Cell) is not { } block
                || !SoilCare.SpreadBlock(pawn, zone!, soil, work, block)) EndJobWith(JobCondition.Incompletable);
        };
        finish.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return finish;
        yield return Toils_Jump.Jump(next);
    }

    bool StillWanted() => Soil(out Zone_Growing? zone) is { work: { what: { } what } work } soil && !work.done.Contains(FieldBlocks.Key(TargetA.Cell))
        && (pawn.carryTracker.CarriedThing?.def == what || soil.Opened(what) > 0f);

    public override string GetReport() => SoilCare.At(Map, TargetA.Cell, out Zone_Growing? zone) is { work.what: { } what } && zone != null
        ? "PhobosFarming_SpreadingReport".Translate(what.label.Named("GOODS"), zone.label.Named("ZONE")).Resolve() : base.GetReport();
}

/// <summary>Tests a field's soil with a kit.</summary>
public class WorkGiver_PhobosTestSoil : WorkGiver_PhobosSoil
{
    /// <summary>How many places a sample is taken from. Authored [A].</summary>
    const int Samples = 4;

    public override IEnumerable<IntVec3> PotentialWorkCellsGlobal(Pawn pawn)
    {
        foreach ((Zone_Growing zone, FieldSoil soil) in Fields(pawn.Map))
        {
            if (SoilCare.WantsTest(soil) && Places(zone, soil).FirstOrDefault() is { } first) yield return first.Spot;
        }
    }

    static IEnumerable<FieldBlocks.Block> Places(Zone_Growing zone, FieldSoil soil) => soil.BlocksOf(zone, zone.Map).All.Where(b => b.Spot.IsValid);

    public override bool HasJobOnCell(Pawn pawn, IntVec3 cell, bool forced = false)
    {
        if (SoilCare.At(pawn.Map, cell, out _) is not { } soil || !SoilCare.WantsTest(soil) || !CanHold(pawn, cell, forced)) return false;
        if (Nearest(pawn, SoilDefOf.PhobosSoilTestKit, 1) != null) return true;
        JobFailReason.Is("PhobosFarming_NoKit".Translate().Resolve());
        return false;
    }

    public override Job? JobOnCell(Pawn pawn, IntVec3 cell, bool forced = false)
    {
        if (!HasJobOnCell(pawn, cell, forced) || SoilCare.At(pawn.Map, cell, out Zone_Growing? zone) is not { } soil) return null;
        Job job = JobMaker.MakeJob(SoilJobDefOf.PhobosFarming_TestSoil, cell, Nearest(pawn, SoilDefOf.PhobosSoilTestKit, 1));
        job.count = 1;
        // Places spread over the whole field, evenly through its list of blocks.
        List<FieldBlocks.Block> places = Places(zone!, soil).ToList();
        int samples = Mathf.Min(Samples, places.Count);
        job.targetQueueA = Enumerable.Range(0, samples).Select(i => (LocalTargetInfo)places[i * places.Count / samples].Spot).ToList();
        return job;
    }
}

/// <summary>Fetches a kit, takes a little soil from a few places, shakes it up with the reagents and reads the colours.</summary>
public class JobDriver_PhobosTestSoil : JobDriver
{
    const TargetIndex Spot = TargetIndex.A, Kit = TargetIndex.B;
    /// <summary>Digging one sample, and reading the colours at the end, ticks. Authored [A].</summary>
    const int SampleTicks = 100, ReadTicks = 420;
    /// <summary>What testing takes off a kit: its reagents last twenty tests. Authored [A].</summary>
    const int TestsInAKit = 20;

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(TargetA, job, 1, -1, SoilJobDefOf.PhobosFarming_SoilCare, errorOnFailed) && pawn.Reserve(job.GetTarget(Kit), job, 10, 1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        IntVec3 field = TargetA.Cell;
        bool Wanted() => SoilCare.At(Map, field, out _) is { } soil && SoilCare.WantsTest(soil);

        yield return Toils_Goto.GotoThing(Kit, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(Kit).FailOnSomeonePhysicallyInteracting(Kit);
        yield return Toils_Haul.StartCarryThing(Kit);

        Toil next = ToilMaker.MakeToil("PhobosNextSample");
        Toil read = Toils_General.Wait(ReadTicks).WithProgressBarToilDelay(Spot).FailOn(() => !Wanted());
        next.initAction = () =>
        {
            List<LocalTargetInfo> queue = job.GetTargetQueue(Spot);
            if (queue.NullOrEmpty())
            {
                JumpToToil(read);
                return;
            }
            job.SetTarget(Spot, queue[0]);
            queue.RemoveAt(0);
        };
        next.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return next;
        yield return Toils_Goto.GotoCell(Spot, PathEndMode.OnCell).FailOn(() => !Wanted());
        yield return Toils_General.Wait(SampleTicks).WithEffect(() => EffecterDefOf.ConstructDirt, Spot).FailOn(() => !Wanted());
        yield return Toils_Jump.Jump(next);

        yield return read;
        Toil write = ToilMaker.MakeToil("PhobosSoilTested");
        write.initAction = () =>
        {
            if (SoilCare.At(Map, field, out Zone_Growing? zone) is not { } soil) return;
            SoilCare.Tested(pawn, zone!, soil);
            pawn.skills?.Learn(SkillDefOf.Plants, 120f);
            if (pawn.carryTracker.CarriedThing is not { } kit || kit.def != SoilDefOf.PhobosSoilTestKit) return;
            kit.HitPoints -= Mathf.Max(1, kit.MaxHitPoints / TestsInAKit);
            if (kit.HitPoints > 0) return;
            kit.Destroy();
            Messages.Message("PhobosFarming_KitUsedUp".Translate(pawn.LabelShort.Named("PAWN")).Resolve(), pawn, MessageTypeDefOf.NeutralEvent, historical: false);
        };
        write.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return write;
    }
}
