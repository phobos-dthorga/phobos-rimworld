using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.Framework.WorldMap;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Buildings;

// A great work that others notice (Framework 0.937.0; YD29 of docs/development/strategic-submarine-yard.md, SB70). Who knows is kept by the knowledge
// kit, a fact a faction with its day. Three things tell it: whoever walks past and gets home (here), a satellite's picture and the colony's buying (D'thorga
// Signals and Society). Nothing here names a submarine: a power station or a radar site built in stages on a map takes the extension alike.
// It only learns. Nothing here aims, sizes, times, adds or cancels a raid (src/AGENTS.md, the storyteller rule).

/// <summary>On the ThingDef of a thing built in stages: others notice it while it is built. Every figure is authored [A].</summary>
public class PhobosNoticedWorkExtension : DefModExtension
{
    /// <summary>How near its edge a visitor must come to make out what a thing is, where its Def does not say.</summary>
    public const float DefaultSeenCells = 30f;

    /// <summary>How near its edge a visitor must come to make out what it is, in cells, with nothing in between; the same once it is finished, for a thing that launches missiles.</summary>
    public float seenCells = DefaultSeenCells;
    /// <summary>The goods it swallows most of: traders talk about who buys so much of them. None: its buying tells nobody.</summary>
    public PhobosGoodsFamilyDef? boughtFamily;
    /// <summary>The worth bought within <see cref="boughtDays"/> days, in silver, at which they begin to talk.</summary>
    public float boughtWorth = 4000f;
    public int boughtDays = ColonyTradeBook.KeptDays;
    /// <summary>Whether raiders who pictured it lately may go for it first (Framework 0.1053.0). Off, others only know of it, as of the blast furnace [O, 1 Jan 2027].</summary>
    public bool raidersGoForIt = true;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (seenCells < 0f) yield return "seenCells cannot be below 0";
        if (boughtFamily != null && boughtWorth <= 0f) yield return "boughtWorth must be above 0";
        if (boughtDays is < 1 or > ColonyTradeBook.KeptDays) yield return "boughtDays must be 1 to " + ColonyTradeBook.KeptDays;
    }
}

/// <summary>
/// The great works being built at the colony's homes, and who knows of them. A visitor who saw one tells their people once home; one who dies here, or is
/// taken prisoner, or joins the colony, never does. The same visitors tell of a finished thing that launches missiles, a boat at her berth or a silo (Framework 0.981.0; the
/// owner's card wm-visitor-berth): what they tell of that is kept by <see cref="KnownArms"/>.
/// <para>Cost: once a game hour, for each such work or launcher (none in most games), the other factions' people on its map, and a line of sight for each one near it.</para>
/// </summary>
public static class NoticedWorks
{
    /// <summary>What a build in stages in the core asks of this (Framework 0.957.0): set once as the world part starts.</summary>
    sealed class Notices : IPhobosWorkNotices
    {
        public void Gone(Thing work) => NoticedWorks.Gone(work);
        public void Became(Thing was, Thing now) => NoticedWorks.Became(was, now);
        public string? InspectLine(Thing work) => NoticedWorks.InspectLine(work);
        public void Hourly(List<PhobosWorkWitness> witnesses)
        {
            NoticedWorks.Hourly(witnesses);
            SeenPlumes.Hourly();
        }
    }

    internal static void Register() => StagedBuildNotices.Kit = new Notices();

    /// <summary>The share of it that must lie under the open sky for a camera above to make it out [A].</summary>
    public const float OpenShare = 0.25f;

    /// <summary>The colony's works others may notice on a map now, with what notices them.</summary>
    public static IEnumerable<(IPhobosNoticedWork Work, PhobosNoticedWorkExtension Rules)> On(Map map)
    {
        IReadOnlyList<IBuildingWork> all = MapRegistry<IBuildingWork>.On(map);
        for (int i = 0; i < all.Count; i++)
            if (all[i] is IPhobosNoticedWork { BeingBuilt: true } work && work.Building is { Spawned: true } thing && thing.Faction == Faction.OfPlayer
                && thing.def.GetModExtension<PhobosNoticedWorkExtension>() is { } rules) yield return (work, rules);
    }

