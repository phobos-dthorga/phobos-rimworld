using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Radio.Recon;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// A hostile faction whose satellite pictured a great work of the colony's while it was built goes for it first, for a while (Radio 0.573.0; the owner's card
/// yd-raid-first, 28 Dec 2026: "Her first, for a while"; YD29 of docs/development/strategic-submarine-yard.md). Any work others notice
/// (<see cref="PhobosNoticedWorkExtension"/>) is gone for, so another author's ship is too; nothing here names a submarine.
/// <para><b>A time limit, since the work cannot be wrecked</b>: a hit takes only work off the stage under way, so raiders sent for it alone would never move on. They
/// spend at most <see cref="LordJob_PhobosForGreatWork.MostHours"/> hours, then do what the raid would have done without it.</para>
/// <para>They go by the picture (RS20): a roof put up since does not turn them, and the setting "Hostile satellites aim raids" turns this off with the rest.
/// Only where the raiders go first changes; the raid itself (its time, kind, size and arrival) stays the storyteller's (src/AGENTS.md).</para>
/// <para>Cost: once per raid letter, one fact of the knowledge kit for each such work on the map (none in most games); once per raid made, the lords on the map.</para>
/// </summary>
internal static class GreatWorkAim
{
    static (IncidentParms Parms, List<Thing> Works)? pending;

    /// <summary>The letter's line when the raid's faction pictured such a work lately; the works are held for the raid's lords. <paramref name="others"/>: another aim
    /// already says where they go, so this one says that it comes before that.</summary>
    internal static string? LetterLine(IncidentParms parms, bool others)
    {
        if (parms.target is not Map map || parms.faction is not { } faction || !faction.HostileTo(Faction.OfPlayer) || !AimedLords.StrategyLetsAim(parms)) return null;
        List<(Thing Work, int Taken)> works = WatcherSightings.FreshWorks(faction, map);
        if (works.Count == 0) return null;
        pending = (parms, works.Select(static each => each.Work).ToList());
        NamedArgument who = faction.Name.Named("FACTION"), what = works.Select(static each => each.Work.LabelShort).Distinct().ToCommaList(useAnd: true).Named("WORK"),
            ago = (Find.TickManager.TicksGame - works.Max(static each => each.Taken)).ToStringTicksToPeriod().Named("AGO"), hours = LordJob_PhobosForGreatWork.MostHours.Named("HOURS");
        return (others ? "PhobosRadioWork_RaidBeforeThat".Translate(who, what, ago, hours) : "PhobosRadioWork_RaidFirst".Translate(who, what, ago, hours)).Resolve();
    }

    /// <summary>After the raid's lords are made, and any other aim has sent them: raiders who assault the colony spend their first hours on the work.</summary>
    internal static void AfterRaid(IncidentParms parms)
    {
        if (pending is not { } was || was.Parms != parms) return;
        pending = null;
        if (parms.target is not Map map || parms.faction is not { } faction) return;
        List<Thing> works = was.Works.Where(work => work is { Spawned: true } && work.Map == map).ToList();
        if (works.Count == 0) return;
        AimedLords.PutFirst(map, faction, next => new LordJob_PhobosForGreatWork(faction, works, next), raiders =>
        {
            if (RadioMod.Logger.DebugEnabled) RadioMod.Logger.Debug(raiders + " raiders of " + faction.Name + " go first for " + works[0].LabelShort + ", of " + works.Count + " great works they pictured.");
        });
    }

    internal static void Forget() => pending = null;
}

/// <summary>
/// Raiders who spend their first hours on a great work of the colony's (Radio 0.573.0; card yd-raid-first), then do whatever their raid was about to do: another
/// aim's errand, or the game's own assault, kept whole and saved with this. They move on when their time is up, when the work is finished or gone, or once they
/// have undone all there was of the stage under way: there is nothing more to take from it. Where that stage was not begun when they came they still spend their
/// time on it, as they cannot tell. <b>Simplification</b>: they do not give up meanwhile, as on the way to a jammer; they flee, and leave at a peace, as any raid does. Saved with the map as any lord is; its keys are pinned by
/// tests/test_raid_aim_save_keys.py.
/// </summary>
public class LordJob_PhobosForGreatWork : LordJob, ILordAvoidTraps
{
    /// <summary>The longest they spend on it, from the moment the raid comes [O, card yd-raid-first: "for up to three hours"].</summary>
    public const int MostHours = 3;
    /// <summary>How often they look whether anything is left to do there.</summary>
    const int LookTicks = 60;

