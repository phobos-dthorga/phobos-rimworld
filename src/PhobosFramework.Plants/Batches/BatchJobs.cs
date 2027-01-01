using System.Collections.Generic;
using Phobos.Framework.Environment;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

[DefOf]
public static class BatchJobDefOf
{
    public static JobDef PhobosFramework_BeginBatch = null!;
    public static JobDef PhobosFramework_EmptyBatch = null!;
    public static JobDef PhobosFramework_WashPlant = null!;

    static BatchJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(BatchJobDefOf));
}

/// <summary>Work at a works whose batches go by hand. Skipped at once on a map with none. One pair of hands each: a batch has one chemist, whose skill settles it, and one tap.</summary>
public abstract class WorkGiver_PhobosBatches : WorkGiver_PhobosPlant
{
    public override bool ShouldSkip(Pawn pawn, bool forced = false) => MapRegistry<CompPhobosBatches>.On(pawn.Map).Count == 0;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        IReadOnlyList<CompPhobosBatches> all = MapRegistry<CompPhobosBatches>.On(pawn.Map);
        for (int i = 0; i < all.Count; i++) if (all[i].parent.Faction == pawn.Faction) yield return all[i].parent;
    }

    protected override Job? JobAt(Pawn pawn, CompPhobosPlant comp, bool forced) => comp.parent.GetComp<CompPhobosBatches>() is { } batches ? JobAt(pawn, comp, batches, forced) : null;

    protected abstract Job? JobAt(Pawn pawn, CompPhobosPlant comp, CompPhobosBatches batches, bool forced);
}

/// <summary>Research work, before the bench: begins a batch that is wanted.</summary>
public class WorkGiver_PhobosBeginBatch : WorkGiver_PhobosBatches
{
    protected override Job? JobAt(Pawn pawn, CompPhobosPlant comp, CompPhobosBatches batches, bool forced)
    {
        if (batches.WhyNot(pawn, forced) is not { } why) return Hold(pawn, comp, BatchJobDefOf.PhobosFramework_BeginBatch, forced);
        if (forced) JobFailReason.Is(why);
        return null;
    }
}

/// <summary>Hauling work: draws a finished batch off.</summary>
public class WorkGiver_PhobosEmptyBatch : WorkGiver_PhobosBatches
{
    protected override Job? JobAt(Pawn pawn, CompPhobosPlant comp, CompPhobosBatches batches, bool forced) =>
        batches.Ready ? Hold(pawn, comp, BatchJobDefOf.PhobosFramework_EmptyBatch, forced) : null;
}

/// <summary>
/// Hauling work: washes the works out so that another kind of batch may begin (Framework 0.1072.0; docs/development/machines-and-chemistry/fine-chemicals-medicines.md, FC85). It
/// asks no skill: it is a hose and a drum.
/// </summary>
public class WorkGiver_PhobosWashPlant : WorkGiver_PhobosBatches
{
    protected override Job? JobAt(Pawn pawn, CompPhobosPlant comp, CompPhobosBatches batches, bool forced) =>
        batches.NeedsWash ? Hold(pawn, comp, BatchJobDefOf.PhobosFramework_WashPlant, forced) : null;
}

public class JobDriver_PhobosBeginBatch : JobDriver_PhobosAtPlant
{
    /// <summary>Experience a tick, as the game's research gives.</summary>
    const float LearnPerTick = 0.1f;

    CompPhobosBatches? Batches => TargetA.Thing?.TryGetComp<CompPhobosBatches>();
    protected override int Ticks => Batches?.Props.beginTicks ?? 0;
    protected override bool Wanted(CompPhobosPlant comp) => Batches is { } batches && batches.WhyNot(pawn, job.playerForced) == null;

    protected override void Do(CompPhobosPlant comp)
    {
        Batches?.Begin(pawn);
        pawn.skills?.Learn(SkillDefOf.Intellectual, LearnPerTick * Ticks);
    }
}

public class JobDriver_PhobosEmptyBatch : JobDriver_PhobosAtPlant
{
    CompPhobosBatches? Batches => TargetA.Thing?.TryGetComp<CompPhobosBatches>();
    protected override int Ticks => Batches?.Props.emptyTicks ?? 0;
    protected override bool Wanted(CompPhobosPlant comp) => Batches is { Ready: true };
    protected override void Do(CompPhobosPlant comp) => Batches?.Empty(pawn);
}

public class JobDriver_PhobosWashPlant : JobDriver_PhobosAtPlant
{
    CompPhobosBatches? Batches => TargetA.Thing?.TryGetComp<CompPhobosBatches>();
    protected override int Ticks => Batches?.Props.washTicks ?? 0;
    protected override bool Wanted(CompPhobosPlant comp) => Batches is { NeedsWash: true };
    protected override void Do(CompPhobosPlant comp) => Batches?.Wash(pawn);
}
