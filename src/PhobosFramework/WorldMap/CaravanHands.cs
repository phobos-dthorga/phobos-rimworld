using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Who in a caravan can be put to work (Framework 0.399.0; the owner's card of 1 Dec 2026, "colonists and slaves"): one rule for road work,
/// contracts, repairs, jump-starts and cooking on the road, which five copies had answered five ways. A person of the player's faction (a free
/// colonist or a slave), alive and not downed; never a prisoner, a guest or an animal travelling with them. What the work adds (a skill, a work
/// type, the driving seats left free) is the caller's.
/// </summary>
public static class CaravanHands
{
    /// <summary>Whether this caravan member can be put to work.</summary>
    public static bool CanWork(Pawn pawn) => pawn.RaceProps.Humanlike && pawn.Faction == Faction.OfPlayer && !pawn.Dead && !pawn.Downed;

    /// <summary>The caravan's best hand: one who can work and whose <paramref name="skill"/> is not disabled, the most skilled first (with no
    /// skill, the first); <paramref name="also"/> narrows it further. Null with nobody.</summary>
    public static Pawn? Best(Caravan caravan, SkillDef? skill, Func<Pawn, bool>? also = null) => caravan.PawnsListForReading
        .Where(p => CanWork(p) && (skill == null || p.skills?.GetSkill(skill) is { TotallyDisabled: false }) && (also == null || also(p)))
        .OrderByDescending(p => skill == null ? 0 : p.skills!.GetSkill(skill).Level)
        .FirstOrDefault();

    /// <summary>Everybody with a caravan who can be put to work, on foot or in a vehicle (Framework 0.455.0; D'thorga Radio Framework's radar sites had it to themselves).</summary>
    public static IEnumerable<Pawn> All(Caravan caravan) =>
        (CaravanTravel.Aboard is { } aboard ? caravan.PawnsListForReading.Concat(aboard(caravan)) : caravan.PawnsListForReading).Where(CanWork).Distinct();

    /// <summary>The people of another kind of place of the colony's, such as another mod's outpost; null for one that is not its kind. Filled by whoever knows it.</summary>
    public static Func<WorldObject, IEnumerable<Pawn>?>? Elsewhere;

    /// <summary>The colony's people who stay at something on the world map and can be put to work (Framework 0.457.0): a caravan that has halted, or an outpost.</summary>
    public static IEnumerable<Pawn> At(WorldObject here) => here.Faction != Faction.OfPlayer ? Enumerable.Empty<Pawn>()
        : here is Caravan caravan ? CaravanTravel.Halted(caravan) ? All(caravan) : Enumerable.Empty<Pawn>()
        : Elsewhere?.Invoke(here)?.Where(CanWork) ?? Enumerable.Empty<Pawn>();

    /// <summary>How much building a caravan's people do in an hour, in hours of one person of middling skill; nobody who cannot build counts.</summary>
    public static float BuildingPace(Caravan caravan) => All(caravan).Where(static pawn => pawn.skills != null && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Construction))
        .Sum(static pawn => 0.4f + 0.075f * pawn.skills.GetSkill(SkillDefOf.Construction).Level);
}

/// <summary>
/// Whether a caravan stands or travels, and sending it on (Framework 0.455.0). The game's own caravan does it by its pather; a convoy has another of its own, which the vehicles part says here.
/// </summary>
public static class CaravanTravel
{
    /// <summary>Who rides in a caravan's vehicles.</summary>
    public static Func<Caravan, IEnumerable<Pawn>>? Aboard;
    /// <summary>For a convoy: whether it moves now, whether it is on its way somewhere (asleep or waiting too), and sending it to a tile. Null for a caravan on foot.</summary>
    public static Func<Caravan, bool?>? ConvoyMoving;
    public static Func<Caravan, bool?>? ConvoyUnderWay;
    public static Func<Caravan, PlanetTile, bool?>? SendConvoy;

    /// <summary>For a convoy: whether it is on its way by air (Framework 0.896.0).</summary>
    public static Func<Caravan, bool>? ByAir;

    /// <summary>For a convoy: why it stands though it is on its way, or null when nothing holds it (Framework 0.849.0).</summary>
    public static Func<Caravan, string?>? ConvoyStuck;

    /// <summary>Why a caravan that is on its way does not move, in the player's words (Framework 0.849.0); null while it moves, sleeps, or waits only because the player told it to.</summary>
    public static string? Stuck(Caravan caravan) =>
        !UnderWay(caravan) || !Halted(caravan) || caravan.NightResting ? null
        : caravan.ImmobilizedByMass ? "PhobosLines_StuckMass".Translate().Resolve()
        : ConvoyStuck?.Invoke(caravan);

    /// <summary>Whether it stands still now: halted, waiting, or asleep on its way.</summary>
    public static bool Halted(Caravan caravan) => !(ConvoyMoving?.Invoke(caravan) ?? caravan.pather is { MovingNow: true });

    /// <summary>Whether it has somewhere to go, though it may be asleep for the night.</summary>
    public static bool UnderWay(Caravan caravan) => ConvoyUnderWay?.Invoke(caravan) ?? caravan.pather is { Moving: true };

    /// <summary>Sends it to a tile. False where it cannot get there.</summary>
    public static bool SendTo(Caravan caravan, PlanetTile tile) =>
        SendConvoy?.Invoke(caravan, tile) ?? Find.WorldReachability.CanReach(caravan, tile) && caravan.pather.StartPath(tile, null, repathImmediately: true);
}

// Kept in the core when the world map's places moved to the Framework's world part (Framework 0.957.0): a build in stages on a map
// (Buildings/StagedBuild) keeps this shape too, so one idea has one shape.
/// <summary>One of the things a place on the world map is built by: what it takes, how long, and how it looks once it stands.</summary>
public class SiteStage
{
    [MustTranslate] public string label = "";
    public List<ThingDefCountClass> cost = new();
    /// <summary>Its work, in days of one person of middling skill at building.</summary>
    public float personDays = 6f;
    /// <summary>The Construction somebody there must have.</summary>
    public int skill;
    /// <summary>The place's picture on the world map once this stands.</summary>
    [NoTranslate] public string picture = "";
    /// <summary>For a place that makes power: the share of all it can that it makes once this stands.</summary>
    public float makes;

    public string CostText => cost.Select(static one => one.count + " " + one.thingDef.label).ToCommaList(useAnd: true);

    public static IEnumerable<string> Errors(List<SiteStage> stages)
    {
        if (stages.Count == 0) yield return "such a place needs stages";
        if (stages.Exists(static stage => stage.personDays <= 0f || stage.cost.Count == 0)) yield return "each stage needs personDays above 0 and a cost";
    }
}
