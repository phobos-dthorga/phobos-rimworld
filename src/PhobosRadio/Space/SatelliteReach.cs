using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.Services;

/// <summary>
/// The satellites a call to a far town goes through, in order, and whose channels it takes there. <paramref name="Ground"/> (Radio 0.181.0): the far ground station it goes
/// up from, which microwave links join to <paramref name="Home"/>; null where our own radio hears the first satellite.
/// </summary>
public sealed record SatelliteWay(IReadOnlyList<RelayNode> Satellites, object Holder, ChannelKindDef Kind, RelayNode Home, RelayNode? Ground = null)
{
    /// <summary>Every relay it takes a channel at: the ground station first.</summary>
    public IEnumerable<RelayNode> Relays => Ground == null ? Satellites : Satellites.Prepend(Ground);

    /// <summary>Their names, for a line to the player.</summary>
    public string Names => Satellites.Select(satellite => satellite.Label).ToCommaList(useAnd: true);
}

/// <summary>
/// Far towns by satellite (Radio 0.139.0; docs/development/radio-everywhere.md, RV4; the owner's card of 2 Dec 2026, "Far towns by satellite"): a
/// town anywhere on the planet, reached through one of the player's satellites that a place hears now, or through that one and a second in sight
/// of it. The search near home (<see cref="FactionDoctors"/>) drops towns beyond its hundred tiles, so a satellite over both was never asked.
/// <para>Cost: nothing with no satellite. Asked only where the ground has no clean line, and kept a tenth of a game hour, since a satellite moves
/// on: for each place, one link budget an antenna a satellite above its horizon, and one a pair of satellites; for each faction, one sum of three
/// products a town a satellite, then one link budget a satellite, to the nearest town beneath it. For a home, one link budget more for each of its far ground
/// stations and each satellite above theirs (Radio 0.181.0).</para>
/// </summary>
public static class SatelliteReach
{
    /// <summary>How long an answer is kept, in ticks: a tenth of a game hour, in which a low satellite moves some ten degrees.</summary>
    const int KeepTicks = 250;

    /// <summary>What a place hears overhead: the satellites of one way up, our own first hop, and what the way has to spare at the last of them.</summary>
    sealed record Overhead(IReadOnlyList<RelayNode> Satellites, LinkEvaluation First, double MarginDb, RelayNode Home, RelayNode? Ground = null);

    static readonly Phobos.Framework.Persistence.TickCache<string, List<RelayNode>> inOrbit = new(KeepTicks, 1);
    static readonly Phobos.Framework.Persistence.TickCache<(object Origin, bool Faint), List<Overhead>> overhead = new(KeepTicks, 128);
    static readonly Phobos.Framework.Persistence.TickCache<(object Origin, Faction? Only, AskFor Ask, bool Faint), FactionDoctorLink?> found = new(KeepTicks, 256);

    /// <summary>Every satellite of the player's that works now.</summary>
    static List<RelayNode> InOrbit() => inOrbit.Get("", static _ => new SatelliteRelaySource().Nodes().ToList());

    /// <summary>
    /// The best town by satellite from this place among the factions <paramref name="asks"/> lets through, an ally before any other, or null.
    /// <paramref name="origin"/> is what its answer is kept under; <paramref name="froms"/> its radios, asked only when there is a satellite. Every hop is workable, or with
    /// <paramref name="faint"/> (Radio 0.178.0) in touch at all, where words are counted.
    /// </summary>
    public static FactionDoctorLink? Best(object origin, System.Func<IReadOnlyList<RelayNode>> froms, Faction? only, AskFor ask, System.Predicate<Faction> asks,
        bool faint = false)
    {
        List<RelayNode> satellites = InOrbit();
        if (satellites.Count == 0) return null;
        return found.Get((origin, only, ask, faint), key =>
        {
            object holder = (origin, "PhobosRadioSatellite");
            IReadOnlyList<RelayNode> ends = froms();
            if (ends.Count == 0) return null;
            List<Overhead> ways = overhead.Get((origin, faint), _ => Hear(ends, satellites, holder, faint));
            return ways.Count == 0 ? null : Search(ways, asks, holder, ends[0].End.Kind, faint);
        });
    }

    static bool Carries(LinkEvaluation link, bool faint) => faint ? link.InTouch : link.Workable;

