using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Debug;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Places;
using Phobos.Industry.Rules;
using Phobos.Radio.Work;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Industry.Prospecting;

/// <summary>
/// What people at a bench made of the ground between the surveys, for one resource (D'thorga Industry 0.21.0; PR13 in docs/development/world/prospecting.md; made since 0.23.0, and
/// saved as seven bytes a tile). <b>Every key here is in saves: never rename one.</b>
/// </summary>
public sealed class GroundEstimates : IExposable
{
    public string resource = "";
    /// <summary>Who made them, and when, in absolute ticks.</summary>
    public string by = "";
    public long at;
    Dictionary<int, GroundEstimate> made = new();

    public IEnumerable<int> Tiles => made.Keys;
    public int Count => made.Count;
    /// <summary>How many of them are fair or rich.</summary>
    public int Good => made.Values.Count(static one => ProspectRule.Grade(one.Ratio) >= GroundGrade.Fair);

    public void Add(int tile, GroundEstimate one) => made[tile] = one;

    public GroundEstimate? Of(int tile) => made.TryGetValue(tile, out GroundEstimate one) ? one : null;

    public void ExposeData()
    {
        Scribe_Values.Look(ref resource, "resource", "");
        Scribe_Values.Look(ref by, "by", "");
        Scribe_Values.Look(ref at, "at");
        byte[]? bytes = Scribe.mode == LoadSaveMode.Saving ? ProspectRule.PackEstimates(made) : null;
        DataExposeUtility.LookByteArray(ref bytes, "made");
        if (Scribe.mode == LoadSaveMode.LoadingVars) made = ProspectRule.UnpackEstimates(bytes);
    }
}

/// <summary>
/// An estimate in the making (D'thorga Industry 0.23.0; PR13): one resource at a time, ordered at the survey desk, worked on by as many researchers as have a bench to sit at, and
/// then worked out from the ground known round each tile. Saved with the surveys.
/// <para>Cost: nothing with none ordered. While people sit over it, a sum at each of their steps. Then <see cref="TilesATick"/> known tiles a tick, each with the 126 round it,
/// until all are done: a hundred ticks or so for a thousand.</para>
/// </summary>
public sealed class EstimateWork : IExposable
{
    /// <summary>How many known tiles are gone round each tick [A].</summary>
    const int TilesATick = 10;

    public string resource = "";
    /// <summary>Hours worked, and who worked last.</summary>
    public float done;
    public string by = "";

    // The sums while they are being made, begun again after a load. Not saved.
    List<int>? known;
    int next;
    readonly Dictionary<int, EstimateSum> sums = new();
    // The rings round one tile, used again for each. Not saved.
    static readonly HashSet<int> gone = new();
    static List<PlanetTile> ring = new(), further = new();
    static readonly List<PlanetTile> beside = new();

    public ProspectResource? What => ProspectResource.Of(resource);

    public static float Needed => (float)ProspectRule.EstimateHours(GameComponent_PhobosGroundSurveys.Current is { } surveys ? surveys.SurveyedCount + surveys.LookedCount : 0);

    public float Part => Mathf.Clamp01(done / Needed);

    /// <summary>Whether people are still wanted at a bench for it.</summary>
    public bool WantsWork => done < Needed;

    public void Work(Pawn pawn, float hours)
    {
        done += hours;
        by = pawn.LabelShortCap;
    }

    /// <summary>A step of the sums, once the work is done. Answers the estimates when they are whole.</summary>
    public GroundEstimates? Step(GameComponent_PhobosGroundSurveys surveys)
    {
        if (What is not { } what) return null;
        using (PhobosTiming.Measure("ground estimate"))
        {
            known ??= surveys.KnownTiles.ToList();
            PlanetLayer layer = Find.WorldGrid.Surface;
            for (int i = 0; i < TilesATick && next < known.Count; i++, next++) Round(what, surveys, new PlanetTile(known[next], layer));
            if (next < known.Count) return null;
            var made = new GroundEstimates { resource = resource, by = by, at = Find.TickManager.TicksAbs };
            foreach ((int tile, EstimateSum sum) in sums)
                if (sum.Made is { } one) made.Add(tile, one);
            return made;
        }
    }