    /// <summary>Whether a camera above can make a large work out: more than <see cref="OpenShare"/> of it under no roof, and no thick smoke over its middle.</summary>
    public static bool SeenFromAbove(Thing work)
    {
        Map map = work.Map;
        if (!InTheOpen(work)) return false;
        return !map.gasGrid.CalculateGasEffects || map.gasGrid.DensityPercentAt(work.Position, GasType.BlindSmoke) < 0.25f;
    }

    /// <summary>Whether more than <see cref="OpenShare"/> of a building stands under no roof.</summary>
    public static bool InTheOpen(Thing building)
    {
        Map map = building.Map;
        int open = 0, all = 0;
        foreach (IntVec3 cell in building.OccupiedRect())
        {
            all++;
            if (cell.InBounds(map) && !map.roofGrid.Roofed(cell)) open++;
        }
        return all > 0 && open > all * OpenShare;
    }

    // ---- What is known ----

    /// <summary>
    /// A faction learns of a work, with how many of its stages stood. <paramref name="told"/>: the colony can tell that they know. True when that is news to
    /// the colony: it could not tell before. <paramref name="until"/> as the knowledge kit's: null for the way's own lasting.
    /// </summary>
    public static bool Learn(Faction faction, Thing work, PhobosWayOfLearningDef way, int stages, bool told, int? until = null)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return false;
        Knower knower = Known.Of(faction);
        bool toldBefore = kit.Known(knower, Known.Of(work), way) is { } held && Told(held);
        kit.Note(knower, Known.Of(work), way, Find.TickManager.TicksGame, until, new[] { stages, told || toldBefore ? 1 : 0 });
        return told && !toldBefore;
    }

    /// <summary>Whether the colony can tell that a work is known by this fact. Only a way that notes a work says so: what is known of a boat herself, and of where
    /// she is (<see cref="KnownArms"/>), is another matter.</summary>
    internal static bool Told(KnownFact fact) => PhobosWayOfLearningDef.Named(fact.way) is { tellsWhere: false } way && way != KnowledgeDefOf.PhobosFramework_WayArmsKnown
        && (fact.detail.Count > 1 ? fact.detail[1] != 0 : way.colonyTold);

    /// <summary>Whether a faction knows of a work now, by any way.</summary>
    public static bool Knows(Faction faction, Thing work) =>
        GameComponent_PhobosKnowledge.Current is { } kit && kit.About(Known.Of(work)).Any(fact => fact.Knower == Known.Of(faction));

    /// <summary>Whether a faction knows of a work now by this way.</summary>
    public static bool KnowsBy(Faction faction, Thing work, PhobosWayOfLearningDef way) =>
        GameComponent_PhobosKnowledge.Current is { } kit && kit.Knows(Known.Of(faction), Known.Of(work), way);

    /// <summary>Whether the colony can tell that a faction knows of a work: never that of what a satellite it does not know of has seen.</summary>
    static bool ToldKnows(Faction faction, Thing work) =>
        GameComponent_PhobosKnowledge.Current is { } kit && kit.About(Known.Of(work)).Any(fact => fact.Knower == Known.Of(faction) && Told(fact));

    /// <summary>The line for its inspect pane: whom the colony can tell know of it, and how; null for nobody.</summary>
    public static string? InspectLine(Thing work)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return null;
        List<string>? who = null;
        foreach (IGrouping<int, PhobosKnownFact> each in kit.About(Known.Of(work)).Where(static fact => fact.knowerKind == KnowerKind.Faction && Told(fact)).GroupBy(static fact => fact.knower))
        {
            PhobosKnownFact newest = each.OrderByDescending(static fact => fact.learned).First();
            if (Known.FactionOf(newest) is not { defeated: false } faction) continue;
            (who ??= new List<string>()).Add("PhobosNoticedWork_One".Translate(faction.Name.Named("FACTION"), (PhobosWayOfLearningDef.Named(newest.way)?.label ?? "").Named("HOW")).Resolve());
        }
        return who == null ? null : "PhobosNoticedWork_KnownTo".Translate(who.ToCommaList(useAnd: true).Named("LIST")).Resolve();
    }

    /// <summary>A work now stands as another thing (a frame gave way to what it becomes): what was known of it is known of that.</summary>
    internal static void Became(Thing was, Thing now)
    {
        GameComponent_PhobosKnowledge.Current?.Move(Known.Of(was), Known.Of(now));
        foreach (PhobosWorkWitness each in Witnesses)
            if (each.work == was.thingIDNumber) each.work = now.thingIDNumber;
        if (was is IPhobosNoticedWork before) Of(now)?.CarriesOn(before.BegunTick);
    }

    /// <summary>A thing as a work others may notice: a frame, or what it became while its last stages are worked; null for anything else.</summary>
    public static IPhobosNoticedWork? Of(Thing thing) => thing as IPhobosNoticedWork ?? (thing as ThingWithComps)?.AllComps.OfType<IPhobosNoticedWork>().FirstOrDefault();

    /// <summary>A work, or what it became, is gone for good: what was known of it goes too.</summary>
    public static void Gone(Thing work)
    {
        GameComponent_PhobosKnowledge.Current?.ForgetAll(Known.Of(work));
        Witnesses.RemoveAll(each => each.work == work.thingIDNumber);
    }

    // ---- Whoever walks past ----

    static readonly List<PhobosWorkWitness> none = new();
    static List<PhobosWorkWitness> Witnesses => Current.Game?.GetComponent<GameComponent_PhobosStagedBuilds>()?.witnesses ?? none;

    internal static void Hourly(List<PhobosWorkWitness> witnesses)
    {
        if (witnesses.Count > 0) Settle(witnesses);
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            foreach ((IPhobosNoticedWork work, PhobosNoticedWorkExtension rules) in On(map))
                Look(map, work.Building, rules.seenCells, work.StagesStanding, PhobosWorkWitness.NotCounted, witnesses);
            foreach ((Thing arms, int launchers) in KnownArms.On(map))
                if (LaunchPoints.HullOf(arms) is not { HiddenFromAbove: true } && Of(arms) is not { BeingBuilt: true })
                    Look(map, arms, arms.def.GetModExtension<PhobosNoticedWorkExtension>()?.seenCells ?? PhobosNoticedWorkExtension.DefaultSeenCells, 0, launchers, witnesses);
        }
    }

    /// <summary>Those who saw a work and are no longer here: home with word of it, or not going home at all.</summary>
    static void Settle(List<PhobosWorkWitness> witnesses)
    {
        for (int i = witnesses.Count - 1; i >= 0; i--)
        {
            PhobosWorkWitness each = witnesses[i];
            // A pawn the game has let go of since a load left alive: a dead one is known below within the hour.
            bool never = each.faction is not { defeated: false } || each.pawn is { } pawn && (pawn.Dead || pawn.Faction != each.faction || pawn.IsPrisonerOfColony || pawn.IsKidnapped());
            if (!never && each.pawn is { MapHeld: not null }) continue;
            witnesses.RemoveAt(i);
            string how = never ? "never told" : "told at home";
            if (!never && Standing(each.work) is { } work) Learn(each.faction!, work, KnowledgeDefOf.PhobosFramework_WayWorkSeen, each.stages, told: true);
            else if (!never && ArmsOf(each.work) is { } arms)
            {
                // Seen finished, or finished while they were on their way: then nobody counted anything.
                KnownArms.Learn(each.faction, arms, KnowledgeDefOf.PhobosFramework_WayWorkSeen, told: true, each.launchers);
                if (Seen.Wants("framework.noticed-arms", null, how))
                    Seen.Note("framework.noticed-arms", null, each.faction!.Name, how, new[] { new KeyValuePair<string, double>("launchers", each.launchers) });
                continue;
            }
            if (Seen.Wants("framework.noticed-work", null, how)) Seen.Note("framework.noticed-work", null, each.faction?.Name ?? "?", how, new[] { new KeyValuePair<string, double>("stages", each.stages) });
        }
    }

    /// <summary>The colony's thing that launches missiles with this ID number, wherever it is now: a boat may have sailed since she was seen.</summary>
    static Thing? ArmsOf(int id) => KnownArms.HeldBy(Faction.OfPlayer).FirstOrDefault(each => each.thingIDNumber == id);

    /// <summary>A work by its ID number, while it stands at a home of the colony's.</summary>
    static Thing? Standing(int id)
    {
        foreach (Map map in Find.Maps)
            foreach ((IPhobosNoticedWork work, _) in On(map))
                if (work.Building.thingIDNumber == id) return work.Building;
        return null;
    }

    /// <summary>Whoever of another faction's can see a thing now: a work with <paramref name="stages"/> of it standing, or, where <paramref name="launchers"/> are counted, a finished one that
    /// launches missiles.</summary>
    static void Look(Map map, Thing thing, float seenCells, int stages, int launchers, List<PhobosWorkWitness> witnesses)
    {
        bool finished = launchers != PhobosWorkWitness.NotCounted;
        CellRect at = thing.OccupiedRect();
        IReadOnlyList<Pawn> people = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < people.Count; i++)
        {
            Pawn pawn = people[i];
            if (pawn.Faction is not { IsPlayer: false, Hidden: false, temporary: false } faction || !pawn.RaceProps.Humanlike || pawn.IsPrisonerOfColony || !pawn.Awake()
                || pawn.Downed || faction.HostileTo(Faction.OfPlayer)) continue;
            IntVec3 near = at.ClosestCellTo(pawn.Position);
            if (!near.InHorDistOf(pawn.Position, seenCells) || !GenSight.LineOfSight(pawn.Position, near, map, CellRect.SingleCell(pawn.Position), at)) continue;
            PhobosWorkWitness? had = witnesses.Find(each => each.pawn == pawn && each.work == thing.thingIDNumber);
            if (had != null)
            {
                if (finished) had.launchers = launchers;
                else had.stages = stages;
                continue;
            }
            // Asked of what the colony can tell: silence would give away that a satellite it does not know of has seen it.
            bool news = !(finished ? KnownArms.Told(thing).Any(each => each.Faction == faction) : ToldKnows(faction, thing))
                && !witnesses.Exists(each => each.faction == faction && each.work == thing.thingIDNumber);
            witnesses.Add(new PhobosWorkWitness { pawn = pawn, faction = faction, work = thing.thingIDNumber, stages = stages, launchers = launchers });
            if (news)
                Messages.Message((finished ? "PhobosNoticedWork_SeenFinished" : "PhobosNoticedWork_Seen").Translate(pawn.LabelShortCap.Named("PAWN"), faction.Name.Named("FACTION"),
                    thing.LabelShort.Named("WORK")), pawn, MessageTypeDefOf.CautionInput, historical: true);
            if (finished)
            {
                if (Seen.Wants("framework.noticed-arms", thing, "seen"))
                    Seen.Note("framework.noticed-arms", thing, pawn.LabelShort + " of " + faction.Name, "seen", new[] { new KeyValuePair<string, double>("launchers", launchers) });
            }
            else if (Seen.Wants("framework.noticed-work", thing, "seen"))
                Seen.Note("framework.noticed-work", thing, pawn.LabelShort + " of " + faction.Name, "seen", new[] { new KeyValuePair<string, double>("stages", stages) });
        }
    }
}