    Faction? faction;
    List<Thing> works = new();
    float progress; // how much of the stages under way stood when they came, added up
    LordJob? next;
    bool loaded; // not saved: whether a save was loaded while they were at it, for the note they leave (test row 3313)

    public LordJob_PhobosForGreatWork() { }

    public LordJob_PhobosForGreatWork(Faction faction, List<Thing> works, LordJob next)
    {
        this.faction = faction;
        this.works = new List<Thing>(works);
        this.next = next;
        progress = Standing().Sum(static work => work.Progress);
    }

    /// <summary>As the game's assault says of its raiders.</summary>
    public override bool GuiltyOnDowned => true;

    /// <summary>A smart raid keeps away from traps on the way to the work too.</summary>
    public float AvoidTrapRatio => (next as ILordAvoidTraps)?.AvoidTrapRatio ?? 0f;

    /// <summary>The works that still stand here unfinished.</summary>
    IEnumerable<IPhobosNoticedWork> Standing()
    {
        foreach (Thing thing in works)
            if (thing is { Spawned: true } && NoticedWorks.Of(thing) is { BeingBuilt: true } work) yield return work;
    }

    bool NothingLeft()
    {
        bool any = false;
        float left = 0f;
        foreach (IPhobosNoticedWork work in Standing())
        {
            any = true;
            left += work.Progress;
        }
        return !any || progress > 0f && left <= 0f;
    }

    public override StateGraph CreateGraph()
    {
        works ??= new List<Thing>();
        var graph = new StateGraph();
        var atWork = new LordToil_AssaultThings(works);
        graph.AddToil(atWork);
        StateGraph then = graph.AttachSubgraph((next ?? new LordJob_AssaultColony(faction)).CreateGraph());
        var on = new Transition(atWork, then.StartingToil);
        on.AddTrigger(new Trigger_TicksPassed(MostHours * GenDate.TicksPerHour));
        on.AddTrigger(new Trigger_TickCondition(NothingLeft, LookTicks));
        on.AddPreAction(new TransitionAction_Custom(MovedOn));
        graph.AddTransition(on);
        if (faction == null) return graph;
        // Peace made meanwhile: the game's assault leaves at that moment, and only its own toils listen for it.
        var leave = new LordToil_ExitMap(LocomotionUrgency.Jog, canDig: false, interruptCurrentJob: true) { useAvoidGrid = true };
        graph.AddToil(leave);
        var peace = new Transition(atWork, leave);
        peace.AddTrigger(new Trigger_BecameNonHostileToPlayer());
        peace.AddPreAction(new TransitionAction_Message("MessageRaidersLeaving".Translate(faction.def.pawnsPlural.CapitalizeFirst(), faction.Name)));
        graph.AddTransition(peace);
        return graph;
    }

    /// <summary>They turn from the work to the rest of their raid: the player is told, and the time they spent is read back.</summary>
    void MovedOn()
    {
        string what = works.Where(static thing => thing is { Spawned: true }).Select(static thing => thing.LabelShort).Distinct().ToCommaList(useAnd: true, emptyIfNone: true);
        if (faction != null && what.Length > 0)
            Messages.Message("PhobosRadioWork_RaidMovesOn".Translate(faction.Name.Named("FACTION"), what.Named("WORK")), new LookTargets(lord.ownedPawns), MessageTypeDefOf.ThreatSmall);
        float hours = lord.ticksInToil / (float)GenDate.TicksPerHour;
        bool held = hours <= MostHours + 0.1f;
        float left = Standing().Sum(static work => work.Progress);
        string why = NothingLeft() ? "nothing left" : "time up", how = loaded ? "after a load" : why;
        if (Seen.WantsResult("radio.great-work-raid-over", held, null, how))
            Seen.Result("radio.great-work-raid-over", held, null, faction?.Name + ", " + what + ", " + why, how, new[]
                { new KeyValuePair<string, double>("hours", hours), new KeyValuePair<string, double>("came", progress), new KeyValuePair<string, double>("left", left),
                    new KeyValuePair<string, double>("undone", progress - left) });
    }

    public override void ExposeData()
    {
        Scribe_References.Look(ref faction, "PhobosFaction");
        Scribe_Collections.Look(ref works, "PhobosWorks", LookMode.Reference);
        Scribe_Values.Look(ref progress, "PhobosProgress");
        Scribe_Deep.Look(ref next, "PhobosNext");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        loaded = true;
        works ??= new List<Thing>();
        works.RemoveAll(static thing => thing == null);
    }
}
