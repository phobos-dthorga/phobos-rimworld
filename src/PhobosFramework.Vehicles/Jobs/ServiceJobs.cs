using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

[DefOf]
public static class VehicleSystemsJobDefOf
{
    public static JobDef PhobosVehicleSystems_LoadServiceSupplies = null!;
    public static JobDef PhobosVehicleSystems_ServiceVehicle = null!;
    public static JobDef PhobosVehicleSystems_JumpStart = null!;
    public static JobDef PhobosVehicleSystems_RepairWithSupplies = null!;
    public static JobDef PhobosVehicleSystems_Diagnose = null!;
    public static JobDef PhobosVehicleSystems_ChainDown = null!;
    public static JobDef PhobosVehicleSystems_SlingHookUp = null!;
    public static JobDef PhobosVehicleSystems_HitchUp = null!;
    public static JobDef PhobosVehicleSystems_TrailerSetUp = null!;

    static VehicleSystemsJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(VehicleSystemsJobDefOf));
}

static class ServiceTargets
{
    public static IEnumerable<Thing> Vehicles(Pawn pawn)
    {
        foreach (VehiclePawn vehicle in MapVehicles.Of(pawn.Map, pawn.Faction))
        {
            if (vehicle.GetComp<CompPhobosVehicleSystems>()?.Usable == true) yield return vehicle;
        }
    }

    /// <summary>Whether as many of the pawn's faction as the vehicle allows are servicing it now (Framework 0.139.1 allowed one; many
    /// hands, the owner's rule of 7 Dec 2026, allows the vehicle's limit, <see cref="VehicleWorkLimits"/>, sharing one figure of work).</summary>
    public static bool ServiceFull(Pawn pawn, VehiclePawn vehicle) =>
        VehicleWorkLimits.Full(pawn, vehicle, VehicleSystemsJobDefOf.PhobosVehicleSystems_ServiceVehicle);

    public static bool Workable(Pawn pawn, VehiclePawn vehicle, bool forced) =>
        vehicle.Spawned && !vehicle.Drafted && VehicleMotion.AtRest(vehicle) && !vehicle.IsForbidden(pawn) && (forced || !Phobos.Framework.Environment.AttachedFires.OnFire(vehicle));

    /// <summary>
    /// How much of each supply others of the pawn's faction are bringing to this vehicle now, or null for none (Framework 0.340.2). With
    /// builders as well as haulers bringing supplies, a dozen construction drones must not each fetch the one battery a fitting needs.
    /// </summary>
    public static Dictionary<ThingDef, int>? BeingBrought(Pawn pawn, VehiclePawn vehicle)
    {
        Dictionary<ThingDef, int>? counts = null;
        foreach (Pawn other in vehicle.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction))
        {
            if (other == pawn || other.CurJobDef != VehicleSystemsJobDefOf.PhobosVehicleSystems_LoadServiceSupplies || other.CurJob.targetA.Thing != vehicle) continue;
            // Carried once picked up; before that, the stack the job is going to fetch, and how many of it.
            Thing? carried = other.carryTracker.CarriedThing;
            ThingDef? def = carried?.def ?? other.CurJob.targetC.Thing?.def;
            if (def == null) continue;
            counts ??= new Dictionary<ThingDef, int>();
            counts.TryGetValue(def, out int already);
            counts[def] = already + (carried?.stackCount ?? other.CurJob.count);
        }
        return counts;
    }
}

