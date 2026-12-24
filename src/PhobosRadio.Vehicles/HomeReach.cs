using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld.Planet;
using Vehicles;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The way home from a place away from it, worked out once for every caller that has one (Radio 0.138.1, from the convoy's own reach home,
/// Radio 0.21.0): its voice radios together, straight or through relays, to any powered station at home; HF where that finds no way, or a
/// poorer one; then whatever else the caller has; else the reason, against the nearest home.
/// <para>Cost: asked by its callers, each at most once a tenth of a game hour. One relay search over a handful of nodes; HF's own look where
/// the voice way is not clean; and the reason, one link budget for each of the caller's radios and the nearest home's antennas.</para>
/// </summary>
public static class HomeReach
{
    /// <summary>
    /// The way home of <paramref name="caller"/>, whose links and picture are kept under its name. <paramref name="starts"/> are its voice radios,
    /// on one tile, owned by the caller. <paramref name="byHf"/> asks its HF (voice only, or any way); <paramref name="otherwise"/> is asked last.
    /// <paramref name="unmanned"/> (Radio 0.178.0): nobody is there to talk, so Morse or digital, which carry an order whole, come before speech too faint for one.
    /// </summary>
    public static ConvoyReach Work(object caller, IReadOnlyList<RelayNode> starts, Func<bool, ConvoyReach?> byHf, Func<ConvoyReach?>? otherwise, bool unmanned)
    {
        // Radio 0.100.0: every home is sought, one in orbit too (straight up through free space); the reasons speak of homes on the caller's own
        // layer, as Radio 0.97.1 kept them.
        List<RelayNode> homes = RelayNodes.HomeEnds();
        if (homes.Count == 0) return new ConvoyReach(false, 0, 0, double.NegativeInfinity, "PhobosRadioReach_NoStation".Translate().Resolve());
        RadioRulesDef rules = RadioRulesDef.Current;
        if (RelayNodes.BestChain(starts, homes, RelayNodes.All().ToList()) is { } found)
        {
            if (unmanned && found.chain.WorstMarginDb < rules.workableDb && Whole(byHf, otherwise) is { } whole)
            {
                if (found.chain.Relays > 0) RelayNodes.LetGo(starts[0].Owner);
                return whole;
            }
            // Radio 0.138.1: a way that is not clean is weighed against HF, and the better carries the call, as from home.
            if (found.chain.WorstMarginDb < rules.cleanDb && byHf(true) is { InTouch: true } hf && hf.MarginDb > found.chain.WorstMarginDb)
            {
                if (found.chain.Relays > 0) RelayNodes.LetGo(starts[0].Owner);
                return hf;
            }
            return InTouch(caller, found.chain, found.nodes, rules);
        }
        ReachDrawing.Keep(caller, null);
        // Radio 0.90.0: out of VHF's reach, an HF set may still get home: by voice, then by Morse, then by digital.
        return byHf(false) ?? otherwise?.Invoke() ?? OutOfReach(caller, starts, homes, rules);
    }

    /// <summary>A way that carries an order: the HF set's, else the caller's last resort; null with neither.</summary>
    static ConvoyReach? Whole(Func<bool, ConvoyReach?> byHf, Func<ConvoyReach?>? otherwise) =>
        byHf(false) is { CarriesOrders: true } hf ? hf : otherwise?.Invoke() is { CarriesOrders: true } other ? other : null;

    /// <summary>What the player reads where only faint speech gets home, after the line that says how (Radio 0.178.0); nothing for a better one.</summary>
    internal static string FaintText(double marginDb) => marginDb >= RadioRulesDef.Current.workableDb ? ""
        : " " + "PhobosRadioReach_Faint".Translate(SpeechLines.InHundred(marginDb).Named("WORDS")).Resolve();

    static ConvoyReach InTouch(object caller, RelayRule.Chain chain, List<RelayNode> nodes, RadioRulesDef rules)
    {
        RelayNode start = nodes[chain.Path[0]], home = nodes[chain.Path[chain.Path.Count - 1]];
        double metres = SpacePath.Metres(start.Tile, home.Tile, rules);
        // A home in orbit has no horizon between: the slant is all there is.
        bool sameLayer = WorldPlaces.SameLayer(start.Tile, home.Tile);
        double horizon = sameLayer
            ? Propagation.RadioHorizonMetres(start.End.AntennaHeightMetres + start.SiteMetres, home.End.AntennaHeightMetres + home.SiteMetres)
            : metres;
        // Radio 0.136.2 (the owner's card): the real distance, and the radio's own beside its horizon. A home in orbit keeps its slant.
        string realKm = WorldDistance.Text(sameLayer ? WorldDistance.Km(start.Tile, home.Tile) : metres / 1000.0);
        if (Seen.Wants("radio.real-km-reach", start.End.Thing))
            Seen.Note("radio.real-km-reach", start.End.Thing, realKm + " km, " + (metres / 1000.0).ToString("0") + " km on the radio's scale");
        NamedArgument place = home.Label.Named("HOME"), km = realKm.Named("KM"), spare = chain.WorstMarginDb.ToString("0").Named("MARGIN");
        string line = chain.Relays > 0
            ? "PhobosRadioReach_InTouchRelayed".Translate(place,
                chain.Path.Skip(1).Take(chain.Relays).Select(i => nodes[i].Label).ToCommaList(useAnd: true).Named("RELAYS"), km, spare).Resolve()
            : !sameLayer ? "PhobosRadioReach_InTouchOrbit".Translate(place, km, spare).Resolve()
            : "PhobosRadioReach_InTouch".Translate(place, km, (metres / 1000.0).ToString("0").Named("RADIOKM"), (horizon / 1000.0).ToString("0").Named("HORIZON"),
                spare).Resolve();
        // Radio 0.37.0: the chain kept for the world map's picture, each hop's margin worked out once here (at most three hops); Radio 0.48.0: and its
        // nodes, for the link sheet between tiles.
        var hops = new List<(PlanetTile From, PlanetTile To, double MarginDb)>();
        var links = new List<(RelayNode A, RelayNode B, ModeDef? Mode)>();
        for (int h = 0; h + 1 < chain.Path.Count; h++)
        {
            // Radio 0.151.0: a hop by microwave is drawn and listed as the links it crosses.
            foreach ((RelayNode a, RelayNode b, double? margin) in RelayNodes.Crossed(nodes[chain.Path[h]], nodes[chain.Path[h + 1]], rules))
            {
                hops.Add((a.Tile, b.Tile, margin ?? chain.WorstMarginDb));
                links.Add((a, b, null));
            }
        }
        ReachDrawing.Keep(caller, hops);
        ConvoyLinks.Keep(caller, links);
        Note(start, chain, nodes);
        if (chain.WorstMarginDb < rules.workableDb && Seen.Wants("radio.faint-home", start.End.Thing))
            Seen.Note("radio.faint-home", start.End.Thing, start.Label, null, new[] { new KeyValuePair<string, double>("marginDb", chain.WorstMarginDb) });
        // Test row 1193: the number the pane shows, read out of its line, beside what is to spare.
        if (chain.WorstMarginDb < rules.workableDb && Seen.On)
        {
            string said = FaintText(chain.WorstMarginDb), words = SpeechLines.InHundred(chain.WorstMarginDb);
            if (Seen.WantsResult("radio.faint-words", said.Contains(words), start.End.Thing))
                Seen.Result("radio.faint-words", said.Contains(words), start.End.Thing, said.Trim(), null,
                    new[] { new KeyValuePair<string, double>("words", double.Parse(words)), new KeyValuePair<string, double>("marginDb", chain.WorstMarginDb) });
        }
        return new ConvoyReach(true, metres / 1000.0, horizon / 1000.0, chain.WorstMarginDb, line + FaintText(chain.WorstMarginDb), home.Tile,
            Faint: chain.WorstMarginDb < rules.workableDb);
    }

    static void Note(RelayNode start, RelayRule.Chain chain, List<RelayNode> nodes)
    {
        string detail = chain.Relays + " relays, " + chain.WorstMarginDb.ToString("0") + " dB";
        // Radio 0.169.0: what was pointed at the sky, where the way home goes up.
        if (chain.Relays > 0 && nodes[chain.Path[1]].Owner is ISpaceNode above)
        {
            // Radio 0.183.0: the flat antenna on a vehicle, and an ordinary hand-held that a satellite standing still hears as it is.
            string? how = start.End.Thing is VehiclePawn ? !start.End.LooksUp ? null : start.End.SkyShape == SkyShape.Flat ? "flat" : "dome"
                : !start.End.LooksUp ? above.Moves ? null : "handheld" : start.End.Radio.Props.skyAtRest ? "manpack" : "beam";
            if (how != null && Seen.Wants("radio.sky-road", start.End.Thing, how)) Seen.Note("radio.sky-road", start.End.Thing, detail, how);
        }
        if (start.Airborne) FlightRadio.Note(start, chain, nodes);
        else if (start.End.Thing is VehiclePawn)
        {
            // Radio 0.138.1: which of the vehicles' radios carried it (the dual-band and marine radios counted for nothing on the road before).
            string radio = VehicleVoice.NameOf(start.End);
            if (Seen.Wants("radio.road-radio", start.End.Thing, radio)) Seen.Note("radio.road-radio", start.End.Thing, start.Label + ", " + detail, radio);
        }
        else if (start.End.Thing?.TryGetComp<CompRadio>() is { } handheld)
        {
            // Radio 0.44.0: home by hand-held, worn or packed.
            string how = CaravanRadios.Worn(handheld) ? "worn" : "packed";
            if (Seen.Wants("radio.caravan-handheld", null, how)) Seen.Note("radio.caravan-handheld", null, start.Label + ", " + detail, how);
        }
        if (chain.Relays > 0 && Seen.Wants("radio.relay-chain", start.End.Thing)) Seen.Note("radio.relay-chain", start.End.Thing, detail);
        for (int i = 1; i <= chain.Relays; i++)
        {
            // Radio 0.138.1: a vehicle's repeater kit working beside a radio other than the remote control kit's.
            if (nodes[chain.Path[i]].End is not { Thing: VehiclePawn relay } end || VehicleVoice.NameOf(end) == "kit" || !Seen.Wants("radio.road-repeater", relay)) continue;
            Seen.Note("radio.road-repeater", relay, VehicleVoice.NameOf(end) + ", " + detail);
        }
    }

    /// <summary>Out of reach: said against the nearest home, straight, from whichever radio comes closest.</summary>
    static ConvoyReach OutOfReach(object caller, IReadOnlyList<RelayNode> starts, List<RelayNode> allHomes, RadioRulesDef rules)
    {
        PlanetTile here = starts[0].Tile;
        List<RelayNode> homes = allHomes.Where(home => WorldPlaces.SameLayer(here, home.Tile)).ToList();
        // Radio 0.100.0: every home is in orbit, and none stands high enough in this caller's sky.
        if (homes.Count == 0)
            return new ConvoyReach(false, 0, 0, double.NegativeInfinity, "PhobosRadioReach_OrbitTooLow".Translate(allHomes[0].Label.Named("HOME")).Resolve());
        PlanetTile nearestTile = homes.MinBy(home => WorldPlaces.TilesApart(here, home.Tile))!.Tile;
        RelayNode start = starts[0], nearest = homes.First(home => home.Tile == nearestTile);
        LinkEvaluation? direct = null;
        WorldTerrain.Blocking blocking = WorldTerrain.Blocking.None;
        foreach (RelayNode home in homes)
        {
            if (home.Tile != nearestTile) continue;
            foreach (RelayNode from in starts)
            {
                if (LinkBudgetService.EvaluateWorld(from.End, from.Tile, from.SiteMetres, home.End, home.Tile, home.SiteMetres, rules, out WorldTerrain.Blocking inWay)
                    is not { } link || direct != null && link.MarginDb <= direct.MarginDb) continue;
                (start, nearest, direct, blocking) = (from, home, link, inWay);
            }
        }
        // Radio 0.48.0: the hop straight to it, for the link sheet to say why.
        ConvoyLinks.Keep(caller, new List<(RelayNode A, RelayNode B, ModeDef? Mode)> { (start, nearest, null) });
        double far = WorldPlaces.TilesApart(here, nearest.Tile) * rules.metresPerWorldTile;
        double reachable = Propagation.RadioHorizonMetres(start.End.AntennaHeightMetres + start.SiteMetres, nearest.End.AntennaHeightMetres + nearest.SiteMetres);
        NamedArgument place = nearest.Label.Named("HOME"), farKm = WorldDistance.Text(WorldDistance.Km(here, nearest.Tile)).Named("KM");
        // Radio 0.138.1: no station there works any band of these radios (an aviation radio alone, with no aviation antenna at home).
        if (direct == null)
        {
            string bands = starts.SelectMany(from => from.End.Bands).Select(band => band.label).Distinct().ToCommaList(useAnd: true);
            return new ConvoyReach(false, far / 1000.0, reachable / 1000.0, double.NegativeInfinity,
                "PhobosRadioReach_NoSharedBand".Translate(place, bands.Named("BANDS")).Resolve());
        }
        double margin = direct.MarginDb;
        // Radio 0.41.0: inside the horizon, with high ground on the way costing more than the call is short by, the ground is the reason.
        bool blocked = far <= reachable && blocking.Any && margin + blocking.LossDb(direct.Band) >= SpeechLines.LeastDb(direct.Mode, rules);
        // Radio 0.48.0: the ground in the way is named with how far off it is, and a call past the horizon says when ground stands in the line too.
        NamedArgument ground = WorldTerrain.GroundLabel(blocking.Tile).Named("GROUND");
        NamedArgument away = (blocking.Any ? WorldDistance.Text(WorldDistance.Km(here, blocking.Tile)) : "0").Named("AWAY");
        string why = blocked
            ? "PhobosRadioReach_Blocked".Translate(place, farKm, ground, away, margin.ToString("0").Named("MARGIN")).Resolve()
            : (far > reachable ? "PhobosRadioReach_OverHorizon" : "PhobosRadioReach_TooWeak").Translate(place, farKm,
                (far / 1000.0).ToString("0").Named("RADIOKM"), (reachable / 1000.0).ToString("0").Named("HORIZON"), margin.ToString("0").Named("MARGIN")).Resolve();
        if (far > reachable && blocking.Any && blocking.OverLineMetres > 0) why += " " + "PhobosRadioReach_AlsoGround".Translate(ground, away).Resolve();
        if (blocked && Seen.Wants("radio.terrain-blocked", start.End.Thing))
            Seen.Note("radio.terrain-blocked", start.End.Thing, blocking.LossDb(direct.Band).ToString("0") + " dB lost to "
                + WorldTerrain.GroundLabel(blocking.Tile) + ", " + margin.ToString("0") + " dB to spare");
        // Radio 0.24.0: a relay that would have carried it, full of other calls.
        if (RelayNodes.BusyFor(starts[0].Owner) is { } busy) why += " " + "PhobosRadioReach_RelayBusy".Translate(busy.Named("RELAYS")).Resolve();
        return new ConvoyReach(false, far / 1000.0, reachable / 1000.0, margin, why);
    }
}
