using System;
using Phobos.Framework.WorldMap;
using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// One HF set a vehicle can carry in its HF radio bay (Radio 0.90.0; docs/development/radio-vehicle-hf.md, the owner's cards of 30 Nov
/// 2026: "Three sets"): the grant its fitting gives, the radio inside it as a thing the link budget can read (never on a map), and what
/// the set does beyond voice. Another mod adds its own in XML: a fitting for the HF radio bay that grants "RadioHf" and a name of its
/// own, and one of these naming that name.
/// </summary>
public class VehicleHfSetDef : Def
{
    /// <summary>What the set's fitting grants, beside "RadioHf".</summary>
    public string needsGrant = "";
    /// <summary>The radio inside: a thing with a radio comp, made once and never spawned. Its Morse key, modem and clock are its comp's.</summary>
    public ThingDef? unit;
    /// <summary>A tuner inside: it matches an antenna's mismatch, band by band, up to <see cref="tunerMaxSwr"/>.</summary>
    public bool tuner;
    /// <summary>The worst SWR its tuner matches (slice 24 of the 6 Dec 2026 round, FDP4): beyond it the reflected power is lost as well
    /// (<c>TunerRule.FeedLossDb</c>). [Authored] 10:1, as a vehicle set's tuner is made for whips and wires; a home station's built-in tuner
    /// is written at 3:1.</summary>
    public float tunerMaxSwr = 10f;
    /// <summary>Automatic link establishment: it answers and passes calls on with nobody aboard.</summary>
    public bool automaticLink;
    /// <summary>How much of the vehicle's own engine noise its noise blanker cuts, in dB.</summary>
    public float noiseBlankerDb;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (needsGrant.NullOrEmpty()) yield return "names no grant";
        if (unit?.GetCompProperties<CompProperties_Radio>() == null) yield return "its unit has no radio";
        if (noiseBlankerDb < 0f) yield return "noiseBlankerDb must not be below 0";
        if (tuner && tunerMaxSwr < 1f) yield return "a set with a tuner needs tunerMaxSwr of 1 or more";
    }
}

/// <summary>
/// One antenna for a vehicle's HF set, in its HF antenna mount (Radio 0.90.0; the owner's card of 30 Nov 2026: "Its own bay, three
/// antennas"): the grant its fitting gives and the antenna's own figures, band by band. Another mod adds its own in XML.
/// </summary>
public class VehicleHfAntennaDef : Def
{
    public string needsGrant = "";
    /// <summary>Its gain on a band not listed in <see cref="gainByBand"/>, in dBi.</summary>
    public float gainDbi;
    public List<BandGain> gainByBand = new();
    public float heightMetres = 3f;
    /// <summary>Whether it lies flat, as a wire does: on HF its ground wave then dies within a few kilometres, and the sky carries it.</summary>
    public bool horizontal;
    /// <summary>Up only while the vehicle stands still: a wire strung out to a pole.</summary>
    public bool haltedOnly;
    /// <summary>What it loses on every band behind a set with no tuner, in dB; 0 for an antenna that tunes itself. Read only for an antenna
    /// with no SWR figures (<see cref="swrByBand"/>, <see cref="swr"/>): kept for other modders' Defs from before slice 24.</summary>
    public float untunedLossDb;
    /// <summary>
    /// Its SWR on each band (slice 24 of the 6 Dec 2026 round; FDP4 in docs/development/vehicle-fittings-depth.md), and on a band not listed
    /// (<see cref="swr"/>; 0 with no SWR figures at all): with them, what it loses on a band comes from the home station's own tuner rule
    /// (<c>TunerRule.FeedLossDb</c>), through the set's tuner when it has one.
    /// </summary>
    public List<BandSwr> swrByBand = new();
    public float swr;
    /// <summary>It tunes itself at its base (a motorised whip): the cable sees no mismatch, and only <see cref="ownTunerLossDb"/> is paid.</summary>
    public bool tunesItself;
    public float ownTunerLossDb = 0.5f;
    /// <summary>The short cable from the set to it, matched, in dB [authored: a few metres of coax on HF].</summary>
    public float cableLossDb = 0.2f;