/// <summary>
/// Brings the first supply a due service or a waiting repair or fitting lacks to the vehicle (oil, coolant, parts). Hauling work, and
/// Construction work too since Framework 0.340.2 (<see cref="WorkGiver_PhobosBuildersLoadServiceSupplies"/>). What others are already
/// bringing is counted first, so nothing is fetched twice.
/// </summary>
public class WorkGiver_PhobosLoadServiceSupplies : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => ServiceTargets.Vehicles(pawn);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !ServiceTargets.Vehicles(pawn).GetEnumerator().MoveNext();

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not VehiclePawn vehicle || t.Faction != pawn.Faction || !ServiceTargets.Workable(pawn, vehicle, forced)) return null;
        CompPhobosVehicleSystems? comp = vehicle.GetComp<CompPhobosVehicleSystems>();
        if (comp == null) return null;
        List<(ThingDef def, int count)> missing = comp.MissingSupplies();
        if (missing.Count == 0) return null;
        Dictionary<ThingDef, int>? brought = ServiceTargets.BeingBrought(pawn, vehicle);
        Thing? supply = null;
        int count = 0;
        ThingDef? firstUncovered = null;
        // The first thing that can be found: one part nobody has made must not hold up everything else the vehicle is waiting for.
        foreach ((ThingDef wanted, int wantedCount) in missing)
        {
            // Framework 0.340.2: what others are already bringing is not fetched again, nor a need someone is filling with a substitute.
            int left = wantedCount - BroughtOf(brought, wanted);
            if (left <= 0 || (brought != null && comp.Repairs.AlternativesFor(wanted).Any(alternative => brought.ContainsKey(alternative.def)))) continue;
            firstUncovered ??= wanted;
            supply = Find(pawn, wanted);
            count = left;
            if (supply != null) break;
            // Our part is not to be had: another mod's, where one would do.
            foreach ((ThingDef other, int otherCount) in comp.Repairs.AlternativesFor(wanted))
            {
                supply = Find(pawn, other);
                count = otherCount;
                if (supply != null) break;
            }
            if (supply != null) break;
        }
        // Everything missing is already on its way: nothing to do, and nothing to explain.
        if (firstUncovered == null) return null;
        if (supply == null)
        {
            JobFailReason.Is("PhobosVehicleSystems_NoSupply".Translate(firstUncovered.label.Named("SUPPLY")));
            return null;
        }
        IntVec3 cell = vehicle.SurroundingCells.Where(c => c.Standable(pawn.Map) && pawn.CanReach(c, PathEndMode.OnCell, Danger.Some))
            .RandomElementWithFallback(IntVec3.Invalid);
        if (!cell.IsValid) return null;
        Job job = JobMaker.MakeJob(VehicleSystemsJobDefOf.PhobosVehicleSystems_LoadServiceSupplies, vehicle, cell, supply);
        job.count = System.Math.Min(count, supply.stackCount);
        return job;
    }

    /// <summary>The nearest supply of the Def; a building named as a supply is found packed (PackedThings, Framework 0.265.0).</summary>
    static Thing? Find(Pawn pawn, ThingDef def) => Phobos.Framework.Items.ItemFinder.FindNearest(pawn, def);

    static int BroughtOf(Dictionary<ThingDef, int>? brought, ThingDef def) => brought != null && brought.TryGetValue(def, out int count) ? count : 0;
}

/// <summary>Carries the supply to the vehicle and lays it out in its work store (Framework 0.272.0), never its cargo: no cargo room is
/// needed, so a small hold or another mod's cargo check never stops the work. A vehicle with no store takes it into its cargo as before.</summary>
public class JobDriver_PhobosLoadServiceSupplies : JobDriver
{
    const TargetIndex VehicleIndex = TargetIndex.A;
    const TargetIndex CellIndex = TargetIndex.B;
    const TargetIndex SupplyIndex = TargetIndex.C;