    /// <summary>The satellites these radios hear now, and those that one of them hears in turn.</summary>
    static List<Overhead> Hear(IReadOnlyList<RelayNode> ends, List<RelayNode> satellites, object holder, bool faint)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        ChannelKindDef kind = ends[0].End.Kind;
        var best = new Dictionary<object, Overhead>();
        // Radio 0.181.0: what the home's far ground stations hear, by the microwave links between.
        var grounds = new List<(RelayNode Node, double SpareDb)>();
        if (Backbone.All.Count > 0)
            foreach (RelayNode ground in GroundStations.Relays())
                if (RelayNodes.ByMicrowave(ends[0], ground, rules) is { } spare && RelayNodes.HasRoomFor(ground, kind, holder)) grounds.Add((ground, spare));
        foreach (RelayNode satellite in satellites)
        {
            // A satellite with every channel taken is passed over, as any full relay.
            if (!RelayNodes.HasRoomFor(satellite, kind, holder)) continue;
            LinkEvaluation? up = null;
            foreach (RelayNode end in ends)
                if (LinkBudgetService.EvaluateWorld(end, satellite, rules) is { } link && Carries(link, faint) && (up == null || link.MarginDb > up.MarginDb)) up = link;
            Overhead? way = up == null ? null : new Overhead(new[] { satellite }, up, up.MarginDb, ends[0]);
            // The home's own station while it hears well: the links and the relay stay free for others.
            if (way == null || way.MarginDb < rules.cleanDb)
                foreach ((RelayNode ground, double spare) in grounds)
                    if (LinkBudgetService.EvaluateWorld(ground, satellite, rules) is { } far && Carries(far, faint) && System.Math.Min(spare, far.MarginDb) is var margin
                        && (way == null || margin > way.MarginDb)) way = new Overhead(new[] { satellite }, far, margin, ends[0], ground);
            if (way != null) best[satellite.Owner] = way;
        }
        foreach (Overhead way in best.Values.ToList())
        {
            RelayNode first = way.Satellites[0];
            foreach (RelayNode second in satellites)
            {
                if (second.Owner == first.Owner || !RelayNodes.HasRoomFor(second, kind, holder)) continue;
                if (LinkBudgetService.EvaluateWorld(first, second, rules) is not { } across || !Carries(across, faint)) continue;
                double margin = System.Math.Min(way.MarginDb, across.MarginDb);
                if (best.TryGetValue(second.Owner, out Overhead? held) && held.MarginDb >= margin) continue;
                best[second.Owner] = way with { Satellites = new[] { first, second }, MarginDb = margin };
            }
        }
        return best.Values.ToList();
    }

    static FactionDoctorLink? Search(List<Overhead> ways, System.Predicate<Faction> asks, object holder, ChannelKindDef kind, bool faint)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        var asked = new Dictionary<Faction, bool>();
        var allies = new List<(Settlement Town, Vector3 Up)>();
        var others = new List<(Settlement Town, Vector3 Up)>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { } faction || !WorldPlaces.OnSurface(town.Tile)) continue;
            if (!asked.TryGetValue(faction, out bool ring)) asked[faction] = ring = asks(faction);
            if (!ring || !SettlementRadios.WorksSatellites(town)) continue;
            (FactionDoctors.StandingOf(faction) == FactionStanding.Ally ? allies : others).Add((town, Find.WorldGrid.GetTileCenter(town.Tile).normalized));
        }
        return Through(ways, allies, rules, holder, kind, faint) ?? Through(ways, others, rules, holder, kind, faint);
    }

    /// <summary>The best town of these, each satellite asked only about the nearest beneath it.</summary>
    static FactionDoctorLink? Through(List<Overhead> ways, List<(Settlement Town, Vector3 Up)> towns, RadioRulesDef rules, object holder, ChannelKindDef kind,
        bool faint)
    {
        FactionDoctorLink? best = null;
        if (towns.Count == 0) return null;
        foreach (Overhead way in ways)
        {
            RelayNode last = way.Satellites[way.Satellites.Count - 1];
            Vector3 up = ((ISpaceNode)last.Owner).Direction;
            Settlement? nearest = null;
            float most = float.NegativeInfinity;
            foreach (var (town, at) in towns)
            {
                float near = Vector3.Dot(up, at);
                if (near <= most) continue;
                most = near;
                nearest = town;
            }
            if (nearest == null || SettlementRadios.EndTowardSky(nearest) is not { } end) continue;
            if (LinkBudgetService.EvaluateWorld(last, end, rules) is not { } down || !Carries(down, faint)) continue;
            double margin = System.Math.Min(way.MarginDb, down.MarginDb);
            if (best != null && margin <= best.MarginDb) continue;
            var sent = new SatelliteWay(way.Satellites, holder, kind, way.Home, way.Ground);
            // A call that leaves by microwave is on the air at the ground station, not here, as one through any relay so joined.
            best = new FactionDoctorLink(nearest.Faction, nearest, margin, way.First.Band, way.First.Mode, sent.Relays.Count()).WithOurEnd(way.Ground == null ? way.First : null)
                .WithTheirEnd(down) with { Way = sent };
        }
        return best;
    }
}
