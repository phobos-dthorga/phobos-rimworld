using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Buildings;

/// <summary>On a work table whose bills take a crew (Framework 0.621.0; the rotary press, GZ20 in docs/development/colony-gazette.md).</summary>
public class CompProperties_PhobosBillCrew : CompProperties
{
    /// <summary>Colonists at one bill, counting the one at the bill; 0 means by the table's size (<see cref="ManyHandsRule"/>).</summary>
    public int hands;

    public CompProperties_PhobosBillCrew() => compClass = typeof(CompPhobosBillCrew);
}

/// <summary>
/// A work table worked by a crew (Framework 0.621.0; the owner's rule of 7 Dec 2026, "many hands on one task"; docs/development/many-hands.md). The game's
/// bill is one colonist's job, and its work is one figure on that job (<see cref="JobDriver_DoBill.workLeft"/>); a crew member stands beside the table
/// and takes the same figure down with their own hands, so two finish a batch in half the time and nobody finishes it twice. How many may help is the
/// many-hands rule's, by the table's size. Nothing is saved: who helps is read from the jobs.
/// <para>Cost: nothing per tick of its own. The crew's work giver reads the map's crewed tables from a kept list, and each the colonist at its
/// interaction cell.</para>
/// </summary>
public class CompPhobosBillCrew : ThingComp
{
    static readonly List<CompPhobosBillCrew> spawned = new();
    readonly List<Pawn> helpers = new();

    CompProperties_PhobosBillCrew Props => (CompProperties_PhobosBillCrew)props;

    /// <summary>The crewed tables on a map.</summary>
    public static IEnumerable<CompPhobosBillCrew> On(Map map)
    {
        for (int i = spawned.Count - 1; i >= 0; i--)
        {
            CompPhobosBillCrew crew = spawned[i];
            if (!crew.parent.Spawned) spawned.RemoveAt(i);
            else if (crew.parent.Map == map) yield return crew;
        }
    }

    /// <summary>Colonists at one bill here, the one at the bill among them.</summary>
    public int Hands => Props.hands > 0 ? Props.hands : ManyHandsRule.Workers(parent.def.size.x * parent.def.size.z);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (!spawned.Contains(this)) spawned.Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        spawned.Remove(this);
        helpers.Clear();
    }

    /// <summary>The colonist working a bill here now, with the job's work, or null: the one at its interaction cell, in the bill's work.</summary>
    public JobDriver_DoBill? Feeder()
    {
        if (!parent.Spawned || !parent.def.hasInteractionCell) return null;
        Pawn? at = parent.InteractionCell.GetFirstPawn(parent.Map);
        if (at?.jobs?.curDriver is not JobDriver_DoBill driver || driver.job.targetA.Thing != parent) return null;
        return driver.ticksSpentDoingRecipeWork > 0 && driver.workLeft > 0f ? driver : null;
    }

    /// <summary>Whether another may help now: someone is at a bill and the crew is not yet full.</summary>
    public bool WantsHelp()
    {
        helpers.RemoveAll(p => p.Dead || !p.Spawned || p.CurJobDef != FrameworkBuildingsDefOf.PhobosFramework_BillCrew || p.CurJob.targetA.Thing != parent);
        return helpers.Count < Hands - 1 && Feeder() != null;
    }

    internal void Joined(Pawn pawn)
    {
        if (!helpers.Contains(pawn)) helpers.Add(pawn);
    }

    internal void Left(Pawn pawn) => helpers.Remove(pawn);

    /// <summary>Where a helper stands: a free cell beside the table, the farthest from where the one at the bill stands first (the far end, where
    /// the work comes off).</summary>
    public IntVec3? Spot(Pawn pawn)
    {
        IntVec3 feeder = parent.InteractionCell;
        IntVec3? best = null;
        int bestDistance = -1;
        foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(parent))
        {
            if (cell == feeder || !cell.InBounds(parent.Map) || !cell.Standable(parent.Map)) continue;
            if (!pawn.CanReserveAndReach(cell, PathEndMode.OnCell, Danger.Some)) continue;
            int distance = cell.DistanceToSquared(feeder);
            if (distance <= bestDistance) continue;
            best = cell;
            bestDistance = distance;
        }
        return best;
    }

    public override string CompInspectStringExtra() => "PhobosFramework_BillCrewHands".Translate(Hands.Named("HANDS")).Resolve();
}

/// <summary>Sends a colonist to help at a crewed table whose bill is being worked (Framework 0.621.0).</summary>
public class WorkGiver_PhobosBillCrew : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.OnCell;

    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        foreach (CompPhobosBillCrew crew in CompPhobosBillCrew.On(pawn.Map))
            if (crew.WantsHelp()) yield return crew.parent;
    }

    public override bool ShouldSkip(Pawn pawn, bool forced = false)
    {
        foreach (CompPhobosBillCrew crew in CompPhobosBillCrew.On(pawn.Map))
            if (crew.WantsHelp()) return false;
        return true;
    }

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false)
    {
        if (thing.TryGetComp<CompPhobosBillCrew>() is not { } crew || !crew.WantsHelp() || thing.IsForbidden(pawn)) return null;
        if (crew.Feeder() is not { } feeder || feeder.pawn == pawn || crew.Spot(pawn) is not { } spot) return null;
        return JobMaker.MakeJob(FrameworkBuildingsDefOf.PhobosFramework_BillCrew, thing, spot);
    }
}

/// <summary>
/// Helping at a crewed table (Framework 0.621.0): stand at the spot (target B) and take the bill's work down with one's own hands, by the recipe's own work
/// speed and skill, until it is done or the one at the bill stops.
/// </summary>
public class JobDriver_PhobosBillCrew : JobDriver
{
    Thing Table => job.targetA.Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetB, job, errorOnFailed: errorOnFailed);

    public override string GetReport() => "PhobosFramework_BillCrewReport".Translate(Table.LabelShort.Named("TABLE")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
        Toil help = ToilMaker.MakeToil("PhobosBillCrewHelp");
        help.initAction = () =>
        {
            Table.TryGetComp<CompPhobosBillCrew>()?.Joined(pawn);
            if (Seen.Wants("framework.bill-crew", Table)) Seen.Note("framework.bill-crew", Table, pawn.LabelShort);
        };
        help.tickIntervalAction = delta =>
        {
            pawn.rotationTracker.FaceTarget(Table);
            if (Table.TryGetComp<CompPhobosBillCrew>()?.Feeder() is not { } feeder)
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }
            RecipeDef? recipe = feeder.job.RecipeDef;
            float speed = recipe?.workSpeedStat == null ? 1f : pawn.GetStatValue(recipe.workSpeedStat);
            if (recipe?.workTableSpeedStat != null && Table is Building_WorkTable table) speed *= table.GetStatValue(recipe.workTableSpeedStat);
            feeder.workLeft -= speed * delta;
            if (recipe?.workSkill != null) pawn.skills?.Learn(recipe.workSkill, 0.1f * recipe.workSkillLearnFactor * delta);
        };
        help.defaultCompleteMode = ToilCompleteMode.Never;
        help.AddFinishAction(() => Table?.TryGetComp<CompPhobosBillCrew>()?.Left(pawn));
        yield return help;
    }
}

[DefOf]
public static class FrameworkBuildingsDefOf
{
    public static JobDef PhobosFramework_BillCrew = null!;

    static FrameworkBuildingsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(FrameworkBuildingsDefOf));
}