    VehiclePawn Vehicle => (VehiclePawn)job.GetTarget(VehicleIndex).Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(job.GetTarget(SupplyIndex), job, 1, job.count, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(VehicleIndex);
        this.FailOn(() => Vehicle.Drafted);
        yield return Toils_Goto.GotoThing(SupplyIndex, PathEndMode.ClosestTouch).FailOnSomeonePhysicallyInteracting(SupplyIndex);
        yield return Toils_Haul.StartCarryThing(SupplyIndex, putRemainderInQueue: false, subtractNumTakenFromJobCount: false);
        yield return Toils_Goto.GotoCell(CellIndex, PathEndMode.OnCell);
        var stow = new Toil
        {
            initAction = () =>
            {
                Thing? carried = pawn.carryTracker.CarriedThing;
                if (carried == null) return;
                if (Vehicle.GetComp<CompPhobosVehicleSystems>()?.WorkStore is { } store) store.Stow(pawn, carried);
                else pawn.carryTracker.innerContainer.TryTransferToContainer(carried, Vehicle.inventory.innerContainer, carried.stackCount);
            },
            defaultCompleteMode = ToilCompleteMode.Instant,
        };
        yield return stow;
    }
}

/// <summary>Services a vehicle whose due service has its supplies aboard: Construction work at the vehicle, then the restores.</summary>
public class WorkGiver_PhobosServiceVehicle : VehicleWorkGiver
{
    public override JobDef JobDef => VehicleSystemsJobDefOf.PhobosVehicleSystems_ServiceVehicle;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => ServiceTargets.Vehicles(pawn);

    public override bool CanBeWorkedOn(VehiclePawn vehicle) =>
        !vehicle.Drafted && vehicle.GetComp<CompPhobosVehicleSystems>() is { RepairsPaused: false } comp && comp.ReadyService() != null;

    /// <summary>
    /// No more mechanics per service than the vehicle allows (Framework 0.139.1 allowed one; many hands, 7 Dec 2026). Vehicle Framework
    /// keeps one worker reservation per vehicle whatever the job, and a job joining one made for another job is held to that job's limit,
    /// while its check of whether our job is taken counts only claims made for ours; so six mechanics could start the same service together
    /// (the owner's session of 18 Nov 2026). Read from Vehicle Framework 1.7 (18 Nov 2026): VehicleReservationManager.Reserve and
    /// CanReserve. Those who found it done no longer report a stall: the work is one shared figure, and they stop when it is finished.
    /// </summary>
    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is VehiclePawn vehicle && ServiceTargets.ServiceFull(pawn, vehicle)) return null;
        return base.JobOnThing(pawn, t, forced);
    }
}

/// <summary>
/// Work at a vehicle that may take longer than Vehicle Framework's own repair step. Its base class ends the work toil after 2,000 ticks
/// unless told otherwise, whatever work is left, and the job then repeats for ever without finishing. Read from Vehicle Framework 1.6
/// (JobDriver_WorkVehicle), 9 Nov 2026. The work done is saved, and kept when the job ends early, by <see cref="PhobosResumableVehicleWork"/>.
/// </summary>
public abstract class PhobosVehicleWorkDriver : PhobosResumableVehicleWork, Phobos.Framework.Interface.IDrawsOwnWorkBar
{
    readonly Phobos.Framework.Rules.ProgressWatch watch = new();

    protected override ToilCompleteMode ToilCompleteMode => ToilCompleteMode.Never;

    protected CompPhobosVehicleSystems? Systems => Vehicle.GetComp<CompPhobosVehicleSystems>();

    /// <summary>With no time limit on the work, a mechanic who cannot advance it (a work speed of nothing) would stand there for ever.</summary>
    bool Stalled()
    {
        if (pawn.pather.Moving)
        {
            watch.Reset();
            return false;
        }
        PhobosVehicleRulesDef rules = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();
        if (!watch.Note(Find.TickManager.TicksGame, Work, rules.repairStallTicks, rules.repairStepGapTicks)) return false;
        Systems?.PauseRepairs(pawn);
        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(Stalled);
        bool hoisted = false;
        foreach (Toil toil in WorkBars.WithBar(base.MakeNewToils(), EffecterDef != null, GetProgressPct))
        {
            // Framework 0.270.0 (S115, the owner's pick of 23 Nov 2026): at a dyno bay, its hoist takes the vehicle up as the work starts
            // (the work toil, the one that ticks).
            if (!hoisted && toil.tickAction != null)
            {
                toil.AddPreInitAction(HoistAtRig);
                hoisted = true;
            }
            yield return toil;
        }
    }

