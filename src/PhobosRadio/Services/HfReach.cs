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
        var hunt = new Hunt(froms, rules, asks, mode, faint);
        hunt.Run(double.PositiveInfinity);
        return hunt.Found;
    }

    /// <summary>
    /// One search, which can stop and go on (Radio 0.580.0): the allies' towns first, then, with none of theirs reached, the others'. Each side's
    /// towns and their bounds are gathered as it begins, so a search spread over many ticks weighs one moment's world. <see cref="Best"/> is
    /// this, run to its end at once, so a spread search and one done at once give the same answer from the same world.
    /// </summary>
    internal sealed class Hunt
    {
        readonly List<RelayNode> ours;
        readonly RadioRulesDef rules;
        readonly System.Predicate<Faction> asks;
        readonly ModeDef? mode;
        readonly bool faint;
        readonly List<Settlement> towns = new();
        readonly List<RelayNode> ends = new();
        readonly List<double> bounds = new();
        // Where it stands: which side it is on, that side's walk from the highest bound down, and the best of the side so far.
        bool allies = true, done;
        HfSearchRule.Walk? walk;
        double least;

        /// <summary>What it found, once <see cref="Run"/> has said it is done; null with none.</summary>
        public FactionDoctorLink? Found { get; private set; }

        public Hunt(IReadOnlyList<RelayNode> froms, RadioRulesDef rules, System.Predicate<Faction> asks, ModeDef? mode, bool faint)
        {
            ours = HfEnds(froms);
            this.rules = rules;
            this.asks = asks;
            this.mode = mode;
            this.faint = faint;
            done = ours.Count == 0;
        }

        /// <summary>Goes on for about this long, in milliseconds, stopping only between two towns; true once it is done. Each call weighs at
        /// least one town, so a search always ends.</summary>
        public bool Run(double budgetMs)
        {
            long began = System.Diagnostics.Stopwatch.GetTimestamp();
            while (!done)
            {
                walk ??= Gather();
                if (walk.Next(out int place))
                {
                    Weigh(place);
                    if (System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds >= budgetMs) return false;
                    continue;
                }
                // This side is done: the allies' answer stands where there is one, and the others are looked at only with none.
                Note();
                if (Found != null || !allies) done = true;
                allies = false;
                walk = null;
            }
            return true;
        }

        /// <summary>One side's towns in reach, with the most any antenna could have to spare at each.</summary>
        HfSearchRule.Walk Gather()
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
                float tiles = WorldPlaces.TilesApart(tile, town.Tile);
                if (rules.hfSearchTiles > 0 && tiles > rules.hfSearchTiles) continue;
                if (SettlementRadios.EndOf(town) is not { } end) continue;
                double bound = BoundAt(sides, tile, end, tiles * rules.hfMetresPerWorldTile / 1000.0, need, rules);
                if (double.IsNegativeInfinity(bound)) continue;
                towns.Add(town);
                ends.Add(end);
                bounds.Add(bound);
            }
            least = faint ? SpeechLines.LeastDb(mode, rules) : rules.workableDb;
            return new HfSearchRule.Walk(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(bounds), least);
        }

        /// <summary>Every antenna of ours against one town, in full.</summary>
        void Weigh(int place)
        {
            if (LinkTo(ours, ends[place], rules, mode) is not { } link || link.MarginDb < least)
            {
                walk!.Found(place, null);
                return;
            }
            bool better = link.MarginDb > walk!.Margin;
            walk.Found(place, link.MarginDb);
            if (better) Found = new FactionDoctorLink(towns[place].Faction, towns[place], link.MarginDb, link.Band, link.Mode).WithOurEnd(link);
        }

        void Note()
        {
            if (Found is not { } found || !Seen.Wants("radio.hf-planet", null, found.Mode?.defName)) return;
            Seen.Note("radio.hf-planet", null, found.Faction.Name + ", " + found.Settlement.LabelCap + ", " + found.Band?.label + " by " + found.Our?.AntennaLabel,
                found.Mode?.defName, new[] { new KeyValuePair<string, double>("tiles", WorldPlaces.TilesApart(ours[0].Tile, found.Settlement.Tile)),
                    new KeyValuePair<string, double>("marginDb", found.MarginDb), new KeyValuePair<string, double>("weighed", walk!.Weighed) });
        }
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
