using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>The satellites a call to a far town goes through, in order, and whose channels it takes there.</summary>
public sealed record SatelliteWay(IReadOnlyList<RelayNode> Satellites, object Holder, ChannelKindDef Kind)
{
    /// <summary>Their names, for a line to the player.</summary>
    public string Names => Satellites.Select(satellite => satellite.Label).ToCommaList(useAnd: true);
}

/// <summary>
/// Far towns by satellite (Radio 0.139.0; docs/development/radio-everywhere.md, RV4; the owner's card of 2 Dec 2026, "Far towns by satellite"): a
/// town anywhere on the planet, reached through one of the player's satellites that a place hears now, or through that one and a second in sight
/// of it. The search near home (<see cref="FactionDoctors"/>) drops towns beyond its hundred tiles, so a satellite over both was never asked.
/// <para>Cost: nothing with no satellite. Asked only where the ground has no clean line, and kept a tenth of a game hour, since a satellite moves
/// on: for each place, one link budget an antenna a satellite above its horizon, and one a pair of satellites; for each faction, one sum of three
/// products a town a satellite, then one link budget a satellite, to the nearest town beneath it.</para>
/// </summary>
public static class SatelliteReach
{
    /// <summary>How long an answer is kept, in ticks: a tenth of a game hour, in which a low satellite moves some ten degrees.</summary>
    const int KeepTicks = 250;

    /// <summary>What a place hears overhead: the satellites of one way up, our own first hop, and what the way has to spare at the last of them.</summary>
    sealed record Overhead(IReadOnlyList<RelayNode> Satellites, LinkEvaluation First, double MarginDb);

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
        var direct = new List<Overhead>();
        foreach (RelayNode satellite in satellites)
        {
            // A satellite with every channel taken is passed over, as any full relay.
            if (!RelayNodes.HasRoomFor(satellite, kind, holder)) continue;
            LinkEvaluation? up = null;
            foreach (RelayNode end in ends)
                if (LinkBudgetService.EvaluateWorld(end, satellite, rules) is { } link && Carries(link, faint) && (up == null || link.MarginDb > up.MarginDb)) up = link;
            if (up == null) continue;
            var way = new Overhead(new[] { satellite }, up, up.MarginDb);
            direct.Add(way);
            best[satellite.Owner] = way;
        }
        foreach (Overhead way in direct)
        {
            RelayNode first = way.Satellites[0];
            foreach (RelayNode second in satellites)
            {
                if (second.Owner == first.Owner || !RelayNodes.HasRoomFor(second, kind, holder)) continue;
                if (LinkBudgetService.EvaluateWorld(first, second, rules) is not { } across || !Carries(across, faint)) continue;
                double margin = System.Math.Min(way.MarginDb, across.MarginDb);
                if (best.TryGetValue(second.Owner, out Overhead? held) && held.MarginDb >= margin) continue;
                best[second.Owner] = new Overhead(new[] { first, second }, way.First, margin);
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
            if (!ring) continue;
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
            best = new FactionDoctorLink(nearest.Faction, nearest, margin, way.First.Band, way.First.Mode, way.Satellites.Count).WithOurEnd(way.First).WithTheirEnd(down) with
            {
                Way = new SatelliteWay(way.Satellites, holder, kind),
            };
        }
        return best;
    }
}