    void HoistAtRig()
    {
        CompPhobosVehicleSystems? systems = Systems;
        if (systems == null || !Vehicle.Spawned || !systems.Fittings.NearRig()) return;
        VehicleSystemSounds.PlayOnce(systems, VehicleSystemSoundDefOf.PhobosVehicleSystems_VehicleHoist);
        if (Seen.Wants("vehicles.sound.hoist", Vehicle)) Seen.Note("vehicles.sound.hoist", Vehicle);
    }

    /// <summary>The job ended and did nothing: repairs wait, rather than a mechanic being sent straight back.</summary>
    protected void Finished(Pawn actor, bool done)
    {
        if (!done) Systems?.PauseRepairs(actor);
        ReadyForNextToil();
    }
}

public class JobDriver_PhobosServiceVehicle : PhobosVehicleWorkDriver
{
    protected override JobDef JobDef => VehicleSystemsJobDefOf.PhobosVehicleSystems_ServiceVehicle;

    /// <summary>Whose service this job is at (Framework 0.935.0): it works, resumes and finishes that one, whatever else becomes ready before it is done.</summary>
    string? system;

    protected override float TotalWork => Mathf.Max(1f, system == null ? 1f : Systems?.Servicing.WorkOf(system) ?? 1f) * (Systems?.BayWorkFactor ?? 1f);

    /// <summary>Each kind of service keeps its own work.</summary>
    protected override string ResumeOrder => system ?? "";

    /// <summary>The job is tied to one service as its work begins, as a repair is to one repair.</summary>
    protected override void ResetWork()
    {
        system = Systems?.ReadyService()?.Def.defName;
        if (system == null)
        {
            EndJobWith(JobCondition.Incompletable);
            return;
        }
        base.ResetWork();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref system, "PhobosVehicleSystems_ServiceSystem");
    }

    protected override StatDef Stat => StatDefOf.ConstructionSpeed;

    protected override SkillDef Skill => SkillDefOf.Construction;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        // Framework 0.139.1: repairs stood down from this vehicle end the job for anyone still at it, without a second report.
        this.FailOn(() => Systems?.RepairsPaused == true);
        // Framework 0.935.0: another service took its supplies, or she left the dock. The job ends with its work kept for when they are back. Looked at now and then.
        this.FailOn(() => system != null && pawn.IsHashIntervalTick(LookEveryTicks) && Systems?.Servicing.ReadyServiceOf(system) == null);
        foreach (Toil toil in base.MakeNewToils()) yield return toil;
    }

    const int LookEveryTicks = 60;

    protected override void WorkComplete(Pawn actor)
    {
        // Framework 0.139.1: it is not ready any more (another mechanic did it, or it now waits for the dyno bay or its supplies):
        // the job ends quietly. Only a service that is ready and still cannot be done is a stall worth standing repairs down for.
        // A job saved before it was tied to a service has none: it does what is ready, as it did.
        CompPhobosVehicleSystems? systems = Systems;
        if ((system == null ? systems?.ReadyService() : systems?.Servicing.ReadyServiceOf(system)) == null)
        {
            EndJobWith(JobCondition.Incompletable);
            return;
        }
        Finished(actor, systems!.CompleteService(actor, system));
    }
}

/// <summary>Diagnoses a vehicle the player asked about, standing within reach of a working tuning rig (Framework 0.73.0).</summary>
public class WorkGiver_PhobosDiagnose : VehicleWorkGiver
{
    public override JobDef JobDef => VehicleSystemsJobDefOf.PhobosVehicleSystems_Diagnose;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => ServiceTargets.Vehicles(pawn);

    public override bool CanBeWorkedOn(VehiclePawn vehicle) =>
        !vehicle.Drafted && vehicle.GetComp<CompPhobosVehicleSystems>() is { RepairsPaused: false } comp && comp.Diagnostics.Ready;
}

