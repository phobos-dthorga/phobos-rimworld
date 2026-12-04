using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Forecasts;

[DefOf]
public static class ForecastJobDefOf
{
    public static JobDef PhobosFramework_ReadWeather = null!;

    static ForecastJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ForecastJobDefOf));
}

/// <summary>Research work: the nine o'clock reading, once a morning (Framework 0.451.0; docs/development/weather-station.md, WX4). Skipped at once when none is due.</summary>
public class WorkGiver_PhobosReadWeather : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => MapComponent_PhobosForecast.For(pawn.Map) is not { ReadingDue: true };

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        if (MapComponent_PhobosForecast.For(pawn.Map)?.Screen is { } screen) yield return screen.parent;
    }

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false) =>
        MapComponent_PhobosForecast.For(pawn.Map) is { ReadingDue: true, Screen: { } screen } && screen.parent == thing && !thing.IsForbidden(pawn) && !thing.IsBurning()
        && pawn.CanReserveAndReach(thing, PathEndMode.Touch, pawn.NormalMaxDanger(), 1, -1, null, forced) ? JobMaker.MakeJob(ForecastJobDefOf.PhobosFramework_ReadWeather, thing) : null;
}

/// <summary>Walks out to the screen, reads it and writes it down.</summary>
public class JobDriver_PhobosReadWeather : JobDriver
{
    /// <summary>How long it takes, ticks, and the Intellectual learning in it (authored): a short, calm task.</summary>
    const int Ticks = 600;
    const float Learning = 80f;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(TargetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOnBurningImmobile(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        // Somebody already reading when the morning ends still finishes.
        yield return Toils_General.WaitWith(TargetIndex.A, Ticks, useProgressBar: true, maintainPosture: true)
            .FailOn(() => MapComponent_PhobosForecast.For(Map) is not { ReadToday: false });
        Toil write = ToilMaker.MakeToil("PhobosReadWeather");
        write.initAction = () =>
        {
            pawn.skills?.Learn(SkillDefOf.Intellectual, Learning);
            MapComponent_PhobosForecast.For(Map)?.Read(pawn);
        };
        write.defaultCompleteMode = ToilCompleteMode.Instant;
        yield return write;
    }
}
