using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Machines;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Insides;

// Framework 0.723.0 (docs/development/walk-in-machines.md, WR1, WR9 and WR10): going into a walk-in machine, coming out, and its large
// repairs, done by a team inside at its work points. Routine work stays at the hatch, by the builders' own jobs (MachineService).

/// <summary>
/// Goes into a machine's inside (target A, the machine): walks to it, waits at its hatch, and comes through at the inside's way out.
/// Stops if the machine goes, burns, or fills before they reach it.
/// </summary>
public class JobDriver_PhobosEnterWalkIn : JobDriver
{
    ThingWithComps Machine => (ThingWithComps)job.GetTarget(TargetIndex.A).Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => WalkIns.Of(Machine) is not { } comp || WalkIns.EnterRefusal(comp, 0) != null);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil wait = Toils_General.Wait(WalkIns.PassTicks, TargetIndex.A);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        yield return wait;
        yield return new Toil
        {
            initAction = () =>
            {
                // Held here, not read from the job: going through despawns the pawn, which ends this job (as the cabins' way in).
                ThingWithComps machine = Machine;
                if (WalkIns.Of(machine) is not { } comp) return;
                // Several may walk up together: the last ones find it full at the hatch.
                if (WalkIns.EnterRefusal(comp) is string full)
                {
                    Messages.Message("PhobosWalkIn_CannotEnter".Translate(machine.LabelShort.Named("MACHINE"), full.Named("REASON")), machine,
                        MessageTypeDefOf.RejectInput, historical: false);
                    return;
                }
                if (WalkIns.Open(comp) is not { } inside || WalkIns.WayOut(inside) is not { } wayOut)
                {
                    Messages.Message("PhobosWalkIn_CouldNotOpen".Translate(machine.LabelShort.Named("MACHINE")), machine, MessageTypeDefOf.RejectInput, historical: false);
                    return;
                }
                if (!InsidePassage.Move(pawn, inside, wayOut.Position, machine)) return;
                WalkIns.LockOutIfWanted(comp);
                Seen.Note("walk-in.entered", machine);
            },
            defaultCompleteMode = ToilCompleteMode.Instant,
        };
    }
}

/// <summary>Leaves a machine's inside by its way out (target A) and comes out beside the machine.</summary>
public class JobDriver_PhobosLeaveWalkIn : JobDriver
{
    Building_PhobosWalkInWayOut WayOut => (Building_PhobosWalkInWayOut)job.GetTarget(TargetIndex.A).Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => WalkIns.LeaveRefusal(WayOut) != null);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);
        Toil wait = Toils_General.Wait(WalkIns.PassTicks, TargetIndex.A);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        yield return wait;
        yield return new Toil
        {
            initAction = () =>
            {
                ThingWithComps machine = WayOut.Machine!; // held before the move ends the job, as on the way in
                if (!InsidePassage.Move(pawn, machine.Map, InsidePassage.Beside(machine), machine)) return;
                Seen.Note("walk-in.left", machine);
            },
            defaultCompleteMode = ToilCompleteMode.Instant,
        };
    }
}

/// <summary>
/// Works on the machine's large repair at one of its work points inside (target A, the point), at the colonist's construction speed, as the
/// builders finish a frame. One colonist at each point; everyone inside adds to the one figure the machine's service keeps (WR10).
/// </summary>
public class JobDriver_PhobosWalkInRepair : JobDriver
{
    /// <summary>The game's own multiplier from construction speed to frame work each tick (JobDriver_ConstructFinishFrame), as the hatch's.</summary>
    const float WorkPerSpeed = 1.7f;
    /// <summary>Construction experience a tick of this work gives, as the game's frame work does.</summary>
    const float LearnPerTick = 0.25f;

    /// <summary>The repair finished this job: the service is done then, and that is no failure.</summary>
    bool finished;

    /// <summary>The machine whose inside the colonist works in, and the map it was found for: a cache, worked out again when the map changes.</summary>
    CompPhobosWalkIn? machine;
    Map? machineFor;

    /// <summary>
    /// The machine whose inside this is, kept on the job (fault-read 16 Dec 2026, A14): the repair asks for it every tick, and finding it is a
    /// search of the inside's things for its way out.
    /// </summary>
    CompPhobosWalkIn? Machine
    {
        get
        {
            Map map = pawn.Map;
            if (map != machineFor)
            {
                machine = WalkIns.InsideOf(map);
                machineFor = map;
            }
            return machine;
        }
    }

