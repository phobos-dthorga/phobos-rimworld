using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using Phobos.Framework.Work;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

/// <summary>
/// The watch over a works (Framework 0.1036.0; docs/development/machines-and-chemistry/running-a-works.md, HM341, and the owner's card of 31 Dec 2026, "A short look
/// every six hours"): half an hour at a computer that reaches it, four times a day while it works, by whoever researches. They name what will reach a limit in the
/// hours ahead; with nobody at the chair the works goes on as it did, and its alarms still sound.
/// </summary>
public static class WorksWatch
{
    /// <summary>How long a look takes: half an hour [O].</summary>
    public const int Ticks = GenDate.TicksPerHour / 2;
    /// <summary>The lines a message names before it only counts them.</summary>
    const int MostNamed = 3;

    public static double Ahead(Pawn pawn) => DriftRule.Ahead(pawn.skills?.GetSkill(SkillDefOf.Intellectual).Level ?? 0);

    /// <summary>Why nobody need sit down at this computer now, or null.</summary>
    public static string? NotWanted(Thing desk, bool forced)
    {
        (IReadOnlyList<List<CompPhobosPlant>> works, string? why) = WorksDesks.Reach(desk);
        if (why != null) return why;
        if (!works.Any(static one => one.Exists(static plant => plant.WorthWatching))) return "PhobosDesk_NothingToWatch".Translate().Resolve();
        return forced || works.Any(static one => one.Exists(static plant => plant.WatchDue)) ? null : "PhobosDesk_LookedAlready".Translate().Resolve();
    }

    /// <summary>Whether somebody sits at another computer that reaches the same works, or walks to one: one pair of eyes is enough.</summary>
    public static bool Watched(Thing desk, Pawn but)
    {
        IReadOnlyList<List<CompPhobosPlant>> works = WorksDesks.Reach(desk).works;
        foreach (Pawn pawn in desk.Map.mapPawns.FreeColonistsSpawned)
        {
            if (pawn == but || pawn.CurJobDef != PlantJobDefOf.PhobosFramework_WatchWorks || pawn.CurJob.targetA.Thing is not { Spawned: true } other) continue;
            if (WorksDesks.Reach(other).works.Any(one => works.Any(mine => mine.Contains(one[0])))) return true;
        }
        return false;
    }

    /// <summary>The look is done: every machine the computer reaches has been seen, and what is newly on its way to trouble is said once.</summary>
    public static void Done(Pawn pawn, Thing desk)
    {
        double ahead = Ahead(pawn);
        var lines = new List<string>();
        var on = new List<Thing>();
        int looked = 0;
        foreach (CompPhobosPlant plant in WorksDesks.Reach(desk).works.SelectMany(static one => one))
        {
            looked++;
            foreach (int reading in plant.Watch(pawn.LabelShort, ahead))
            {
                foreach ((int named, Drift drift) in plant.Drifts)
                {
                    if (named != reading) continue;
                    lines.Add("PhobosDesk_DriftAt".Translate(plant.PlainName.CapitalizeFirst().Named("UNIT"), plant.DriftWords(reading, drift).UncapitalizeFirst().Named("DRIFT")).Resolve());
                    if (Seen.Wants("framework.works-drift", plant.parent, plant.Readings[reading].key))
                        Seen.Note("framework.works-drift", plant.parent, plant.parent.def.defName, plant.Readings[reading].key, new[] { new KeyValuePair<string, double>("hours", drift.Hours), new KeyValuePair<string, double>("ahead", ahead) });
                }
                on.Add(plant.parent);
            }
        }
        if (Seen.Wants("framework.works-watch", desk)) Seen.Note("framework.works-watch", desk, looked + " machines", null, new[] { new KeyValuePair<string, double>("machines", looked), new KeyValuePair<string, double>("ahead", ahead) });
        if (lines.Count == 0) return;
        string words = string.Join("\n", lines.Take(MostNamed));
        if (lines.Count > MostNamed) words += "\n" + "PhobosDesk_MoreDrifts".Translate((lines.Count - MostNamed).Named("COUNT")).Resolve();
        Messages.Message("PhobosDesk_Named".Translate(pawn.LabelShort.Named("PAWN")).Resolve() + "\n" + words, new LookTargets(on), MessageTypeDefOf.CautionInput);
    }
}

/// <summary>Research work, before the bench: the look at a works, at a computer that reaches it.</summary>
public class WorkGiver_PhobosWatchWorks : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);
    public override bool ShouldSkip(Pawn pawn, bool forced = false) => Environment.MapRegistry<CompPhobosPlant>.On(pawn.Map).Count == 0;
    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => WorksDesks.On(pawn.Map);

    public override Job? JobOnThing(Pawn pawn, Thing desk, bool forced = false)
    {
        if (!WorksDesks.Is(desk) || desk.IsForbidden(pawn) || desk.IsBurning()) return null;
        if (WorksWatch.NotWanted(desk, forced) is { } why)
        {
            if (forced) JobFailReason.Is(why);
            return null;
        }
        return DeskSeats.CanSit(pawn, desk) && pawn.CanReserve(desk, 1, -1, null, forced) && !WorksWatch.Watched(desk, pawn) ? JobMaker.MakeJob(PlantJobDefOf.PhobosFramework_WatchWorks, desk) : null;
    }
}

/// <summary>Sits at the computer for half an hour with the gauges of the whole works.</summary>
public class JobDriver_PhobosWatchWorks : JobDriver_PhobosSeated
{
    /// <summary>Intellectual experience a tick, as the game's research gives.</summary>
    const float LearnPerTick = 0.1f;

    // One chair and one screen: one pair of eyes.
    protected override bool HoldsDesk => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnBurningImmobile(TargetIndex.A);
        yield return GoToDesk(forbiddenFails: true);
        Toil watch = SitAtDesk("PhobosWatchWorks", tick: delta => pawn.skills?.Learn(SkillDefOf.Intellectual, LearnPerTick * delta));
        watch.defaultCompleteMode = ToilCompleteMode.Delay;
        watch.defaultDuration = WorksWatch.Ticks;
        watch.WithProgressBarToilDelay(TargetIndex.A);
        watch.activeSkill = static () => SkillDefOf.Intellectual;
        watch.FailOn(() => WorksDesks.Reach(Desk).why != null);
        yield return watch;
        yield return Toils_General.Do(() => WorksWatch.Done(pawn, Desk));
    }
}

/// <summary>What the last look at a works named and is still on its way (HM341).</summary>
public class Alert_PhobosDrift : Alert_PhobosNamed
{
    public Alert_PhobosDrift() : base("PhobosDesk_AlertLabel".Translate()) { }

    protected override TaggedString Intro => "PhobosDesk_AlertDesc".Translate();
    protected override int RecheckTicks => 250;

    protected override void Collect()
    {
        foreach (Map map in Find.Maps)
        {
            IReadOnlyList<CompPhobosPlant> plants = Environment.MapRegistry<CompPhobosPlant>.On(map);
            for (int i = 0; i < plants.Count; i++)
            {
                if (plants[i].Drifts.Count == 0 || plants[i].parent.Faction != Faction.OfPlayer) continue;
                foreach ((int reading, Drift drift) in plants[i].Drifts)
                    Name(plants[i].parent, "PhobosDesk_DriftAt".Translate(plants[i].PlainName.CapitalizeFirst().Named("UNIT"), plants[i].DriftWords(reading, drift).UncapitalizeFirst().Named("DRIFT")).Resolve());
            }
        }
    }
}