    /// <summary>Whether its losses come from its SWR (slice 24) rather than the flat <see cref="untunedLossDb"/>.</summary>
    public bool BySwr => tunesItself || swr >= 1f || swrByBand.Count > 0;

    /// <summary>Its SWR on a band: listed, else <see cref="swr"/>, else matched.</summary>
    public float SwrOn(BandDef band)
    {
        foreach (BandSwr entry in swrByBand) if (entry.band == band) return entry.swr;
        return System.Math.Max(1f, swr);
    }

    /// <summary>Its gain on a band, before any loss: listed, else <see cref="gainDbi"/>.</summary>
    public float GainOn(BandDef band)
    {
        foreach (BandGain entry in gainByBand) if (entry.band == band) return entry.gainDbi;
        return gainDbi;
    }

    /// <summary>What it loses on a band behind this set, in dB: by its SWR and the set's tuner (slice 24), or the flat figure without SWR figures.</summary>
    public float LossOn(BandDef band, VehicleHfSetDef set) =>
        !BySwr ? (set.tuner ? 0f : untunedLossDb)
            : (float)TunerRule.FeedLossDb(cableLossDb, SwrOn(band), set.tuner ? set.tunerMaxSwr : 0.0, tunesItself, ownTunerLossDb);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (needsGrant.NullOrEmpty()) yield return "names no grant";
        if (heightMetres <= 0f) yield return "heightMetres must be above 0";
        if (untunedLossDb < 0f) yield return "untunedLossDb must not be below 0";
        if (gainByBand.Any(g => g.band == null)) yield return "a gain names no band";
        if (swrByBand.Any(s => s.band == null || s.swr < 1f)) yield return "an SWR names no band, or is below 1";
        if (cableLossDb < 0f || ownTunerLossDb < 0f) yield return "cableLossDb and ownTunerLossDb must not be below 0";
    }
}

/// <summary>Why a vehicle's HF set cannot be worked now.</summary>
public enum HfFault { None, NoAntenna, WireDown, NoOperator, NoPower }

/// <summary>The vehicles' HF rules (Radio 0.90.0): the figures every set shares, authored, for the owner to tune in play.</summary>
public class VehicleHfRulesDef : Def
{
    /// <summary>What a moving vehicle's own engine and ignition cost its HF receiver, in dB more signal needed (authored; real mobile HF
    /// stations fight ignition noise). A set's noise blanker takes its own figure off this, never below 0.</summary>
    public float engineNoiseDb = 6f;

    public static VehicleHfRulesDef? Current => current ??= DefDatabase<VehicleHfRulesDef>.AllDefsListForReading.FirstOrDefault();
    static VehicleHfRulesDef? current;
}

/// <summary>
/// A vehicle's HF station (Radio 0.90.0; docs/development/radio-vehicle-hf.md): the set in its HF radio bay through the antenna on its
/// HF antenna mount, as one end the link budget weighs like any other. It is the convoy's way home where VHF cannot reach, by voice, by
/// Morse where each end has a key, and by weak-signal digital where each end can send it; and (the owner's card: "Yes, hand-held to HF
/// home") the way home for a hand-held's call that a vehicle's dual-band radio passes on. Straight to a home station, never through a
/// relay: the relays are VHF and UHF repeaters (docs/development/radio-advice-and-relays.md, "Relays").
/// <para>Cost: nothing runs on its own. Asked where a convoy's reach home is asked (at most once a tenth of a game hour a convoy, and only
/// after VHF found no way), and once the same while for a dual-band vehicle whose VHF finds no way: a look over the convoy's vehicles'
/// fittings, then one link budget for each home station's antenna, five HF bands each.</para>
/// </summary>
public static class VehicleHf
{
    /// <summary>What every HF set's fitting grants (HfRadio.xml); its feed says what powers it.</summary>
    public const string Grant = "RadioHf";

    static readonly List<FeedSegment> NoFeedline = new();
    static readonly Dictionary<ThingDef, Thing> units = new();

    /// <summary>The set's radio: one stateless thing a Def, its figures from its Def, never on a map.</summary>
    static CompRadio? RadioOf(VehicleHfSetDef set)
    {
        if (set.unit == null) return null;
        if (!units.TryGetValue(set.unit, out Thing? unit)) units[set.unit] = unit = ThingMaker.MakeThing(set.unit);
        return unit.TryGetComp<CompRadio>();
    }

