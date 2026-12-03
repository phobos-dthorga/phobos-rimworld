using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// HF across the whole planet (Radio 0.137.0; docs/development/radio-hf-planet.md, the owner's cards of 2 Dec 2026: "Record, then build all",
/// "Everything planet-wide"): the settlement the colony's best antenna reaches best by the sky or the ground wave, straight, through no relay.
/// VHF and relays keep their own search near home (<see cref="FactionDoctors"/>).
/// <para>Cost: nothing on its own. A search looks at each settlement of the factions asked about once a band they share, through the kept
/// sky paths (<see cref="HfService.OpenLossDb"/>), and works out the most any antenna could have to spare there; then weighs every antenna in
/// full only at the few places that could be the best (<see cref="HfSearchRule"/>). A faction with fifty towns is about half a millisecond with no
/// path kept, and far less with them (the look-ups timed outside the game, 2 Dec 2026).</para>
/// </summary>
public static class HfReach
{
    static readonly List<Settlement> towns = new();
    static readonly List<RelayNode> ends = new();
    static readonly List<double> bounds = new();

    /// <summary>The ends that work HF, from a place on the ground: the sky is above the ground, which a home in orbit is above.</summary>
    public static List<RelayNode> HfEnds(IReadOnlyList<RelayNode> froms)
    {
        var hf = new List<RelayNode>();
        foreach (RelayNode from in froms)
            if (WorldPlaces.OnSurface(from.Tile) && HasHf(from.End)) hf.Add(from);
        return hf;
    }

    /// <summary>Whether an end works any HF band.</summary>
    public static bool HasHf(RadioEndpoint end)
    {
        foreach (BandDef band in end.Bands) if (band.path == BandPath.Hf) return true;
        return false;
    }

    /// <summary>
    /// The best settlement <paramref name="froms"/> reach by HF among the factions <paramref name="asks"/> lets through, or null: allies before
    /// the others, then the most to spare over every antenna. <paramref name="mode"/> is the stations' own voice, or Morse or digital.
    /// It must be workable, unless a fainter voice call is asked for (<paramref name="faint"/>, where words are counted).
    /// </summary>
    public static FactionDoctorLink? Best(IReadOnlyList<RelayNode> froms, RadioRulesDef rules, System.Predicate<Faction> asks, ModeDef? mode = null,
        bool faint = false)
    {
        List<RelayNode> ours = HfEnds(froms);
        if (ours.Count == 0) return null;
        return Best(ours, rules, asks, mode, faint, allies: true) ?? Best(ours, rules, asks, mode, faint, allies: false);
    }

