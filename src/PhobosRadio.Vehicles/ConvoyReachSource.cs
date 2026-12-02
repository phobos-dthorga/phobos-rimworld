using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// A convoy's reach home on the world map (Radio 0.21.0, the first step of phase 2; D'thorga Framework's EM33; the owner's cards of 26 Nov
/// 2026), through relays since Radio 0.22.0. The convoy's best fitted vehicle radio, its antenna lifted by a Datum's mast when one is up, to
/// each powered station on each of the colony's home maps, directly or through relays (<see cref="RelayNodes"/>), each hop through the one
/// link budget (<see cref="LinkBudgetService.EvaluateWorld"/>), the chain as good as its worst hop.
/// <para>Cost: asked only when D'thorga Framework asks (a convoy's line, an ambush, an airdrop's targets, a supply run's look), at most once
/// a tenth of a game hour for each convoy, and then one budget a pair of nodes, for a handful of nodes and three hops. No map is walked;
/// nothing runs on its own.</para>
/// </summary>
public sealed class ConvoyReachSource : IConvoyReachSource
{
    /// <summary>Radio 0.38.0: the Framework's radio lines (the medevac's) go in the station logbook.</summary>
    public void Log(string text) => RadioLog.Add(RadioLogKind.Medevac, text);

    /// <summary>What a relay mast costs to put up, from the convoy's cargo (agent's figures).</summary>
    public const int MastSteel = 60;
    public const int MastComponents = 4;

    /// <summary>The convoy's best fitted vehicle radio and its end, its aerial at the mast when one is up; null with no radio aboard.</summary>
    public static RelayNode? ConvoyEnd(Caravan convoy, float mastMetres)
    {
        VehiclePawn? carrier = null;
        CompRadio? radio = null;
        foreach (VehiclePawn vehicle in (convoy as VehicleCaravan)?.VehiclesListForReading ?? new List<VehiclePawn>())
        {
            if (vehicle.GetComp<CompRadio>() is not { } fitted || !VehicleRadios.Fitted(vehicle)) continue;
            if (radio == null || fitted.Props.transmitPowerWatts > radio.Props.transmitPowerWatts)
            {
                carrier = vehicle;
                radio = fitted;
            }
        }
        if (carrier == null || radio == null)
        {
            // Radio 0.44.0 (the owner's cards of 27 Nov 2026): no vehicle radio, so a hand-held worn or packed in the caravan, held in the
            // hand: no mast lifts it.
            if (CaravanRadios.BestHandheld(convoy) is not { } handheld) return null;
            return new RelayNode(RadioEndpoint.BuiltIn(handheld.parent, IntVec3.Zero, handheld), convoy.Tile, convoy.LabelCap, convoy,
                SiteMetres: RelayNode.SiteOf(convoy.Tile));
        }
        float height = mastMetres > radio.Props.antennaHeightMetres ? mastMetres : radio.Props.antennaHeightMetres;
        var end = new RadioEndpoint(carrier, IntVec3.Zero, radio, radio.Props.bands, height, radio.Props.antennaGainDbi, new List<FeedSegment>(), carrier.LabelShort)
        {
            // Radio 0.113.0: its built-in antenna's own figures by band, as a hand-held's.
            GainByBand = RadioEndpoint.BuiltInGains(radio.Props),
        };
        return new RelayNode(end, convoy.Tile, convoy.LabelCap, convoy, Repeater: VehicleRadios.Repeats(carrier), SiteMetres: RelayNode.SiteOf(convoy.Tile));
    }

    /// <summary>
    /// How much a convoy's call to one colony's stations alone has to spare, through any relay, or null when it does not reach (Radio
    /// 0.24.1; the owner's card of 27 Nov 2026, "Make it work": another colony's station with the repeater upgrade relays toward this one).
    /// Its relay places are booked under the convoy and that colony together, apart from the convoy's own reach home. Asked only when the
    /// colony the convoy reaches first could not help (advice by radio), so with one colony it never runs.
    /// </summary>
    public static double? MarginTo(Caravan convoy, Map colony) =>
        ConvoyEnd(convoy, ConvoyRadio.Mast(convoy)) is { } start ? ChainHome(start, colony, (convoy, colony))?.MarginDb : null;