    /// <summary>The HF set this vehicle carries, fitted and powered, or null.</summary>
    public static VehicleHfSetDef? SetOf(VehiclePawn vehicle)
    {
        // Radio 0.300.0 (PU5): tripped by a nuclear pulse, the vehicle's radio is off until reset or a day passes.
        if (RadioPulse.Tripped(vehicle)) return null;
        if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { } systems || !Feeds.Works(systems, Grant)) return null;
        foreach (VehicleHfSetDef set in DefDatabase<VehicleHfSetDef>.AllDefsListForReading)
            if (systems.Fittings.Grants(set.needsGrant)) return set;
        return null;
    }

    /// <summary>The HF antenna on this vehicle, standing, whether or not it is up now; null with none.</summary>
    public static VehicleHfAntennaDef? AntennaOf(VehiclePawn vehicle)
    {
        if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { } systems) return null;
        foreach (VehicleHfAntennaDef antenna in DefDatabase<VehicleHfAntennaDef>.AllDefsListForReading)
            if (systems.Fittings.Grants(antenna.needsGrant)) return antenna;
        return null;
    }

    /// <summary>Whether the vehicle is on the move: in a convoy that is travelling, or driving on a map.</summary>
    public static bool Moving(VehiclePawn vehicle) =>
        vehicle.Spawned ? vehicle.vehiclePather is { Moving: true }
        : vehicle.GetVehicleCaravan() is { } convoy ? VehicleMotion.Moving(convoy)
        // Radio 0.95.0: in the air its engines run.
        : vehicle.GetAerialVehicle() is { Flying: true };

    /// <summary>Whether this set can work Morse: a key of its own, or the vehicle's Morse key fitting beside it.</summary>
    public static bool Keyed(VehiclePawn vehicle, VehicleHfSetDef set) =>
        RadioOf(set)?.Props.morseKey == true
        || vehicle.GetComp<CompPhobosVehicleSystems>() is { } systems && systems.Fittings.Grants(VehicleRadios.MorseGrant);

    /// <summary>
    /// Why this vehicle's HF set cannot be worked now, or None when it can: no antenna, or its wire is
    /// down while the vehicle moves. Asked only of a vehicle with a set.
    /// </summary>
    public static HfFault WhyNot(VehiclePawn vehicle) =>
        AntennaOf(vehicle) is not { } antenna ? HfFault.NoAntenna
        : antenna.haltedOnly && Moving(vehicle) ? HfFault.WireDown
        : HfFault.None;

    /// <summary>The convoy's line for a set that cannot be worked.</summary>
    static string Line(HfFault fault) => fault switch
    {
        HfFault.NoAntenna => "PhobosRadioVehicleHf_NoAntenna".Translate().Resolve(),
        HfFault.WireDown => "PhobosRadioVehicleHf_WireDown".Translate().Resolve(),
        HfFault.NoOperator => "PhobosRadioVehicleHf_NoOperator".Translate().Resolve(),
        _ => "PhobosRadioVehicleHf_NoPower".Translate().Resolve(),
    };

    /// <summary>
    /// The vehicle's HF station as one end, or null: its set fitted and powered, its antenna standing and up. The antenna's gain is its
    /// own band by band, less what it loses behind a set with no tuner.
    /// </summary>
    public static RadioEndpoint? EndOf(VehiclePawn vehicle)
    {
        if (SetOf(vehicle) is not { } set || RadioOf(set) is not { } radio || WhyNot(vehicle) != HfFault.None || AntennaOf(vehicle) is not { } antenna) return null;
        // Slice 24 of the 6 Dec 2026 round (FDP4): what it loses comes band by band from its SWR and the set's tuner, as at a home station.
        Dictionary<BandDef, float>? byBand = null;
        float worst = 0f;
        bool beyond = false;
        foreach (BandDef band in radio.Props.bands)
        {
            float loss = antenna.LossOn(band, set);
            worst = System.Math.Max(worst, loss);
            beyond |= set.tuner && antenna.BySwr && !antenna.tunesItself && antenna.SwrOn(band) > set.tunerMaxSwr;
            (byBand ??= new Dictionary<BandDef, float>())[band] = antenna.GainOn(band) - loss;
        }
        float flat = radio.Props.bands.Count > 0 ? antenna.LossOn(radio.Props.bands[0], set) : antenna.LossOn(null!, set);
        if (!set.tuner && worst > 0f && Seen.Wants("radio.vehicle-hf-untuned", vehicle))
            Seen.Note("radio.vehicle-hf-untuned", vehicle, antenna.label, null, new[] { new KeyValuePair<string, double>("lossDb", worst) });
        if (beyond && Seen.Wants("radio.vehicle-hf-beyond-tuner", vehicle))
            Seen.Note("radio.vehicle-hf-beyond-tuner", vehicle, antenna.label + " behind " + set.label, null, new[] { new KeyValuePair<string, double>("lossDb", worst) });
        // Radio 0.139.0: where it stands on a map, so the machines round it are heard there.
        return new RadioEndpoint(vehicle, vehicle.Spawned ? vehicle.Position : IntVec3.Zero, radio, radio.Props.bands, antenna.heightMetres, antenna.gainDbi - flat, NoFeedline, antenna.LabelCap)
        {
            Horizontal = antenna.horizontal,
            GainByBand = byBand,
        };
    }

    /// <summary>A person of the player's who can work a radio: not downed, and able to talk.</summary>
    internal static bool Able(Pawn pawn) =>
        pawn.Faction == Faction.OfPlayer && pawn.RaceProps.Humanlike && !pawn.Dead && !pawn.Downed
        && RadioUsers.Talks(pawn);

    /// <summary>Whether any vehicle of this convoy carries an HF set, working or not: so the convoy has its radio button.</summary>
    public static bool AnyIn(Caravan convoy) =>
        convoy is VehicleCaravan vehicles && vehicles.VehiclesListForReading.Any(Carries);

    /// <summary>Whether this vehicle carries an HF set, working or not.</summary>
    public static bool Carries(VehiclePawn vehicle) => vehicle.GetComp<CompPhobosVehicleSystems>() is { } systems && systems.Fittings.Carries(Grant);

    /// <summary>
    /// The convoy's best HF station: the vehicle whose end sends the most on its best band. A set with no automatic link needs someone
    /// in the convoy able to work it. Null with none; <paramref name="why"/> then says why a set that is aboard cannot be worked.
    /// </summary>
    static (VehiclePawn Vehicle, VehicleHfSetDef Set, RadioEndpoint End)? BestIn(Caravan convoy, out HfFault why)
    {
        (VehiclePawn, VehicleHfSetDef, RadioEndpoint)? best = null;
        double bestSent = double.NegativeInfinity;
        foreach (var hf in UsableIn(convoy, out why))
        {
            double sent = Decibels.FromWatts(hf.End.TransmitPowerWatts) + hf.End.Bands.Max(hf.End.GainOn);
            if (sent <= bestSent) continue;
            bestSent = sent;
            best = hf;
        }
        return best;
    }

    /// <summary>Every HF station in the convoy that can be worked now; <paramref name="why"/> says why the first that is aboard cannot.</summary>
    static List<(VehiclePawn Vehicle, VehicleHfSetDef Set, RadioEndpoint End)> UsableIn(Caravan convoy, out HfFault why)
    {
        var usable = new List<(VehiclePawn, VehicleHfSetDef, RadioEndpoint)>();
        why = HfFault.None;
        if (convoy is not VehicleCaravan vehicles || convoy.Faction != Faction.OfPlayer) return usable;
        bool operatorAboard = convoy.PawnsListForReading.Any(Able);
        foreach (VehiclePawn vehicle in vehicles.VehiclesListForReading)
        {
            if (SetOf(vehicle) is not { } set) continue;
            if (!set.automaticLink && !operatorAboard)
            {
                if (why == HfFault.None) why = HfFault.NoOperator;
                continue;
            }
            if (EndOf(vehicle) is not { } end)
            {
                if (why == HfFault.None) why = WhyNot(vehicle);
                continue;
            }
            usable.Add((vehicle, set, end));
        }
        return usable;
    }

    /// <summary>
    /// The convoy's best HF station as an end between tiles, or null (Radio 0.92.0: for another faction's doctor): the same vehicle its
    /// reach home uses, under the same rules.
    /// </summary>
    public static RelayNode? ConvoyNode(Caravan convoy) =>
        BestIn(convoy, out _) is { } hf ? new RelayNode(hf.End, convoy.Tile, convoy.LabelCap, convoy, SiteMetres: RelayNode.SiteOf(convoy.Tile)) : null;

    /// <summary>Every HF station in the convoy as an end (Radio 0.137.0, a call to another faction from the road): each call goes through whichever
    /// serves it best, as at home.</summary>
    public static IEnumerable<RelayNode> ConvoyNodes(Caravan convoy) =>
        UsableIn(convoy, out _).Select(hf => new RelayNode(hf.End, convoy.Tile, convoy.LabelCap, convoy, SiteMetres: RelayNode.SiteOf(convoy.Tile)));

    /// <summary>
    /// A vehicle on a map as an HF end between tiles, for a call its dual-band radio passes on, or null: its set and antenna working, and
    /// someone able aboard to pass the call on unless the set links by itself. <paramref name="unattended"/> says nobody was aboard.
    /// </summary>
    public static RelayNode? GatewayNode(VehiclePawn vehicle, out bool unattended)
    {
        unattended = false;
        if (!vehicle.Spawned || SetOf(vehicle) is not { } set) return null;
        unattended = !vehicle.AllPawnsAboard.Any(Able);
        return unattended && !set.automaticLink ? null : StandingNode(vehicle);
    }

    /// <summary>A vehicle on a map as an HF end between tiles, whoever works it, or null: its set and antenna working (Radio 0.139.0).</summary>
    public static RelayNode? StandingNode(VehiclePawn vehicle) => vehicle.Spawned && EndOf(vehicle) is { } end
        ? new RelayNode(end, vehicle.Map.Tile, vehicle.LabelShort, vehicle, SiteMetres: RelayNode.SiteOf(vehicle.Map.Tile))
        : null;

    /// <summary>The best direct link from one end on a tile to a home station that passes <paramref name="suits"/>, in a mode.</summary>
    static (RelayNode Home, LinkEvaluation Link)? BestHome(RelayNode start, ModeDef? mode, Func<CompRadio, bool>? suits, RadioRulesDef rules, bool faint = true)
    {
        (RelayNode, LinkEvaluation)? best = null;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map)) continue;
            double site = RelayNode.SiteOf(map.Tile);
            foreach (CompRadio station in RadioNet.For(map).Stations)
            {
                if (!RadioFlare.Works(station.parent) || suits != null && !suits(station)) continue;
                foreach (RadioEndpoint end in RadioNet.For(map).EndpointsOf(station, RadioMod.Settings.metresPerCell))
                {
                    if (LinkBudgetService.EvaluateWorld(start.End, start.Tile, start.SiteMetres, end, map.Tile, site, rules, out _, mode) is not { } link || !(faint ? link.InTouch : link.Workable)) continue;
                    if (best is { } held && link.MarginDb <= held.Item2.MarginDb) continue;
                    best = (new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: site), link);
                }
            }
        }
        return best;
    }

    /// <summary>
    /// The best home station this HF end reaches, and how: by voice first, then by Morse where the set is keyed and a home station has a
    /// key, then by weak-signal digital where the set has a modem and a home station can send it. Null with no way. With nobody there to talk
    /// (<paramref name="unmanned"/>, Radio 0.178.0) faint speech comes last, since it carries no order.
    /// </summary>
    static (RelayNode Home, LinkEvaluation Link)? Work(RelayNode start, VehiclePawn vehicle, VehicleHfSetDef set, RadioRulesDef rules, out ModeDef? worked,
        out string how, bool voiceOnly = false, bool unmanned = false)
    {
        worked = null;
        how = "voice";
        (RelayNode Home, LinkEvaluation Link)? found = BestHome(start, null, null, rules, faint: !unmanned || voiceOnly);
        if (voiceOnly) return found;
        if (found == null && Keyed(vehicle, set) && DefDatabase<ModeDef>.GetNamedSilentFail("PhobosRadio_CW") is { } cw)
        {
            found = BestHome(start, cw, station => RadioUpgrades.HasMorseKey(station.parent), rules);
            worked = cw;
            how = "morse";
        }
        if (found == null && RadioOf(set)?.Props.digitalModem == true && RadioDigital.Mode is { } digital)
        {
            found = BestHome(start, digital, station => RadioDigital.Can(station.parent), rules);
            worked = digital;
            how = "digital";
        }
        if (found == null && unmanned && SpeechLines.ByWords)
        {
            found = BestHome(start, null, null, rules);
            worked = null;
            how = "voice";
        }
        return found;
    }

    /// <summary>The line for a reach home by HF.</summary>
    static string LineFor(string how, RelayNode home, LinkEvaluation link)
    {
        NamedArgument place = home.Label.Named("HOME"), far = (link.DistanceMetres / 1000.0).ToString("0").Named("KM"),
            spare = link.MarginDb.ToString("0").Named("MARGIN"), band = link.Band.label.Named("BAND");
        return how switch
        {
            "morse" => "PhobosRadioVehicleHf_InTouchMorse".Translate(place, far, band, spare).Resolve(),
            "digital" => "PhobosRadioVehicleHf_InTouchDigital".Translate(place, far, band, spare).Resolve(),
            _ => "PhobosRadioVehicleHf_InTouch".Translate(place, far, band, spare).Resolve(),
        };
    }

    /// <summary>
    /// What a tie-in's end answers the radio's digital rules (Radio 0.95.0): a vehicle's HF end sends digital when its set has a modem, and
    /// keeps time when its set has a clock; a vehicle's other ends (its VHF radio) never do; null for an end that is not a vehicle's.
    /// </summary>
    internal static (bool Can, bool Synced)? DigitalOf(RadioEndpoint end)
    {
        if (end.Thing is not VehiclePawn vehicle) return null;
        if (end.Bands.Count == 0 || end.Bands[0].path != BandPath.Hf || SetOf(vehicle) is not { } set || RadioOf(set) is not { } radio) return (false, false);
        return (radio.Props.digitalModem, radio.Props.timeSynced);
    }

    /// <summary>Whether a tie-in's end has a Morse key (Radio 0.137.0): a vehicle's HF set by its own key or the fitting beside it, its other ends
    /// never; null for an end that is not a vehicle's.</summary>
    internal static bool? KeyOf(RadioEndpoint end)
    {
        if (end.Thing is not VehiclePawn vehicle) return null;
        return end.Bands.Count > 0 && end.Bands[0].path == BandPath.Hf && SetOf(vehicle) is { } set && Keyed(vehicle, set);
    }

    /// <summary>
    /// The convoy's reach home by its vehicles' HF, or null with no way: by voice first, then by Morse where the set is keyed and a home
    /// station has a key, then by weak-signal digital where the set has a modem and a home station can send it. Asked after the convoy's
    /// VHF found no way home. With <paramref name="sayWhy"/> (a convoy with no other radio), a set aboard that reaches nobody answers out
    /// of touch with the reason, so the convoy's line is never blank. With <paramref name="voiceOnly"/> (Radio 0.138.1, weighed against a poor
    /// VHF way home), only by voice.
    /// </summary>
    public static ConvoyReach? ReachHome(Caravan convoy, bool sayWhy, bool voiceOnly = false)
    {
        if (BestIn(convoy, out HfFault why) is not { } hf)
        {
            if (!sayWhy || !AnyIn(convoy)) return null;
            ReachDrawing.Keep(convoy, null);
            return new ConvoyReach(false, 0, 0, double.NegativeInfinity, Line(why));
        }
        var start = new RelayNode(hf.End, convoy.Tile, convoy.LabelCap, convoy, SiteMetres: RelayNode.SiteOf(convoy.Tile));
        return ReachHome(convoy, start, hf.Vehicle, hf.Set, sayWhy, voiceOnly, convoy is VehicleCaravan vehicles && RoadOrders.NobodyAboard(vehicles));
    }

    /// <summary>
    /// The same for an aircraft in flight (Radio 0.95.0; docs/development/radio-vehicle-hf.md, "In flight"; one with a convoy's since 0.139.0): from the
    /// tile under it, through its wire aerial.
    /// </summary>
    public static ConvoyReach? ReachHome(AerialVehicleInFlight flight, bool sayWhy, bool voiceOnly = false, bool unmanned = false)
    {
        if (FlightRadio.HfNode(flight, out VehicleHfSetDef? set, out HfFault why) is { } start)
            return ReachHome(flight.Vehicle, start, flight.Vehicle, set!, sayWhy, voiceOnly, unmanned);
        if (!sayWhy || !Carries(flight.Vehicle)) return null;
        ReachDrawing.Keep(flight.Vehicle, null);
        return new ConvoyReach(false, 0, 0, double.NegativeInfinity, Line(why));
    }

    /// <summary>The way home of one HF end, its picture and its link sheet kept under <paramref name="caller"/>.</summary>
    static ConvoyReach? ReachHome(object caller, RelayNode start, VehiclePawn vehicle, VehicleHfSetDef set, bool sayWhy, bool voiceOnly,
        bool unmanned = false)
    {
        if (Work(start, vehicle, set, RadioRulesDef.Current, out ModeDef? worked, out string how, voiceOnly, unmanned) is not { } reached)
        {
            if (!sayWhy) return null;
            ReachDrawing.Keep(caller, null);
            return new ConvoyReach(false, 0, 0, double.NegativeInfinity, "PhobosRadioVehicleHf_OutOfReach".Translate(start.End.AntennaLabel.Named("ANTENNA")).Resolve());
        }
        // HF's own scale for the world (the rules' hfMetresPerWorldTile), as the link was weighed.
        double km = reached.Link.DistanceMetres / 1000.0;
        double margin = reached.Link.MarginDb;
        ReachDrawing.Keep(caller, new List<(PlanetTile From, PlanetTile To, double MarginDb)> { (start.Tile, reached.Home.Tile, margin) });
        ConvoyLinks.Keep(caller, new List<(RelayNode A, RelayNode B, ModeDef? Mode)> { (start, reached.Home, worked) });
        string seen = reached.Link.Band.label + ", " + margin.ToString("0") + " dB";
        if (start.Airborne)
        {
            if (Seen.Wants("radio.vehicle-hf-flight", vehicle, how)) Seen.Note("radio.vehicle-hf-flight", vehicle, seen, how);
        }
        else if (Seen.Wants("radio.vehicle-hf-reach", vehicle, how)) Seen.Note("radio.vehicle-hf-reach", vehicle, set.label + ", " + seen, how);
        // No horizon on HF: the ground wave and the sky carry it past the curve of the world.
        bool faint = how == "voice" && !reached.Link.Workable;
        return new ConvoyReach(true, km, km, margin, LineFor(how, reached.Home, reached.Link) + (faint ? HomeReach.FaintText(margin) : ""), reached.Home.Tile,
            Morse: how == "morse", Digital: how == "digital", Faint: faint);
    }

    /// <summary>
    /// The colony a vehicle on a map reaches by HF voice, and how much the link has to spare, or null (the owner's card of 30 Nov 2026:
    /// "Yes, hand-held to HF home"): for a hand-held's call its dual-band radio passes on, when its VHF finds no way home. Voice only, as
    /// the call is speech. A set with no automatic link needs someone aboard able to pass the call on; one with it stands empty.
    /// </summary>
    public static ReachedHome? HomeThrough(VehiclePawn vehicle)
    {
        if (GatewayNode(vehicle, out bool unattended) is not { } start) return null;
        if (BestHome(start, null, null, RadioRulesDef.Current) is not { } reached || reached.Home.Owner is not Map home) return null;
        string how = unattended ? "unattended" : "attended";
        if (Seen.Wants("radio.vehicle-hf-pass-on", vehicle, how))
            Seen.Note("radio.vehicle-hf-pass-on", vehicle, reached.Link.Band.label + ", " + reached.Link.MarginDb.ToString("0") + " dB", how);
        return new ReachedHome(home, reached.Link.MarginDb, reached.Home.End.Thing);
    }

    /// <summary>
    /// What a vehicle's HF end needs more to receive while the vehicle moves, in dB: its own engine's noise, less its set's noise blanker
    /// (registered with the radio's <see cref="EndNeeds"/>). Nothing for any other end, or standing still.
    /// </summary>
    internal static double EngineNoiseDb(RadioEndpoint end, ModeDef mode)
    {
        if (end.Thing is not VehiclePawn vehicle || end.Bands.Count == 0 || end.Bands[0].path != BandPath.Hf) return 0;
        if (VehicleHfRulesDef.Current is not { engineNoiseDb: > 0f } rules || !Moving(vehicle)) return 0;
        float cut = SetOf(vehicle)?.noiseBlankerDb ?? 0f;
        double noise = Math.Max(0.0, rules.engineNoiseDb - cut);
        string variant = cut > 0f ? "blanked" : "heard";
        if (Seen.Wants("radio.vehicle-hf-engine-noise", vehicle, variant))
            Seen.Note("radio.vehicle-hf-engine-noise", vehicle, mode.label, variant, new[] { new KeyValuePair<string, double>("needDb", noise) });
        return noise;
    }
}