    static FactionDoctorLink? Best(List<RelayNode> ours, RadioRulesDef rules, System.Predicate<Faction> asks, ModeDef? mode, bool faint, bool allies)
    {
        PlanetTile tile = ours[0].Tile;
        towns.Clear();
        ends.Clear();
        bounds.Clear();
        Dictionary<BandDef, HfSide> sides = SidesOf(ours, rules);
        double need = NeedOf(ours, mode);
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            // Our own homes first: the game has no relation between a faction and itself, and logs an error when asked (Radio 0.140.0).
            if (town.Faction is not { IsPlayer: false } faction || (FactionDoctors.StandingOf(faction) == FactionStanding.Ally) != allies || !asks(faction)) continue;
            if (town.Tile == tile || !WorldPlaces.SameLayer(tile, town.Tile)) continue;
            float tiles = Find.WorldGrid.ApproxDistanceInTiles(tile, town.Tile);
            if (rules.hfSearchTiles > 0 && tiles > rules.hfSearchTiles) continue;
            if (SettlementRadios.EndOf(town) is not { } end) continue;
            double bound = BoundAt(sides, tile, end, tiles * rules.hfMetresPerWorldTile / 1000.0, need, rules);
            if (double.IsNegativeInfinity(bound)) continue;
            towns.Add(town);
            ends.Add(end);
            bounds.Add(bound);
        }
        if (towns.Count == 0) return null;
        FactionDoctorLink? found = null;
        double best = double.NegativeInfinity;
        double least = faint ? SpeechLines.LeastDb(mode, rules) : rules.workableDb;
        HfSearchRule.Best(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(bounds), least, i =>
        {
            if (LinkTo(ours, ends[i], rules, mode) is not { } link || link.MarginDb < least) return null;
            if (link.MarginDb > best)
            {
                best = link.MarginDb;
                found = new FactionDoctorLink(towns[i].Faction, towns[i], link.MarginDb, link.Band, link.Mode).WithOurEnd(link);
            }
            return link.MarginDb;
        }, out _, out int weighed);
        if (found != null && Seen.Wants("radio.hf-planet", null, found.Mode?.defName))
            Seen.Note("radio.hf-planet", null, found.Faction.Name + ", " + found.Settlement.LabelCap + ", " + found.Band?.label + " by " + found.Our?.AntennaLabel,
                found.Mode?.defName, new[] { new KeyValuePair<string, double>("tiles", Find.WorldGrid.ApproxDistanceInTiles(tile, found.Settlement.Tile)),
                    new KeyValuePair<string, double>("marginDb", found.MarginDb), new KeyValuePair<string, double>("weighed", weighed) });
        return found;
    }

    /// <summary>The best link from any of these ends to one far end, on HF, or null.</summary>
    public static LinkEvaluation? LinkTo(IReadOnlyList<RelayNode> ours, RelayNode end, RadioRulesDef rules, ModeDef? mode)
    {
        LinkEvaluation? best = null;
        foreach (RelayNode from in ours)
        {
            LinkEvaluation? link = LinkBudgetService.EvaluateHfWorld(from.End, from.Tile, from.SiteMetres, end.End, end.Tile, end.SiteMetres, rules, mode);
            if (link != null && (best == null || link.MarginDb > best.MarginDb)) best = link;
        }
        return best;
    }

    /// <summary>What the easiest of our modes to copy needs, for the bound: Morse or digital's own, or the best of the stations' voices.</summary>
    static double NeedOf(List<RelayNode> ours, ModeDef? mode)
    {
        if (mode != null) return HfSearchRule.NeedDb(mode.bandwidthHz, mode.requiredSnrDb);
        double least = double.PositiveInfinity;
        foreach (RelayNode node in ours) least = System.Math.Min(least, HfSearchRule.NeedDb(node.End.Mode.bandwidthHz, node.End.Mode.requiredSnrDb));
        return least;
    }

    static Dictionary<BandDef, HfSide> SidesOf(List<RelayNode> ours, RadioRulesDef rules)
    {
        var sides = new Dictionary<BandDef, HfSide>();
        foreach (RelayNode node in ours)
        {
            foreach (BandDef band in node.End.Bands)
            {
                if (band.path != BandPath.Hf) continue;
                HfSide side = SideOf(node, band, rules);
                sides[band] = sides.TryGetValue(band, out HfSide held) ? held.BestWith(side) : side;
            }
        }
        return sides;
    }

    /// <summary>One end at its best: no colony noise, and an ear as practised as the rules allow.</summary>
    static HfSide SideOf(RelayNode node, BandDef band, RadioRulesDef rules)
    {
        EndSide side = node.End.Side(band);
        double floor = HfService.FloorWithAtmosphereDbm(NoiseFloor.TotalDbm(1, node.End.NoiseFigureDb, double.NegativeInfinity), band, node.Tile, 1,
            node.End.NoiseToInputDb(band, side));
        double gain = side.AntennaGainDbi + node.End.OverheadDb;
        return new HfSide(side.TransmitPowerDbm + gain - side.FeedLossDb, gain - side.FeedLossDb - side.ReceiveOnlyLossDb
            + rules.operatorEarDb, floor);
    }

    /// <summary>The most any of our antennas could have to spare at a far end, over the bands it shares; negative infinity with every band shut.</summary>
    static double BoundAt(Dictionary<BandDef, HfSide> sides, PlanetTile near, RelayNode far, double km, double need, RadioRulesDef rules)
    {
        double most = double.NegativeInfinity;
        foreach (BandDef band in far.End.Bands)
        {
            if (band.path != BandPath.Hf || !sides.TryGetValue(band, out HfSide ours)) continue;
            double loss = HfService.OpenLossDb(band, near, far.Tile, km) ?? double.PositiveInfinity;
            // The ground wave at its best, upright aerials over the sea: the least it can lose, so the bound holds whatever the ground.
            if (HfService.LeastGroundWaveDb(band, km) is { } ground) loss = System.Math.Min(loss, ground);
            if (double.IsPositiveInfinity(loss)) continue;
            most = System.Math.Max(most, HfSearchRule.BoundDb(ours, SideOf(far, band, rules), loss, need));
        }
        return most;
    }
}
