using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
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
/// 2026), through relays since Radio 0.22.0. The convoy's vehicles' radios, their antennas lifted by a Datum's mast when one is up, to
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

    /// <summary>
    /// Every radio the convoy calls home with, the strongest first: one of each kind its vehicles work (<see cref="VehicleVoice"/>, Radio 0.138.1),
    /// its aerial at the mast when one is up; with none, its people's own radios worn or packed (Radio 0.44.0; the owner's cards of 27 Nov 2026), held in
    /// the hand, so no mast lifts them. Since Radio 0.169.0 a convoy that has stopped also calls from what its people then point at the sky: a satellite
    /// manpack, or a hand-pointed beam. Empty with no radio. All share one tile and one owner, so a chain takes whichever serves it best.
    /// </summary>
    public static List<RelayNode> ConvoyEnds(Caravan convoy, float mastMetres)
    {
        List<RelayNode> ends = VehicleVoice.ConvoyNodes(convoy, mastMetres);
        bool atRest = !VehicleMotion.Moving(convoy);
        if (ends.Count == 0) return CaravanRadios.Ends(convoy, atRest);
        if (atRest) ends.AddRange(CaravanRadios.Ends(convoy, atRest: true).Where(end => end.End.LooksUp));
        return ends;
    }

    /// <summary>The same with a Datum's mast as it stands now.</summary>
    public static IReadOnlyList<RelayNode> ConvoyEnds(Caravan convoy) => ConvoyEnds(convoy, ConvoyRadio.Mast(convoy));

    /// <summary>Whether the convoy has any radio but HF: a vehicle's that works, or a hand-held.</summary>
    static bool HasVoice(Caravan convoy) =>
        convoy is VehicleCaravan vehicles && vehicles.VehiclesListForReading.Exists(VehicleVoice.Any) || CaravanRadios.BestHandheld(convoy) != null;

    /// <summary>
    /// How much a convoy's call to one colony's stations alone has to spare, through any relay, or null when it does not reach (Radio
    /// 0.24.1; the owner's card of 27 Nov 2026, "Make it work": another colony's station with the repeater upgrade relays toward this one).
    /// Its relay places are booked under the convoy and that colony together, apart from the convoy's own reach home. Asked only when the
    /// colony the convoy reaches first could not help (advice by radio), so with one colony it never runs.
    /// </summary>
    public static double? MarginTo(Caravan convoy, Map colony) =>
        ConvoyEnds(convoy) is { Count: > 0 } starts ? ChainHome(starts, colony, (convoy, colony))?.MarginDb : null;

    /// <summary>
    /// The colony a world end reaches first, through any relay, and how much its weakest hop has to spare, or null (Radio 0.25.0): any
    /// colony's stations, or only <paramref name="only"/>'s; the places it takes at relays are booked under <paramref name="leaseHolder"/>.
    /// A convoy's end, or a cross-band vehicle's on a map of its own (<see cref="CrossBand"/>).
    /// </summary>
    public static ReachedHome? ChainHome(IReadOnlyList<RelayNode> starts, Map? only, object leaseHolder)
    {
        List<RelayNode> targets = RelayNodes.HomeEnds(only);
        if (targets.Count == 0) return null;
        if (RelayNodes.BestChain(starts, targets, RelayNodes.All().ToList(), leaseHolder) is not { } found) return null;
        RelayNode last = found.nodes[found.chain.Path[found.chain.Path.Count - 1]];
        return last.Owner is Map home ? new ReachedHome(home, found.chain.WorstMarginDb, last.End.Thing) : null;
    }

    /// <summary>
    /// The road channel (Radio 0.83.0; docs/development/radio-life-on-the-air.md, RN27): another faction's caravan or town within the rules'
    /// tiles of the convoy, not hostile, whose faction carries radios (RN32), heard from the convoy's own radios through the one link budget;
    /// the best heard, or null. A caravan's set is the rules' field set, a town's its kit. Asked by D'thorga Framework only when an ambush asks,
    /// at most once a tenth of a game hour for each convoy.
    /// </summary>
    public string? RoadChannel(Caravan convoy)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        IReadOnlyList<RelayNode> starts = ConvoyEnds(convoy);
        if (starts.Count == 0) return null;
        RadioEndpoint? field = rules.fieldSet != null ? SettlementRadios.EndFor(rules.fieldSet) : null;
        string? best = null;
        LinkOutcome bestOutcome = LinkOutcome.NoContact;
        void Hear(RelayNode end, string who)
        {
            foreach (RelayNode start in starts)
            {
                if (LinkBudgetService.EvaluateWorld(start, end, rules) is not { } link || !NetworkRule.Heard(link.Outcome) || link.Outcome <= bestOutcome) continue;
                bestOutcome = link.Outcome;
                best = who;
            }
        }
        bool Near(PlanetTile tile) => WorldPlaces.TilesApart(convoy.Tile, tile) <= rules.roadChannelTiles;
        bool Talks(Faction? faction) => faction is { IsPlayer: false } && !faction.HostileTo(Faction.OfPlayer) && SettlementRadios.HasRadio(faction);
        // People on the road have radios where their faction keeps them, not because one town was given one.
        if (field != null)
        {
            foreach (Caravan other in Find.WorldObjects.Caravans)
            {
                if (other == convoy || !Talks(other.Faction) || !SettlementRadios.KeepsRadio(other.Faction) || !Near(other.Tile)) continue;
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

    /// <summary>The player's order to a convoy with nobody aboard (Radio 0.146.0): onto the same duty list.</summary>
    public string? AskOrder(RoadOrder order) => RadioDuties.Ask(new OrderDuty(order));

    public string? TradeRefusal() => RadioDuties.TradeRefusal();

    /// <summary>Radio 0.140.0 (docs/development/town-help-by-radio.md): the convoy's own buttons ask the duty list, as the letter does.</summary>
    public string? LineRefusal(Phobos.Framework.Trade.RemoteTradeAsk ask) => RadioDuties.WhyNoLine(ask.Shown);

    public string? TradeWindowRefusal(Phobos.Framework.Trade.RemoteTradeAsk ask) => RadioDuties.WhyNoTrade(ask.Shown);

    public void OpenTrade(Phobos.Framework.Trade.RemoteTradeAsk ask) => RadioDuties.OpenTrade(ask.Shown);

    /// <summary>Radio 0.180.0: whether home sees the road through the convoy's camera, which D'thorga Framework asks as an ambush comes.</summary>
    public bool SeenFromHome(Caravan convoy) => RoadCameras.SeenFromHome(convoy);

    /// <summary>Radio 0.189.0: when home last heard it, and the mail that waits for it.</summary>
    public IEnumerable<string> HeardLines(Caravan convoy) => LastHeard.Lines(convoy);

    static IReadOnlyList<RelayNode> TradeEnds(Phobos.Framework.Trade.RemoteTradeAsk ask)
    {
        var ends = new List<RelayNode>();
        // A trader place that is no town (a travelling guild; Radio 0.504.0) has no station of its own: the convoy's radio is the far end.
        if (ask.Town is { } there && SettlementRadios.EndOf(there) is { } town) ends.Add(town);
        ends.AddRange(ConvoyEnds(ask.Goods));
        return ends;
    }

    public ConvoyReach? Reach(Caravan convoy, float mastMetres)
    {
        List<RelayNode> starts = ConvoyEnds(convoy, mastMetres);
        // Radio 0.90.0 (docs/development/radio-vehicle-hf.md): with no VHF radio and no hand-held, a vehicle's HF set is the convoy's radio.
        if (starts.Count == 0) return VehicleHf.ReachHome(convoy, sayWhy: true);
        RadioRulesDef rules = RadioRulesDef.Current;
        ConvoyReach reach = HomeReach.Work(convoy, starts, voiceOnly => VehicleHf.ReachHome(convoy, sayWhy: false, voiceOnly),
            // Radio 0.40.0: out of voice reach, but a Morse key at each end may still get through, directly. Radio 0.89.0: then weak-signal
            // digital, a modem at each end (docs/development/radio-hf-upgrades.md): in touch, but no speech or advice.
            () => ByMorse(convoy, starts, rules) ?? ByDigital(convoy, rules),
            unmanned: convoy is VehicleCaravan vehicles && RoadOrders.NobodyAboard(vehicles));
        // Radio 0.169.0: out of reach on the move, with an antenna its people could point at the sky if they stopped.
        return !reach.InTouch && VehicleMotion.Moving(convoy) && CaravanRadios.HasSkyGear(convoy)
            ? reach with { Line = reach.Line + " " + "PhobosRadioSky_StopToSetUp".Translate().Resolve() } : reach;
    }

    // ---- Morse (Radio 0.40.0) ----

    /// <summary>
    /// The convoy's reach home by Morse, when voice has none (docs/development/radio-logbook-qsl-sstv-morse.md, the owner's card: in touch,
    /// and advice at a quarter): a vehicle in it with the Morse key, and a powered base station at home with one, worked directly in the CW
    /// mode, the best margin. No relays carry it: they are voice repeaters. Null when no key pair reaches.
    /// <para>Radio 0.86.0 (docs/development/radio-hf-upgrades.md): with no keyed vehicle, a manpack's own key, from the manpack itself, to
    /// a home station with a key on a band they share (the HF station's).</para>
    /// </summary>
    static ConvoyReach? ByMorse(Caravan convoy, IReadOnlyList<RelayNode> starts, RadioRulesDef rules)
    {
        if (DefDatabase<ModeDef>.GetNamedSilentFail("PhobosRadio_CW") is not { } cw) return null;
        if (!(convoy is VehicleCaravan vehicles && vehicles.VehiclesListForReading.Any(VehicleRadios.Keys)))
        {
            if (CaravanRadios.BestKeyed(convoy) is not { } manpack) return null;
            starts = new[]
            {
                new RelayNode(RadioEndpoint.BuiltIn(manpack.parent, IntVec3.Zero, manpack), convoy.Tile, convoy.LabelCap, convoy, SiteMetres: RelayNode.SiteOf(convoy.Tile)),
            };
        }
        RelayNode start = starts[0];
        RelayNode? best = null;
        double bestMargin = double.NegativeInfinity, bestMetres = 0;
        foreach (Map map in Find.Maps.Where(m => WorldPlaces.PlayersPlace(m) && WorldPlaces.SameLayer(convoy.Tile, m.Tile)))
        {
            foreach (CompRadio station in RadioNet.For(map).Stations)
            {
                if (!Phobos.Radio.Services.RadioFlare.Works(station.parent)) continue;
                if (!RadioUpgrades.HasMorseKey(station.parent)) continue;
                double metres = WorldPlaces.TilesApart(convoy.Tile, map.Tile) * rules.metresPerWorldTile;
                foreach (RadioEndpoint end in RadioNet.For(map).EndpointsOf(station, RadioMod.Settings.metresPerCell))
                {
                    double site = RelayNode.SiteOf(map.Tile);
                    foreach (RelayNode from in starts)
                    {
                        if (LinkBudgetService.EvaluateWorld(from.End, from.Tile, from.SiteMetres, end, map.Tile, site, rules, out _, cw) is not { InTouch: true } link) continue;
                        if (link.MarginDb <= bestMargin) continue;
                        bestMargin = link.MarginDb;
                        bestMetres = metres;
                        start = from;
                        best = new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: site);
                    }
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
        foreach (Map map in Find.Maps.Where(m => WorldPlaces.PlayersPlace(m) && WorldPlaces.SameLayer(convoy.Tile, m.Tile)))
        {
            foreach (CompRadio station in RadioNet.For(map).Stations)
            {
                if (!Phobos.Radio.Services.RadioFlare.Works(station.parent) || !RadioDigital.Can(station.parent)) continue;
                double metres = WorldPlaces.TilesApart(convoy.Tile, map.Tile) * rules.metresPerWorldTile;
                foreach (RadioEndpoint end in RadioNet.For(map).EndpointsOf(station, RadioMod.Settings.metresPerCell))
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
        // Radio 0.180.0: the road through the convoy's own camera, as home sees it; with the camera down too, to say so.
        if (RoadCameras.Button(convoy) is { } camera) yield return camera.In(BarFamilyDefOf.PhobosBar_Radio, "radio.roadCamera");
        // Radio 0.248.1: with no radio aboard, putting up a mast and calling a faction stay, greyed out, saying why (phobos-modkit rules/designs.md, "What is possible stays in view").
        bool noRadio = !HasVoice(convoy) && !VehicleHf.AnyIn(convoy);
        var build = new Command_Action
        {
            defaultLabel = "PhobosRadio_RelayBuildGizmo".Translate(),
            defaultDesc = "PhobosRadio_RelayBuildGizmoDesc".Translate(10.Named("METRES"), MastSteel.Named("STEEL"), MastComponents.Named("COMPONENTS")),
            icon = KitIcons.Get("Phobos/Radio/World/RelayMast"),
            action = () => BuildMast(convoy),
        };
        if ((noRadio ? "PhobosRadio_RelayRefuseNoRadio".Translate().Resolve() : MastRefusal(convoy)) is { } refused) build.Disable(refused);
        yield return build.In(BarFamilyDefOf.PhobosBar_RoadWork, "road.relay");
        if (noRadio)
        {
            // Its own refusal says nobody aboard has a radio that works.
            yield return AwayCalls.Button(AwayCalls.From(convoy)).In(BarFamilyDefOf.PhobosBar_Radio, "radio.call");
            yield break;
        }
        // Radio 0.48.0: the Radio button, as a hand-held has on a map: its bars by the reach home, opening the path home seen from the side.
        string? reachLine = ConvoyRadio.Of(convoy)?.Line;
        yield return Phobos.Radio.UI.WorldLinkGizmo.Make(convoy.LabelCap, CaravanTouch.KeptOutcome(convoy), reachLine, () => ConvoyLinks.Paths(convoy)).In(BarFamilyDefOf.PhobosBar_Radio, "radio.link");
        // Radio 0.92.0 (docs/development/radio-vehicle-hf.md, slice 2): call another faction from the road.
        yield return AwayCalls.Button(AwayCalls.From(convoy)).In(BarFamilyDefOf.PhobosBar_Radio, "radio.call");
        // Radio 0.42.0: the cover picture's button, as on a colony, a mast or a post.
        foreach (Gizmo cover in Phobos.Radio.UI.WorldCoverGizmo.For(convoy)) yield return cover.In(BarFamilyDefOf.PhobosBar_Radio, "radio.cover");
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
/// A convoy of the player's as a place the world map's cover picture can be drawn for (Radio 0.42.0): its vehicles' radios, their aerials on
/// a Datum's mast when one is up, as its reach home reads it. It is the one that calls, so a link to a relay is worked in its mode. Since
/// Radio 0.44.0 a caravan on foot too, by its best hand-held.
/// </summary>
public sealed class ConvoyCoverSites : IWorldCoverSiteSource
{
    public bool MayHaveRadio(WorldObject place) => place is Caravan convoy && convoy.Faction == Faction.OfPlayer;

    public WorldCoverSite? SiteOf(WorldObject place) =>
        place is Caravan convoy && ConvoyReachSource.ConvoyEnds(convoy, ConvoyRadio.Mast(convoy)) is { Count: > 0 } ends
            ? new WorldCoverSite(place, ends, caller: true)
            : null;
}

/// <summary>
/// The vehicles that relay (Radio 0.22.0; the owner's cards of 26 Nov 2026: "Parked radio vehicles", and a repeater between tiles): a convoy
/// of the player's standing still on the world map, its aerials on a Datum's mast when one is up, and a radio vehicle left at a depot, each
/// relaying only with the repeater kit fitted and powered, through every voice radio it works (Radio 0.138.1). A moving convoy relays nothing.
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
                // Its vehicles' radios alone: only a repeater kit passes calls on, and no radio a person carries has one.
                foreach (RelayNode end in VehicleVoice.ConvoyNodes(convoy, ConvoyRadio.Mast(convoy))) yield return end;
            }
            else if (place is PhobosSlingWreck { IsDepot: true } depot)
            {
                foreach (VehiclePawn vehicle in depot.Vehicles)
                {
                    if (vehicle.Faction != Faction.OfPlayer || !VehicleRadios.Repeats(vehicle)) continue;
                    foreach (CompRadio radio in VehicleVoice.Of(vehicle))
                        yield return new RelayNode(VehicleVoice.EndOf(vehicle, radio), depot.Tile, vehicle.LabelShort, vehicle,
                            Repeater: true, SiteMetres: RelayNode.SiteOf(depot.Tile));
                }
            }
        }
    }
}