/// <summary>Adds the HF set's line to every design of ours, and registers its engine noise (Radio 0.90.0).</summary>
[StaticConstructorOnStartup]
public static class VehicleHfStartup
{
    static VehicleHfStartup()
    {
        EndNeeds.Register(VehicleHf.EngineNoiseDb);
        // Radio 0.564.0 (EW25): a running petrol engine's sparks, for every radio round it.
        CarriedNoises.Register(IgnitionNoise.Collect);
        // Radio 0.95.0: the set's own modem and clock answer the digital rules; people aboard an aircraft in flight read its kept reach.
        RadioDigital.RegisterEnds(VehicleHf.DigitalOf);
        // Radio 0.137.0: and its Morse key answers for a call to another faction.
        RadioMorse.RegisterEnds(VehicleHf.KeyOf);
        AwayReach.Register(FlightRadio.KeptMargin);
        foreach (VehicleDef def in DefDatabase<VehicleDef>.AllDefsListForReading)
        {
            if (def.comps.Exists(c => c is CompProperties_PhobosVehicleSystems) && !def.comps.Exists(c => c is CompProperties_PhobosVehicleHf))
                def.comps.Add(new CompProperties_PhobosVehicleHf());
        }
    }
}

/// <summary>Gives a vehicle the inspect line for its HF set, and the button to call other factions. Added in code to every design with our vehicle systems; a modder need not write it.</summary>
public class CompProperties_PhobosVehicleHf : CompProperties
{
    public CompProperties_PhobosVehicleHf() => compClass = typeof(CompPhobosVehicleHf);
}