    /// <summary>
    /// The colony a world end reaches first, through any relay, and how much its weakest hop has to spare, or null (Radio 0.25.0): any
    /// colony's stations, or only <paramref name="only"/>'s; the places it takes at relays are booked under <paramref name="leaseHolder"/>.
    /// A convoy's end, or a cross-band vehicle's on a map of its own (<see cref="CrossBand"/>).
    /// </summary>
    public static (Map Home, double MarginDb)? ChainHome(RelayNode start, Map? only, object leaseHolder)
    {
        List<RelayNode> targets = HomeEnds(only);
        if (targets.Count == 0) return null;
        if (RelayNodes.BestChain(start, targets, RelayNodes.All().ToList(), leaseHolder) is not { } found) return null;
        return found.nodes[found.chain.Path[found.chain.Path.Count - 1]].Owner is Map home ? (home, found.chain.WorstMarginDb) : null;
    }

    /// <summary>Each powered station's ends on each home map, or on one map only, as targets.</summary>
    static List<RelayNode> HomeEnds(Map? only = null)
    {
        var ends = new List<RelayNode>();
        foreach (Map map in Find.Maps.Where(m => m.IsPlayerHome && (only == null || m == only)))
        {
            foreach (CompRadio station in RadioNet.For(map).Stations)
            {
                if (!Phobos.Radio.Services.RadioFlare.Works(station.parent)) continue;
                foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
                    ends.Add(new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: RelayNode.SiteOf(map.Tile)));
            }
        }
        return ends;
    }

    /// <summary>
    /// The road channel (Radio 0.83.0; docs/development/radio-life-on-the-air.md, RN27): another faction's caravan or town within the rules'
    /// tiles of the convoy, not hostile, whose faction carries radios (RN32), heard from the convoy's own radio through the one link budget;
    /// the best heard, or null. A caravan's set is the rules' field set, a town's its kit. Asked by D'thorga Framework only when an ambush asks,
    /// at most once a tenth of a game hour for each convoy.
    /// </summary>
    public string? RoadChannel(Caravan convoy)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        if (ConvoyEnd(convoy, ConvoyRadio.Mast(convoy)) is not { } start) return null;
        RadioEndpoint? field = rules.fieldSet != null ? SettlementRadios.EndFor(rules.fieldSet) : null;
        string? best = null;
        LinkOutcome bestOutcome = LinkOutcome.NoContact;
        void Hear(RelayNode end, string who)
        {
            if (LinkBudgetService.EvaluateWorld(start, end, rules) is not { } link || !NetworkRule.Heard(link.Outcome) || link.Outcome <= bestOutcome) return;
            bestOutcome = link.Outcome;
            best = who;
        }
        bool Near(PlanetTile tile) => WorldPlaces.TilesApart(convoy.Tile, tile) <= rules.roadChannelTiles;
        bool Talks(Faction? faction) => faction is { IsPlayer: false } && !faction.HostileTo(Faction.OfPlayer) && SettlementRadios.HasRadio(faction);
        if (field != null)
        {
            foreach (Caravan other in Find.WorldObjects.Caravans)
            {
                if (other == convoy || !Talks(other.Faction) || !Near(other.Tile)) continue;
                Hear(new RelayNode(field, other.Tile, other.LabelCap, other, SiteMetres: RelayNode.SiteOf(other.Tile)), other.LabelCap);
            }
        }
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (!Talks(town.Faction) || !Near(town.Tile) || SettlementRadios.EndOf(town) is not { } end) continue;
            Hear(end, town.LabelCap);
        }
        return best;
    }

    /// <summary>
    /// A trade by radio for a vehicle at a town (Radio 0.136.0; docs/development/autonomous-vehicles.md, step 11): onto the duty list, with the
    /// far ends a negotiator's radio may reach (the owner's card, "Town or truck"): the town's own radio, where its faction keeps one, and the
    /// convoy's radio parked at the gate, which the townsfolk talk through.
    /// </summary>
    public string? AskTrade(Phobos.Framework.Trade.RemoteTradeAsk ask) =>
        RadioDuties.Ask(ask, () => TradeEnds(ask));

    public string? TradeRefusal() => RadioDuties.TradeRefusal();

    static IReadOnlyList<RelayNode> TradeEnds(Phobos.Framework.Trade.RemoteTradeAsk ask)
    {
        var ends = new List<RelayNode>(2);
        if (SettlementRadios.EndOf(ask.Town) is { } town) ends.Add(town);
        if (ConvoyEnd(ask.Goods, ConvoyRadio.Mast(ask.Goods)) is { } truck) ends.Add(truck);
        return ends;
    }

    /// <summary>A caravan's radio for the duty list (Radio 0.136.0): its best vehicle set, its aerial on a mast when one is up, else a hand-held.</summary>
    public static RelayNode? CaravanEnd(Caravan caravan) => ConvoyEnd(caravan, ConvoyRadio.Mast(caravan));

    public ConvoyReach? Reach(Caravan convoy, float mastMetres)
    {
        // Radio 0.90.0 (docs/development/radio-vehicle-hf.md): with no VHF radio and no hand-held, a vehicle's HF set is the convoy's radio.
        if (ConvoyEnd(convoy, mastMetres) is not { } start) return VehicleHf.ReachHome(convoy, sayWhy: true);
        // Radio 0.100.0: every home is sought, one in orbit too (straight up through free space); the reasons below speak of homes on the
        // convoy's own layer, as Radio 0.97.1 kept them.
        List<RelayNode> allHomes = HomeEnds();
        if (allHomes.Count == 0) return new ConvoyReach(false, 0, 0, double.NegativeInfinity, "PhobosRadioReach_NoStation".Translate().Resolve());
        List<RelayNode> homes = allHomes.Where(home => WorldPlaces.SameLayer(convoy.Tile, home.Tile)).ToList();
        var rules = RadioRulesDef.Current;
        if (RelayNodes.BestChain(start, allHomes, RelayNodes.All().ToList()) is { } found)
        {
            RelayNode home = found.nodes[found.chain.Path[found.chain.Path.Count - 1]];
            double metres = SpacePath.Metres(convoy.Tile, home.Tile, rules);
            // A home in orbit has no horizon between: the slant is all there is.
            double horizon = WorldPlaces.SameLayer(convoy.Tile, home.Tile)
                ? Propagation.RadioHorizonMetres(start.End.AntennaHeightMetres + start.SiteMetres, home.End.AntennaHeightMetres + home.SiteMetres)
                : metres;
            // Radio 0.136.2 (the owner's card): the real distance, and the radio's own beside its horizon. A home in orbit keeps its slant.
            bool sameLayer = WorldPlaces.SameLayer(convoy.Tile, home.Tile);
            string realKm = WorldDistance.Text(sameLayer ? WorldDistance.Km(convoy.Tile, home.Tile) : metres / 1000.0);
            if (Seen.Wants("radio.real-km-reach", start.End.Thing))
                Seen.Note("radio.real-km-reach", start.End.Thing, realKm + " km, " + (metres / 1000.0).ToString("0") + " km on the radio's scale");
            string line = found.chain.Relays == 0 && !sameLayer
                ? "PhobosRadioReach_InTouchOrbit".Translate(home.Label.Named("HOME"), realKm.Named("KM"), found.chain.WorstMarginDb.ToString("0").Named("MARGIN")).Resolve()
                : found.chain.Relays == 0
                ? "PhobosRadioReach_InTouch".Translate(home.Label.Named("HOME"), realKm.Named("KM"), (metres / 1000.0).ToString("0").Named("RADIOKM"),
                    (horizon / 1000.0).ToString("0").Named("HORIZON"), found.chain.WorstMarginDb.ToString("0").Named("MARGIN")).Resolve()
                : "PhobosRadioReach_InTouchRelayed".Translate(home.Label.Named("HOME"),
                    found.chain.Path.Skip(1).Take(found.chain.Relays).Select(i => found.nodes[i].Label).ToCommaList(useAnd: true).Named("RELAYS"),
                    realKm.Named("KM"), found.chain.WorstMarginDb.ToString("0").Named("MARGIN")).Resolve();
            // Radio 0.37.0: the chain kept for the world map's picture, each hop's margin worked out once here (at most three hops).
            var hops = new List<(PlanetTile From, PlanetTile To, double MarginDb)>();
            for (int h = 0; h + 1 < found.chain.Path.Count; h++)
            {
                RelayNode a = found.nodes[found.chain.Path[h]], b = found.nodes[found.chain.Path[h + 1]];
                hops.Add((a.Tile, b.Tile, LinkBudgetService.EvaluateWorld(a, b, rules)?.MarginDb ?? found.chain.WorstMarginDb));
            }
            ReachDrawing.Keep(convoy, hops);
            // Radio 0.48.0: the chain's nodes, for the link sheet between tiles.
            var links = new List<(RelayNode A, RelayNode B, ModeDef? Mode)>();
            for (int h = 0; h + 1 < found.chain.Path.Count; h++) links.Add((found.nodes[found.chain.Path[h]], found.nodes[found.chain.Path[h + 1]], null));
            ConvoyLinks.Keep(convoy, links);
            // Radio 0.44.0: home by hand-held, worn or packed.
            if (start.End.Thing?.TryGetComp<CompRadio>() is { } handheld && start.End.Thing is not VehiclePawn)
            {
                string how = CaravanRadios.Worn(handheld) ? "worn" : "packed";
                if (Seen.Wants("radio.caravan-handheld", null, how))
                    Seen.Note("radio.caravan-handheld", null, convoy.LabelCap + ", " + found.chain.Relays + " relays, " + found.chain.WorstMarginDb.ToString("0") + " dB", how);
            }
            if (found.chain.Relays > 0 && Seen.Wants("radio.relay-chain", start.End.Thing))
                Seen.Note("radio.relay-chain", start.End.Thing, found.chain.Relays + " relays, " + found.chain.WorstMarginDb.ToString("0") + " dB");
            return new ConvoyReach(true, metres / 1000.0, horizon / 1000.0, found.chain.WorstMarginDb, line, home.Tile);
        }
        ReachDrawing.Keep(convoy, null);
        // Radio 0.90.0: out of VHF's reach, a vehicle's HF set may still get home: by voice, then by Morse, then by digital.
        if (VehicleHf.ReachHome(convoy, sayWhy: false) is { } byHf) return byHf;
        // Radio 0.40.0: out of voice reach, but a Morse key at each end may still get through, directly.
        if (ByMorse(convoy, start, rules) is { } morse) return morse;
        // Radio 0.89.0: then weak-signal digital, a modem at each end (docs/development/radio-hf-upgrades.md): in touch, but no speech or advice.
        if (ByDigital(convoy, rules) is { } digital) return digital;
        // Radio 0.100.0: every home is in orbit, and none stands high enough in this convoy's sky.
        if (homes.Count == 0)
            return new ConvoyReach(false, 0, 0, double.NegativeInfinity, "PhobosRadioReach_OrbitTooLow".Translate(allHomes[0].Label.Named("HOME")).Resolve());
        // Out of reach: said against the nearest home, directly.
        RelayNode nearest = homes.OrderBy(h => WorldPlaces.TilesApart(convoy.Tile, h.Tile)).First();
        // Radio 0.48.0: the hop straight to it, for the link sheet to say why.
        ConvoyLinks.Keep(convoy, new List<(RelayNode A, RelayNode B, ModeDef? Mode)> { (start, nearest, null) });
        double far = Find.WorldGrid.ApproxDistanceInTiles(convoy.Tile, nearest.Tile) * rules.metresPerWorldTile;
        double reachable = Propagation.RadioHorizonMetres(start.End.AntennaHeightMetres + start.SiteMetres, nearest.End.AntennaHeightMetres + nearest.SiteMetres);
        LinkEvaluation? direct = LinkBudgetService.EvaluateWorld(start.End, start.Tile, start.SiteMetres, nearest.End, nearest.Tile, nearest.SiteMetres, rules,
            out WorldTerrain.Blocking blocking);
        double margin = direct?.MarginDb ?? double.NegativeInfinity;
        // Radio 0.41.0: inside the horizon, with high ground on the way costing more than the call is short by, the ground is the reason.
        bool blocked = far <= reachable && direct != null && blocking.Any
            && margin + blocking.LossDb(direct.Band) >= rules.workableDb;
        // Radio 0.48.0: the ground in the way is named with how far off it is, and a call past the horizon says when ground stands in the line too.
        NamedArgument ground = WorldTerrain.GroundLabel(blocking.Tile).Named("GROUND");
        NamedArgument away = blocking.Any
            ? WorldDistance.Text(WorldDistance.Km(convoy.Tile, blocking.Tile)).Named("AWAY")
            : "0".Named("AWAY");
        NamedArgument farKm = WorldDistance.Text(WorldDistance.Km(convoy.Tile, nearest.Tile)).Named("KM");
        string why = blocked
            ? "PhobosRadioReach_Blocked".Translate(nearest.Label.Named("HOME"), farKm, ground, away, margin.ToString("0").Named("MARGIN")).Resolve()
            : (far > reachable ? "PhobosRadioReach_OverHorizon" : "PhobosRadioReach_TooWeak").Translate(nearest.Label.Named("HOME"), farKm,
                (far / 1000.0).ToString("0").Named("RADIOKM"), (reachable / 1000.0).ToString("0").Named("HORIZON"), margin.ToString("0").Named("MARGIN")).Resolve();
        if (far > reachable && blocking.Any && blocking.OverLineMetres > 0) why += " " + "PhobosRadioReach_AlsoGround".Translate(ground, away).Resolve();
        if (blocked && Seen.Wants("radio.terrain-blocked", start.End.Thing))
            Seen.Note("radio.terrain-blocked", start.End.Thing, blocking.LossDb(direct!.Band).ToString("0") + " dB lost to "
                + WorldTerrain.GroundLabel(blocking.Tile) + ", " + margin.ToString("0") + " dB to spare");
        // Radio 0.24.0: a relay that would have carried it, full of other calls.
        if (RelayNodes.BusyFor(convoy) is { } busy) why += " " + "PhobosRadioReach_RelayBusy".Translate(busy.Named("RELAYS")).Resolve();
        return new ConvoyReach(false, far / 1000.0, reachable / 1000.0, margin, why);
    }

    // ---- Morse (Radio 0.40.0) ----

    /// <summary>
    /// The convoy's reach home by Morse, when voice has none (docs/development/radio-logbook-qsl-sstv-morse.md, the owner's card: in touch,
    /// and advice at a quarter): a vehicle in it with the Morse key, and a powered base station at home with one, worked directly in the CW
    /// mode, the best margin. No relays carry it: they are voice repeaters. Null when no key pair reaches.
    /// <para>Radio 0.86.0 (docs/development/radio-hf-upgrades.md): with no keyed vehicle, a manpack's own key, from the manpack itself, to
    /// a home station with a key on a band they share (the HF station's).</para>
    /// </summary>
    static ConvoyReach? ByMorse(Caravan convoy, RelayNode start, RadioRulesDef rules)
    {
        if (DefDatabase<ModeDef>.GetNamedSilentFail("PhobosRadio_CW") is not { } cw) return null;
        if (!(convoy is VehicleCaravan vehicles && vehicles.VehiclesListForReading.Any(VehicleRadios.Keys)))
        {
            if (CaravanRadios.BestKeyed(convoy) is not { } manpack) return null;
            start = new RelayNode(RadioEndpoint.BuiltIn(manpack.parent, IntVec3.Zero, manpack), convoy.Tile, convoy.LabelCap, convoy,
                SiteMetres: RelayNode.SiteOf(convoy.Tile));
        }
        RelayNode? best = null;
        double bestMargin = double.NegativeInfinity, bestMetres = 0;
        foreach (Map map in Find.Maps.Where(m => m.IsPlayerHome && WorldPlaces.SameLayer(convoy.Tile, m.Tile)))
        {
            foreach (CompRadio station in RadioNet.For(map).Stations)
            {
                if (!Phobos.Radio.Services.RadioFlare.Works(station.parent)) continue;
                if (!RadioUpgrades.HasMorseKey(station.parent)) continue;
                double metres = Find.WorldGrid.ApproxDistanceInTiles(convoy.Tile, map.Tile) * rules.metresPerWorldTile;
                foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
                {
                    double site = RelayNode.SiteOf(map.Tile);
                    if (LinkBudgetService.EvaluateWorld(start.End, start.Tile, start.SiteMetres, end, map.Tile, site, rules, out _, cw) is not { InTouch: true } link) continue;
                    if (link.MarginDb <= bestMargin) continue;
                    bestMargin = link.MarginDb;
                    bestMetres = metres;
                    best = new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: site);
                }
            }
        }
        if (best == null) return null;
        // Radio 0.48.0: the one hop by Morse, for the link sheet between tiles.
        ConvoyLinks.Keep(convoy, new List<(RelayNode A, RelayNode B, ModeDef? Mode)> { (start, best, cw) });
        double horizon = Propagation.RadioHorizonMetres(start.End.AntennaHeightMetres + start.SiteMetres, best.End.AntennaHeightMetres + best.SiteMetres);
        string line = "PhobosRadioReach_InTouchMorse".Translate(best.Label.Named("HOME"), WorldDistance.Text(WorldDistance.Km(convoy.Tile, best.Tile)).Named("KM"),
            bestMargin.ToString("0").Named("MARGIN")).Resolve();
        // Radio 0.86.0: which key, the vehicle's or the manpack's own (a variant each, for rows 684 and the manpack's).
        string keyedBy = start.End.Thing is VehiclePawn ? "Vehicle" : "Manpack";
        if (Seen.Wants("radio.morse-reach", start.End.Thing, keyedBy)) Seen.Note("radio.morse-reach", start.End.Thing, bestMargin.ToString("0") + " dB by Morse", keyedBy);
        return new ConvoyReach(true, bestMetres / 1000.0, horizon / 1000.0, bestMargin, line, best.Tile, Morse: true);
    }

    /// <summary>
    /// The convoy's reach home by weak-signal digital (Radio 0.89.0; docs/development/radio-hf-upgrades.md, the owner's card of 30 Nov 2026:
    /// in touch, the logbook and requests), when neither voice nor Morse reaches: a radio in it with a modem of its own (the manpack) and a
    /// powered home station that can send digital (the interface on a set with SSB, its computer not locked up by RF), worked directly in the
    /// digital mode, the best margin. No relays carry it. Null when no pair reaches.
    /// </summary>
    static ConvoyReach? ByDigital(Caravan convoy, RadioRulesDef rules)
    {
        if (RadioDigital.Mode is not { } digital || CaravanRadios.BestDigital(convoy) is not { } modem) return null;
        var start = new RelayNode(RadioEndpoint.BuiltIn(modem.parent, IntVec3.Zero, modem), convoy.Tile, convoy.LabelCap, convoy,
            SiteMetres: RelayNode.SiteOf(convoy.Tile));
        RelayNode? best = null;
        double bestMargin = double.NegativeInfinity, bestMetres = 0;
        foreach (Map map in Find.Maps.Where(m => m.IsPlayerHome && WorldPlaces.SameLayer(convoy.Tile, m.Tile)))
        {
            foreach (CompRadio station in RadioNet.For(map).Stations)
            {
                if (!Phobos.Radio.Services.RadioFlare.Works(station.parent) || !RadioDigital.Can(station.parent)) continue;
                double metres = Find.WorldGrid.ApproxDistanceInTiles(convoy.Tile, map.Tile) * rules.metresPerWorldTile;
                foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
                {
                    double site = RelayNode.SiteOf(map.Tile);
                    if (LinkBudgetService.EvaluateWorld(start.End, start.Tile, start.SiteMetres, end, map.Tile, site, rules, out _, digital) is not { InTouch: true } link) continue;
                    if (link.MarginDb <= bestMargin) continue;
                    bestMargin = link.MarginDb;
                    bestMetres = metres;
                    best = new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: site);
                }
            }
        }
        if (best == null) return null;
        ConvoyLinks.Keep(convoy, new List<(RelayNode A, RelayNode B, ModeDef? Mode)> { (start, best, digital) });
        double horizon = Propagation.RadioHorizonMetres(start.End.AntennaHeightMetres + start.SiteMetres, best.End.AntennaHeightMetres + best.SiteMetres);
        string line = "PhobosRadioReach_InTouchDigital".Translate(best.Label.Named("HOME"), WorldDistance.Text(WorldDistance.Km(convoy.Tile, best.Tile)).Named("KM"),
            bestMargin.ToString("0").Named("MARGIN")).Resolve();
        if (Seen.Wants("radio.digital-reach", start.End.Thing)) Seen.Note("radio.digital-reach", start.End.Thing, bestMargin.ToString("0") + " dB by digital");
        return new ConvoyReach(true, bestMetres / 1000.0, horizon / 1000.0, bestMargin, line, best.Tile, Digital: true);
    }

    // ---- Putting up a relay mast (Radio 0.22.0) ----

    public IEnumerable<Gizmo> CaravanGizmos(Caravan convoy)
    {
        if (ConvoyEnd(convoy, 0f) == null && !VehicleHf.AnyIn(convoy)) yield break;
        var build = new Command_Action
        {
            defaultLabel = "PhobosRadio_RelayBuildGizmo".Translate(),
            defaultDesc = "PhobosRadio_RelayBuildGizmoDesc".Translate(10.Named("METRES"), MastSteel.Named("STEEL"), MastComponents.Named("COMPONENTS")),
            icon = ContentFinder<Texture2D>.Get("Phobos/Radio/World/RelayMast", reportFailure: false) ?? BaseContent.BadTex,
            action = () => BuildMast(convoy),
        };
        if (MastRefusal(convoy) is { } refused) build.Disable(refused);
        yield return build;
        // Radio 0.48.0: the Radio button, as a hand-held has on a map: its bars by the reach home, opening the path home seen from the side.
        string? reachLine = ConvoyRadio.Of(convoy)?.Line;
        yield return Phobos.Radio.UI.WorldLinkGizmo.Make(convoy.LabelCap, CaravanTouch.KeptOutcome(convoy), reachLine, () => ConvoyLinks.Paths(convoy));
        // Radio 0.92.0 (docs/development/radio-vehicle-hf.md, slice 2): call another faction from the road.
        yield return ConvoyCalls.Button(convoy);
        // Radio 0.42.0: the cover picture's button, as on a colony, a mast or a post.
        foreach (Gizmo cover in Phobos.Radio.UI.WorldCoverGizmo.For(convoy)) yield return cover;
    }

    static List<Thing> Carried(Caravan convoy, ThingDef def) => Contracts.Carried(convoy).Where(t => t.def == def).ToList();

    public static string? MastRefusal(Caravan convoy)
    {
        if (VehicleMotion.Moving(convoy)) return "PhobosRadio_RelayRefuseMoving".Translate().Resolve();
        if (WorldObject_PhobosRelayMast.At(convoy.Tile)) return "PhobosRadio_RelayRefuseHere".Translate().Resolve();
        int steel = Carried(convoy, ThingDefOf.Steel).Sum(t => t.stackCount);
        int components = Carried(convoy, ThingDefOf.ComponentIndustrial).Sum(t => t.stackCount);
        if (steel < MastSteel || components < MastComponents)
            return "PhobosRadio_RelayRefuseShort".Translate(MastSteel.Named("STEEL"), MastComponents.Named("COMPONENTS"), steel.Named("HAVESTEEL"),
                components.Named("HAVECOMPONENTS")).Resolve();
        return null;
    }

    static void Take(Caravan convoy, ThingDef def, int count)
    {
        foreach (Thing thing in Carried(convoy, def))
        {
            if (count <= 0) break;
            int take = Mathf.Min(count, thing.stackCount);
            thing.SplitOff(take).Destroy(DestroyMode.Vanish);
            count -= take;
        }
    }

    public static void BuildMast(Caravan convoy)
    {
        if (MastRefusal(convoy) is { } refused)
        {
            Messages.Message(refused, convoy, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Take(convoy, ThingDefOf.Steel, MastSteel);
        Take(convoy, ThingDefOf.ComponentIndustrial, MastComponents);
        if (convoy is VehicleCaravan vehicles) vehicles.RecacheVehicles();
        WorldObject_PhobosRelayMast mast = WorldObject_PhobosRelayMast.Make(convoy.Tile);
        Seen.Note("radio.relay-mast", (convoy as VehicleCaravan)?.VehiclesListForReading.FirstOrDefault(), convoy.LabelCap);
        Messages.Message("PhobosRadio_RelayBuilt".Translate(convoy.LabelCap.Named("CONVOY")), mast, MessageTypeDefOf.TaskCompletion, historical: false);
    }
}

/// <summary>
/// A convoy of the player's as a place the world map's cover picture can be drawn for (Radio 0.42.0): its best fitted radio, its aerial on
/// a Datum's mast when one is up, as its reach home reads it. It is the one that calls, so a link to a relay is worked in its mode. Since
/// Radio 0.44.0 a caravan on foot too, by its best hand-held.
/// </summary>
public sealed class ConvoyCoverSites : IWorldCoverSiteSource
{
    public bool MayHaveRadio(WorldObject place) => place is Caravan convoy && convoy.Faction == Faction.OfPlayer;

    public WorldCoverSite? SiteOf(WorldObject place) =>
        place is Caravan convoy && ConvoyReachSource.ConvoyEnd(convoy, ConvoyRadio.Mast(convoy)) is { } end
            ? new WorldCoverSite(place, new List<RelayNode> { end }, caller: true)
            : null;
}

/// <summary>
/// The vehicles that relay (Radio 0.22.0; the owner's cards of 26 Nov 2026: "Parked radio vehicles", and a repeater between tiles): a convoy
/// of the player's standing still on the world map, its aerial on a Datum's mast when one is up, and a radio vehicle left at a depot, each
/// relaying only with the repeater kit fitted and powered. A moving convoy relays nothing.
/// </summary>
public sealed class VehicleRelaySource : IRelaySource
{
    public IEnumerable<RelayNode> Nodes()
    {
        if (Find.WorldObjects == null) yield break;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is VehicleCaravan convoy && convoy.Faction == Faction.OfPlayer && !VehicleMotion.Moving(convoy))
            {
                if (ConvoyReachSource.ConvoyEnd(convoy, ConvoyRadio.Mast(convoy)) is { } end) yield return end;
            }
            else if (place is PhobosSlingWreck { IsDepot: true } depot)
            {
                foreach (VehiclePawn vehicle in depot.Vehicles)
                {
                    if (vehicle.Faction != Faction.OfPlayer || vehicle.GetComp<CompRadio>() is not { } radio || !VehicleRadios.Fitted(vehicle)) continue;
                    yield return new RelayNode(RadioEndpoint.BuiltIn(vehicle, IntVec3.Zero, radio), depot.Tile, vehicle.LabelShort, vehicle,
                        Repeater: VehicleRadios.Repeats(vehicle), SiteMetres: RelayNode.SiteOf(depot.Tile));
                }
            }
        }
    }
}
