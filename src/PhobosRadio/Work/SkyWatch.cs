using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// Watching the sky (Radio 0.128.0; docs/development/radio-everyday-and-radar.md, RR6): at night, with a satellite of ours in orbit, a colonist
/// who can do intellectual work sits at a radar console for recreation, following our satellites over. The game's own telescope recreation.
/// <para>Cost: asked only when the game seeks recreation for a colonist; the satellites are a short list of world objects.</para>
/// </summary>
public class JoyGiver_PhobosSkyWatch : JoyGiver
{
    public override Job? TryGiveJob(Pawn pawn)
    {
        if (!pawn.Spawned || pawn.Map is not { } map || !WatchRoster.Night(map) || pawn.WorkTypeIsDisabled(WorkTypeDefOf.Research)) return null;
        if (!SkyWatch.SatellitesUp()) return null;
        if (MapComponent_PhobosRadar.For(map).FreeConsole(pawn) is not { } console || !pawn.CanReach(console.parent, PathEndMode.Touch, Danger.None)) return null;
        return JobMaker.MakeJob(def.jobDef, console.parent);
    }
}

public static class SkyWatch
{
    /// <summary>How many of our satellites are in orbit now.</summary>
    public static int Count() => Find.WorldObjects.AllWorldObjects.Count(o => o is WorldObject_PhobosSatellite { Faction.IsPlayer: true });

    public static bool SatellitesUp() => Count() > 0;
}

/// <summary>At a radar console (target A), following our satellites over for the job's time, as recreation.</summary>
public class JobDriver_PhobosSkyWatch : JobDriver
{
    private IntVec3 seat = IntVec3.Invalid;

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed) && RadioSeats.Claim(pawn, job, job.targetA.Thing, ref seat, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return RadioSeats.GoTo(job.targetA.Thing, () => seat);
        Toil watch = ToilMaker.MakeToil("PhobosRadio_SkyWatch");
        watch.initAction = () => RadioSeats.NoteSeated(pawn, job.targetA.Thing);
        watch.tickIntervalAction = delta =>
        {
            RadioSeats.AtDesk(pawn, job.targetA.Thing, delta);
            pawn.skills?.Learn(SkillDefOf.Intellectual, 0.01f * delta);
            JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.EndJob, 1f, job.targetA.Thing as Building);
        };
        watch.handlingFacing = true;
        watch.defaultCompleteMode = ToilCompleteMode.Delay;
        watch.defaultDuration = job.def.joyDuration;
        watch.AddFinishAction(() =>
        {
            int count = SkyWatch.Count();
            RadioLog.Add(RadioLogKind.Talk, "PhobosRadarSky_Log".Translate(pawn.LabelShort.Named("NAME"), count.Named("COUNT")).Resolve());
            if (Seen.Wants("radio.sky-watch", pawn)) Seen.Note("radio.sky-watch", pawn, count + " satellites", null,
                new[] { new KeyValuePair<string, double>("satellites", count) });
        });
        yield return watch;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref seat, "PhobosRadio_Seat", IntVec3.Invalid);
    }
}