/// <summary>
/// The vehicle's inspect line for its HF set (Radio 0.90.0): the one thing it waits for (an antenna, or to stand still for its wire),
/// or which set works through which antenna; and its button to call other factions. Reads the fittings only, while the vehicle is selected; nothing ticks.
/// </summary>
public class CompPhobosVehicleHf : ThingComp
{
    public override string? CompInspectStringExtra()
    {
        if (parent is not VehiclePawn vehicle || !vehicle.Spawned || vehicle.Faction != Faction.OfPlayer) return null;
        string? set = SetLine(vehicle), sparks = IgnitionNoise.InspectLine(vehicle);
        return set == null ? sparks : sparks == null ? set : set + "\n" + sparks;
    }

    static string? SetLine(VehiclePawn vehicle)
    {
        if (VehicleHf.SetOf(vehicle) is not { } set) return null;
        NamedArgument named = set.label.Named("SET");
        switch (VehicleHf.WhyNot(vehicle))
        {
            case HfFault.NoAntenna: return "PhobosRadioVehicleHf_InspectNoAntenna".Translate(named).Resolve();
            case HfFault.WireDown: return "PhobosRadioVehicleHf_InspectWireDown".Translate(named).Resolve();
        }
        return "PhobosRadioVehicleHf_Inspect".Translate(named, VehicleHf.AntennaOf(vehicle)!.label.Named("ANTENNA")).Resolve();
    }

    /// <summary>Calls to other factions by whoever is aboard, through its HF set or voice radios (Radio 0.139.0, RV6).</summary>
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent is VehiclePawn vehicle && ParkedRadio.Button(vehicle) is { } call) yield return call.In(BarFamilyDefOf.PhobosBar_Radio, "radio.call");
    }
}