    /// <summary>What one known tile says of the unknown ones round it: an exact figure where it was surveyed, the middle of its grade where it was only looked at.</summary>
    void Round(ProspectResource what, GameComponent_PhobosGroundSurveys surveys, PlanetTile from)
    {
        ProspectReading reading = what.Read(from);
        double ratio = surveys.KnownOf(from) == GroundKnown.Surveyed ? reading.Ratio : ProspectRule.Middle(reading.Grade);
        gone.Clear();
        ring.Clear();
        gone.Add(from.tileId);
        ring.Add(from);
        for (int away = 1; away <= (int)ProspectRule.EstimateReach; away++)
        {
            further.Clear();
            foreach (PlanetTile tile in ring)
            {
                beside.Clear();
                Find.WorldGrid.GetTileNeighbors(tile, beside);
                foreach (PlanetTile one in beside)
                {
                    if (!gone.Add(one.tileId)) continue;
                    further.Add(one);
                    if (surveys.KnownOf(one) == GroundKnown.Not && GameComponent_PhobosGroundSurveys.Surveyable(one))
                        sums[one.tileId] = sums.GetValueOrDefault(one.tileId).With(new NearbyGround(away, ratio));
                }
            }
            (ring, further) = (further, ring);
        }
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref resource, "resource", "");
        Scribe_Values.Look(ref done, "done");
        Scribe_Values.Look(ref by, "by", "");
    }
}

/// <summary>
/// Sitting over an estimate at a research bench (D'thorga Industry 0.23.0; PR13): the game's Research work, above its own research and below pictures that wait to be read.
/// <para>Cost: with none ordered, one look when a researcher looks for work.</para>
/// </summary>
public class WorkGiver_PhobosGroundEstimate : WorkGiver_Scanner
{
    static EstimateWork? Wanted => GameComponent_PhobosGroundSurveys.Current?.Estimating is { WantsWork: true } work ? work : null;

    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.ResearchBench);
    public override bool Prioritized => true;
    public override bool ShouldSkip(Pawn pawn, bool forced = false) => Wanted == null;

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) => Wanted != null && t is Building_ResearchBench
        && pawn.CanReserve(t, 1, -1, null, forced) && (!t.def.hasInteractionCell || pawn.CanReserveSittableOrSpot(t.InteractionCell, forced))
        && new HistoryEvent(HistoryEventDefOf.Researching, pawn.Named(HistoryEventArgsNames.Doer)).Notify_PawnAboutToDo_Job();

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false) => Wanted == null ? null : JobMaker.MakeJob(IndustryDefOf.PhobosIndustry_EstimateGround, t);

    public override float GetPriority(Pawn pawn, TargetInfo t) => t.Thing.GetStatValue(StatDefOf.ResearchSpeedFactor);
}

/// <summary>That work itself: what is done is kept with the estimate, so several sit over it at once, each at a bench, and anyone may go on with it.</summary>
public class JobDriver_PhobosGroundEstimate : JobDriver_PhobosAtResearchBench
{
    static EstimateWork? Wanted => GameComponent_PhobosGroundSurveys.Current?.Estimating;

    public override string GetReport() => job.def.reportString.Formatted((Wanted?.What?.Label ?? "?").Named("WHAT")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);
        yield return AtBench("PhobosIndustry_EstimateGround", static () => Wanted == null, delta =>
        {
            if (Wanted is not { WantsWork: true } work)
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }
            work.Work(pawn, delta * pawn.GetStatValue(StatDefOf.ResearchSpeed) * (Bench?.GetStatValue(StatDefOf.ResearchSpeedFactor) ?? 1f) / GenDate.TicksPerHour);
        }, static () => Wanted?.Part ?? 1f);
    }
}

/// <summary>Ordering an estimate, and what is said of it (PR13).</summary>
static class EstimateOrders
{
    /// <summary>Why nobody can sit over an estimate of a resource now; null when somebody can.</summary>
    public static string? Refusal(GameComponent_PhobosGroundSurveys surveys)
    {
        if (RealisticOres.Active) return "PhobosIndustry_SurveyScanner".Translate().Resolve();
        int known = surveys.SurveyedCount + surveys.LookedCount;
        if (known < ProspectRule.LeastKnown) return "PhobosProspect_EstimateTooFew".Translate(ProspectRule.LeastKnown.Named("LEAST"), known.Named("KNOWN")).Resolve();
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && map.listerThings.ThingsInGroup(ThingRequestGroup.ResearchBench).Any(static bench => bench.Faction == Faction.OfPlayer)) return null;
        return "PhobosProspect_EstimateNoBench".Translate().Resolve();
    }

    /// <summary>It is worked out: written down, and told.</summary>
    public static void Finish(GameComponent_PhobosGroundSurveys surveys, GroundEstimates made, ProspectResource what)
    {
        surveys.Estimated(made);
        int good = made.Good;
        Messages.Message("PhobosProspect_EstimateDone".Translate(made.by.Named("BY"), what.Label.Named("WHAT"), made.Count.Named("COUNT"), good.Named("GOOD")).Resolve(),
            MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("industry.ground-estimated", null))
            Seen.Note("industry.ground-estimated", null, what.Label + " by " + made.by, null, new[] { new KeyValuePair<string, double>("tiles", made.Count), new KeyValuePair<string, double>("good", good) });
    }
}
