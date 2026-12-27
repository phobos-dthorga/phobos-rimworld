using System.Collections.Generic;
using Phobos.Framework.Persistence;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>
/// A bomblet that did not go off and lies waiting (AR23; Framework 0.919.0; the owner's card ar-duds: a setting, off by default). It goes off under
/// anyone who steps on it, friend or not, every time and never by chance; its own side knows where it lies and walks round it, as with the game's
/// traps. A careful person clears it as a job.
/// </summary>
public sealed class Building_PhobosDud : Building_TrapExplosive
{
    /// <summary>The body size below which a step is too light to set one off (authored: a rat's 0.2, a hare's 0.2, a cat's 0.32).</summary>
    const float LightestStep = 0.25f;

    protected override float SpringChance(Pawn p) => p.kindDef.immuneToTraps || p.BodySize < LightestStep ? 0f : 1f;

    /// <summary>Lays one where a bomblet failed. False where it cannot lie: a wall, water, something already there.</summary>
    public static bool Lies(Map map, IntVec3 cell, ThingDef dud, Faction? faction)
    {
        if (!cell.Standable(map) || cell.GetEdifice(map) != null || cell.GetTerrain(map) is { IsWater: true }) return false;
        Thing thing = ThingMaker.MakeThing(dud);
        if (faction != null) thing.SetFactionDirect(faction);
        GenSpawn.Spawn(thing, cell, map);
        if (Seen.Wants("aircraft.dud-lies", thing)) Seen.Note("aircraft.dud-lies", thing);
        return true;
    }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        MapComponent_PhobosDuds.Of(map)?.Lying.Add(this);
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        MapComponent_PhobosDuds.Of(Map)?.Lying.Remove(this);
        base.DeSpawn(mode);
    }

    protected override void SpringSub(Pawn p)
    {
        if (Seen.Wants("aircraft.dud-sprung", this)) Seen.Note("aircraft.dud-sprung", this, p?.LabelShort);
        base.SpringSub(p!);
    }
}

/// <summary>The bomblets lying on a map, for the people who clear them. Not saved: each adds itself as it comes onto the map.</summary>
public sealed class MapComponent_PhobosDuds : MapComponent
{
    public readonly HashSet<Building_PhobosDud> Lying = new();

    public MapComponent_PhobosDuds(Map map) : base(map)
    {
    }

    public static MapComponent_PhobosDuds? Of(Map? map) => RememberedPart.Of<MapComponent_PhobosDuds>(map);
}

[DefOf]
public static class DudJobDefOf
{
    public static JobDef PhobosVehicleSystems_ClearDud = null!;

    static DudJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(DudJobDefOf));
}

/// <summary>
/// Clears a bomblet that did not go off (AR23): construction work for a steady pair of hands, done from the cell beside it. In the home area by
/// itself, anywhere else when the player says so. One person at a time, because it is one small thing in one pair of hands (the many-hands rule's
/// exception); several people clear several at once.
/// </summary>
public class WorkGiver_PhobosClearDud : WorkGiver_Scanner
{
    /// <summary>The Construction skill it takes (authored: as much as the game asks for its own mortars' builder, 4, and one more).</summary>
    public const int LeastSkill = 5;

    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override Danger MaxPathDanger(Pawn pawn) => Danger.Deadly;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => (IEnumerable<Thing>?)MapComponent_PhobosDuds.Of(pawn.Map)?.Lying ?? new List<Thing>();

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => MapComponent_PhobosDuds.Of(pawn.Map) is not { Lying.Count: > 0 };

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t is not Building_PhobosDud dud || (!forced && !pawn.Map.areaManager.Home[dud.Position]) || dud.IsForbidden(pawn)) return false;
        if ((pawn.skills?.GetSkill(SkillDefOf.Construction).Level ?? 0) < LeastSkill)
        {
            JobFailReason.Is("PhobosVehicleSystems_ClearDudSkill".Translate(LeastSkill.Named("LEVEL")));
            return false;
        }
        return !dud.IsBurning() && pawn.CanReserve(dud, 1, -1, null, forced);
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false) => JobMaker.MakeJob(DudJobDefOf.PhobosVehicleSystems_ClearDud, t);
}

/// <summary>Walks to the cell beside it and makes it safe; it is gone once the work is done.</summary>
public class JobDriver_PhobosClearDud : JobDriver
{
    /// <summary>The work one takes at a normal builder's pace, ticks (authored: ten seconds).</summary>
    const float Work = 600f;

    float done;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref done, "done");
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOnBurningImmobile(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        var clear = new Toil { defaultCompleteMode = ToilCompleteMode.Never, activeSkill = () => SkillDefOf.Construction };
        clear.tickIntervalAction = delta =>
        {
            pawn.skills?.Learn(SkillDefOf.Construction, 0.25f * delta);
            done += pawn.GetStatValue(StatDefOf.ConstructionSpeed) * delta;
            if (done < Work) return;
            Thing dud = job.targetA.Thing;
            if (Seen.Wants("aircraft.dud-cleared", dud)) Seen.Note("aircraft.dud-cleared", dud, pawn.LabelShort);
            dud.Destroy();
            ReadyForNextToil();
        };
        clear.WithProgressBar(TargetIndex.A, () => Mathf.Clamp01(done / Work));
        clear.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
        yield return clear;
    }
}