    MachineService? Service => Machine?.Service;

    // One at each work point: the point is where one person stands, so the points say how many hands (WR10).
    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);

    bool AnotherAtIt()
    {
        foreach (Pawn other in pawn.Map.mapPawns.AllPawnsSpawned)
        {
            if (other != pawn && other.CurJobDef == job.def) return true;
        }
        return false;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        // Another finished it: the service is done, and that is no failure of this one's either.
        this.FailOn(() => !finished && Service is not { InsideReady: true });
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil work = ToilMaker.MakeToil("PhobosWalkInRepair");
        work.initAction = () =>
        {
            ThingWithComps? at = Machine?.parent;
            if (at != null && Seen.Wants("walk-in.many-hands", at) && AnotherAtIt()) Seen.Note("walk-in.many-hands", at, pawn.LabelShort + " joined");
        };
        work.tickIntervalAction = delta =>
        {
            if (Service is not { } service) return;
            float amount = work.actor.GetStatValue(StatDefOf.ConstructionSpeed) * WorkPerSpeed * delta;
            work.actor.skills?.Learn(SkillDefOf.Construction, LearnPerTick * delta);
            if (!service.WorkInside(work.actor, amount)) return;
            finished = true;
            ReadyForNextToil();
        };
        work.defaultCompleteMode = ToilCompleteMode.Never;
        work.WithEffect(EffecterDefOf.ConstructMetal, TargetIndex.A);
        work.WithProgressBar(TargetIndex.A, () => Service?.Progress ?? 1f);
        work.activeSkill = () => SkillDefOf.Construction;
        yield return work;
    }
}

/// <summary>Construction work inside a machine: a large repair whose materials are all brought, at a free work point. Skipped at once on any other map.</summary>
public class WorkGiver_PhobosWalkInRepair : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => WalkIns.InsideOf(pawn.Map)?.Service is not { InsideReady: true };

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        if (WalkIns.InsideOf(pawn.Map) is not { } comp) yield break;
        foreach (ThingDef def in comp.Props.workPoints.Distinct())
        {
            foreach (Thing point in pawn.Map.listerThings.ThingsOfDef(def)) yield return point;
        }
    }

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false)
    {
        if (WalkIns.InsideOf(pawn.Map)?.Service is not { InsideReady: true } service) return null;
        if (!WalkInWork.SkilledEnough(pawn, service.SkillNeeded)) return null;
        if (!pawn.CanReserve(thing, 1, -1, null, forced) || !pawn.CanReach(thing, PathEndMode.Touch, Danger.Some)) return null;
        return JobMaker.MakeJob(WalkInDefOf.PhobosFramework_WalkInRepair, thing);
    }
}

/// <summary>
/// Construction work outside a machine: a large repair is ready inside (its materials brought to the hatch), so builders go in, as many as
/// it has hands (WR10). Skipped at once on a map with no walk-in machine wanting one.
/// </summary>
public class WorkGiver_PhobosGoIntoWalkIn : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    /// <summary>Asked on every pass of every builder: a plain loop that stops at the first machine wanting a team (A14).</summary>
    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        IReadOnlyList<CompPhobosWalkIn> all = MapRegistry<CompPhobosWalkIn>.On(pawn.Map);
        for (int i = 0; i < all.Count; i++)
            if (WantsTeam(all[i], pawn)) return false;
        return true;
    }

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => Wanting(pawn).Select(comp => (Thing)comp.parent);

    static IEnumerable<CompPhobosWalkIn> Wanting(Pawn pawn)
    {
        IReadOnlyList<CompPhobosWalkIn> all = MapRegistry<CompPhobosWalkIn>.On(pawn.Map);
        for (int i = 0; i < all.Count; i++)
        {
            if (WantsTeam(all[i], pawn)) yield return all[i];
        }
    }

    /// <summary>A machine of the colonist's own faction with a large repair ready for a team inside.</summary>
    static bool WantsTeam(CompPhobosWalkIn comp, Pawn pawn) => comp.parent.Faction == pawn.Faction && comp.Service is { InsideReady: true };

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false)
    {
        if (WalkIns.Of(thing) is not { Service: { InsideReady: true } service } comp || thing.IsForbidden(pawn)) return null;
        if (!WalkInWork.SkilledEnough(pawn, service.SkillNeeded)) return null;
        // Those already on their way count as inside, so no more go than it has hands.
        if (WalkIns.EnterRefusal(comp, 1 + WalkInWork.Going(pawn.Map, thing)) is string why)
        {
            JobFailReason.Is(why);
            return null;
        }
        if (!pawn.CanReach(thing, PathEndMode.Touch, Danger.Some)) return null;
        return JobMaker.MakeJob(WalkInDefOf.PhobosFramework_EnterWalkIn, thing);
    }
}