public class JobDriver_PhobosDiagnose : PhobosVehicleWorkDriver
{
    protected override JobDef JobDef => VehicleSystemsJobDefOf.PhobosVehicleSystems_Diagnose;

    protected override float TotalWork => PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().diagnoseWork * (Systems?.BayWorkFactor ?? 1f);

    protected override bool OrderStands => Systems?.Diagnostics.Requested == true;

    protected override StatDef Stat => StatDefOf.ConstructionSpeed;

    protected override SkillDef Skill => SkillDefOf.Construction;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        // Driven off from the rig, or the request withdrawn: stop without a report.
        this.FailOn(() => Systems?.Diagnostics.Ready != true);
        foreach (Toil toil in base.MakeNewToils()) yield return toil;
    }

    protected override void WorkComplete(Pawn actor) => Finished(actor, Systems?.Diagnostics.Complete(actor) == true);
}

/// <summary>Does a repair whose supplies are aboard: fits a new part, puts a serious condition right, or patches a leak.</summary>
public class WorkGiver_PhobosRepairWithSupplies : VehicleWorkGiver
{
    public override JobDef JobDef => VehicleSystemsJobDefOf.PhobosVehicleSystems_RepairWithSupplies;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => ServiceTargets.Vehicles(pawn);

    public override bool CanBeWorkedOn(VehiclePawn vehicle) =>
        !vehicle.Drafted && vehicle.GetComp<CompPhobosVehicleSystems>() is { RepairsPaused: false } comp && comp.Repairs.Ready != null;

    /// <summary>A job may name a minimum skill: a mechanic below it is refused and told why (owner: no random failure).</summary>
    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is VehiclePawn vehicle && vehicle.GetComp<CompPhobosVehicleSystems>() is { } comp && comp.Repairs.Ready is { } ready && comp.Repairs.ReadyFor(pawn) == null)
        {
            JobFailReason.Is("PhobosVehicleSystems_FitNeedsSkill".Translate(ready.MinSkill.Named("SKILL")));
            return null;
        }
        return base.JobOnThing(pawn, t, forced);
    }
}

public class JobDriver_PhobosRepairWithSupplies : PhobosVehicleWorkDriver
{
    protected override JobDef JobDef => VehicleSystemsJobDefOf.PhobosVehicleSystems_RepairWithSupplies;

    string? workKey;

    RepairWork? Current => workKey == null ? null : Systems?.Repairs.Find(workKey);

    protected override float TotalWork => (Current is { } work && Systems is { } systems ? systems.Repairs.WorkFor(work) : 1f) * (Systems?.BayWorkFactor ?? 1f);

    /// <summary>Each repair keeps its own work.</summary>
    protected override string ResumeOrder => workKey ?? "";

    /// <summary>The job is tied to one piece of work, so what was cancelled is not finished, and another job is not done on its time.</summary>
    protected override void ResetWork()
    {
        workKey = Systems?.Repairs.ReadyFor(pawn)?.Key;
        if (workKey == null)
        {
            EndJobWith(JobCondition.Incompletable);
            return;
        }
        base.ResetWork();
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        // Cancelled, or its part is gone: stop. Nothing is wrong with the vehicle, so repairs do not stand down.
        this.FailOn(() => workKey != null && Current == null);
        foreach (Toil toil in base.MakeNewToils()) yield return toil;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref workKey, "PhobosVehicleSystems_WorkKey");
    }

    protected override StatDef Stat => StatDefOf.ConstructionSpeed;

    protected override SkillDef Skill => SkillDefOf.Construction;

    protected override void WorkComplete(Pawn actor)
    {
        // A job saved before work was tied to a key has none: it does what is ready, as it did.
        if (workKey == null) Finished(actor, Systems?.Repairs.CompleteReady(actor) == true);
        else
        {
            Systems?.Repairs.Complete(workKey, actor);
            ReadyForNextToil();
        }
    }
}
