using System.Collections.Generic;
using Phobos.Framework.Work;
using Phobos.Radio.Services;
using Phobos.Radio.Work;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Traffic;

/// <summary>
/// The listening watch (Radio 0.610.0; docs/development/signals-intelligence-desk.md, SI6): a colonist with the Radio watch work sits at an intercept desk in the hours it is set for. They hear a
/// call that comes in to the home as well, so nobody else need keep the radio watch meanwhile.
/// <para>Cost: asked when Radio watch work is looked for; a home's stations, a few at most.</para>
/// </summary>
public class WorkGiver_PhobosListeningWatch : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !pawn.Spawned || !RadioUsers.Hears(pawn) || RadioNet.For(pawn.Map).Stations.Count == 0;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        foreach (CompRadio station in RadioNet.For(pawn.Map).Stations)
            if (station.parent.Spawned && station.parent.Map == pawn.Map && ListeningDesks.Wanted(station)) yield return station.parent;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t.IsForbidden(pawn) || !DeskSeats.CanSit(pawn, t) || RadioNet.For(pawn.Map).WantsOperator(t)) return false;
        foreach (Pawn other in pawn.Map.mapPawns.FreeColonistsSpawned)
            if (other != pawn && other.CurJobDef == ListeningDefOf.PhobosRadio_ListeningWatch && other.CurJob.targetA.Thing == t) return false;
        // A subpersona keeps it alone, unless somebody is sent.
        return forced || RadioUpgrades.Figure(t, RadioUpgrades.SubpersonaOperator, 0f) < 1f;
    }

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        Job job = JobMaker.MakeJob(ListeningDefOf.PhobosRadio_ListeningWatch, t);
        job.expiryInterval = RadioRulesDef.Current.watchStintTicks;
        job.checkOverrideOnExpire = true;
        return job;
    }
}

/// <summary>Sitting at an intercept desk (target A) and listening, until the watch's hours are over, it is switched off, or the stint is done.</summary>
public class JobDriver_PhobosListeningWatch : JobDriver_PhobosAtDesk, IBandListener
{
    bool sits;

    public Thing? ListeningAt => sits ? Desk : null;

    public bool ForFun => false;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing));
        yield return GoToDesk(forbiddenFails: true);
        Toil listen = Seated("PhobosRadio_ListeningWatch", () =>
        {
            sits = true;
            RadioWatch.MarkDirty(pawn.Map);
            if (Seen.Wants("radio.listening-watch", pawn)) Seen.Note("radio.listening-watch", pawn, Desk.LabelShort);
        }, delta =>
        {
            pawn.skills?.Learn(SkillDefOf.Intellectual, PhobosTrafficRulesDef.Current.listeningXpPerTick * delta);
            if (pawn.IsHashIntervalTick(Ears.LookTicks, delta)
                && (Desk.TryGetComp<CompRadio>() is not { } station || !ListeningDesks.Wanted(station) || RadioNet.For(pawn.Map).WantsOperator(Desk))) EndJobWith(JobCondition.Succeeded);
        });
        listen.defaultCompleteMode = ToilCompleteMode.Never;
        listen.socialMode = RandomSocialMode.Off;
        listen.AddFinishAction(() =>
        {
            sits = false;
            if (pawn.Spawned) RadioWatch.MarkDirty(pawn.Map);
        });
        yield return listen;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref sits, "PhobosRadio_Listens");
    }
}

/// <summary>
/// Scanning the bands (Radio 0.610.0; docs/development/radio-everyday-and-radar.md, RE1): a colonist turns the dial of a shortwave desk for fun. No radio friend and no intercept desk is needed, and
/// nothing is made up for them to find: whatever really goes by on the band they are on is written down as any listener's is.
/// <para>Cost: asked only when the game seeks recreation for a colonist; the nearest free desk, and its antennas.</para>
/// </summary>
public class JoyGiver_PhobosScanBands : JoyGiver
{
    public override Job? TryGiveJob(Pawn pawn)
    {
        if (!pawn.Spawned || pawn.Map is not { } map || !RadioUsers.Hears(pawn)) return null;
        if (RadioAdvice.NearestDesk(pawn, RadioNet.For(map), forCall: false) is not { } desk || desk.TryGetComp<CompRadio>() is not { } station) return null;
        // Somebody on the listening watch has the receiver.
        foreach (Pawn other in map.mapPawns.FreeColonistsSpawned)
            if (other != pawn && other.jobs?.curDriver is IBandListener && other.CurJob.targetA.Thing == desk) return null;
        return ListeningDesks.NodesOf(station).Count == 0 ? null : JobMaker.MakeJob(def.jobDef, desk);
    }
}

/// <summary>At a shortwave desk (target A), going through the bands for the job's time, as recreation. One line of the radio log says what they heard, if anything.</summary>
public class JobDriver_PhobosScanBands : JobDriver_PhobosAtDesk, IBandListener
{
    bool sits;
    int heard;

    public Thing? ListeningAt => sits ? Desk : null;

    public bool ForFun => true;

    /// <summary>A call was made out while they sat there.</summary>
    internal void Heard() => heard++;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing));
        yield return GoToDesk(forbiddenFails: true);
        Toil scan = Seated("PhobosRadio_ScanBands", () =>
        {
            sits = true;
            RadioWatch.MarkDirty(pawn.Map);
        }, delta => JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None, 1f, Desk as Building));
        scan.defaultCompleteMode = ToilCompleteMode.Delay;
        scan.defaultDuration = job.def.joyDuration;
        scan.WithProgressBarToilDelay(TargetIndex.A);
        scan.PlaySustainerOrSound(RadioSoundDefOf.PhobosRadio_ShortwaveTuning);
        scan.AddFinishAction(() =>
        {
            sits = false;
            if (!pawn.Spawned) return;
            RadioWatch.MarkDirty(pawn.Map);
            if (heard > 0) RadioLog.Add(RadioLogKind.World, "PhobosRadioListening_Scanned".Translate(pawn.LabelShort.Named("PAWN"), heard.Named("COUNT")).Resolve());
            if (Seen.Wants("radio.bands-scanned", pawn)) Seen.Note("radio.bands-scanned", pawn, Desk?.LabelShort ?? "", null, new[] { new KeyValuePair<string, double>("heard", heard) });
        });
        yield return scan;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref sits, "PhobosRadio_Listens");
        Scribe_Values.Look(ref heard, "PhobosRadio_ScanHeard");
    }
}

[DefOf]
public static class ListeningDefOf
{
    public static JobDef PhobosRadio_ListeningWatch = null!;

    static ListeningDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ListeningDefOf));
}