/// <summary>What the walk-in work givers share.</summary>
static class WalkInWork
{
    /// <summary>Whether the colonist has the Construction the work takes; says why not where they do not.</summary>
    public static bool SkilledEnough(Pawn pawn, int needed)
    {
        if (needed <= 0 || (pawn.skills?.GetSkill(SkillDefOf.Construction).Level ?? 0) >= needed) return true;
        JobFailReason.Is("PhobosUpgrade_SkillTooLow".Translate(needed.Named("LEVEL")));
        return false;
    }

    /// <summary>How many on this map are on their way into this machine now.</summary>
    public static int Going(Map map, Thing machine)
    {
        int going = 0;
        foreach (Pawn other in map.mapPawns.AllPawnsSpawned)
        {
            if (other.CurJobDef == WalkInDefOf.PhobosFramework_EnterWalkIn && other.CurJob.targetA.Thing == machine) going++;
        }
        return going;
    }
}

/// <summary>The right-click order on a walk-in machine: go inside. Says why not when it cannot be done.</summary>
public class FloatMenuOptionProvider_PhobosEnterWalkIn : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => true;

    public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context) =>
        pawn.RaceProps.Humanlike && pawn.Faction == Faction.OfPlayer && base.SelectedPawnValid(pawn, context);

    protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context)
    {
        if (WalkIns.Of(clickedThing) is not { } comp || clickedThing.Faction != Faction.OfPlayer) return null!;
        NamedArgument name = clickedThing.LabelShort.Named("MACHINE");
        List<Pawn> going = context.ValidSelectedPawns.Where(p => p.CanReach(clickedThing, PathEndMode.Touch, Danger.Deadly)).ToList();
        if (WalkIns.EnterRefusal(comp, System.Math.Max(1, going.Count)) is string why)
            return new FloatMenuOption("PhobosWalkIn_CannotEnter".Translate(name, why.Named("REASON")), null);
        if (going.Count == 0) return new FloatMenuOption("PhobosWalkIn_CannotEnter".Translate(name, "PhobosWalkIn_NoPath".Translate().Named("REASON")), null);
        return new FloatMenuOption("PhobosWalkIn_Enter".Translate(name), () =>
        {
            foreach (Pawn pawn in going)
            {
                Job job = JobMaker.MakeJob(WalkInDefOf.PhobosFramework_EnterWalkIn, clickedThing);
                job.playerForced = true;
                pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            }
        }, MenuOptionPriority.High);
    }
}

/// <summary>The right-click order on an inside's way out: leave. Says why not when the machine is gone.</summary>
public class FloatMenuOptionProvider_PhobosLeaveWalkIn : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => true;

    public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context) =>
        pawn.RaceProps.Humanlike && pawn.Faction == Faction.OfPlayer && base.SelectedPawnValid(pawn, context);

    protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context)
    {
        if (clickedThing is not Building_PhobosWalkInWayOut wayOut) return null!;
        if (WalkIns.LeaveRefusal(wayOut) is string why) return new FloatMenuOption("PhobosWalkIn_CannotLeave".Translate(why.Named("REASON")), null);
        List<Pawn> going = context.ValidSelectedPawns.ToList();
        return new FloatMenuOption("PhobosWalkIn_Leave".Translate(wayOut.Machine!.LabelShort.Named("MACHINE")), () =>
        {
            foreach (Pawn pawn in going)
            {
                Job job = JobMaker.MakeJob(WalkInDefOf.PhobosFramework_LeaveWalkIn, wayOut);
                job.playerForced = true;
                pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            }
        }, MenuOptionPriority.High);
    }
}
