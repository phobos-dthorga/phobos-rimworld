using System;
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
    /// <summary>A tuner inside: an antenna that needs one loses nothing for the lack of it.</summary>
    public bool tuner;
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
    /// <summary>What it loses on every band behind a set with no tuner, in dB; 0 for an antenna that tunes itself.</summary>
    public float untunedLossDb;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (needsGrant.NullOrEmpty()) yield return "names no grant";
        if (heightMetres <= 0f) yield return "heightMetres must be above 0";
        if (untunedLossDb < 0f) yield return "untunedLossDb must not be below 0";
        if (gainByBand.Any(g => g.band == null)) yield return "a gain names no band";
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
        float loss = set.tuner ? 0f : antenna.untunedLossDb;
        Dictionary<BandDef, float>? byBand = null;
        foreach (BandGain gain in antenna.gainByBand)
            if (gain.band != null) (byBand ??= new Dictionary<BandDef, float>())[gain.band] = gain.gainDbi - loss;
        if (loss > 0f && Seen.Wants("radio.vehicle-hf-untuned", vehicle))
            Seen.Note("radio.vehicle-hf-untuned", vehicle, antenna.label, null, new[] { new KeyValuePair<string, double>("lossDb", loss) });
        return new RadioEndpoint(vehicle, IntVec3.Zero, radio, radio.Props.bands, antenna.heightMetres, antenna.gainDbi - loss, NoFeedline, antenna.LabelCap)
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
        convoy is VehicleCaravan vehicles && vehicles.VehiclesListForReading.Any(v => v.GetComp<CompPhobosVehicleSystems>() is { } s && s.Fittings.Carries(Grant));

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
        if (!vehicle.Spawned || SetOf(vehicle) is not { } set || EndOf(vehicle) is not { } end) return null;
        unattended = !vehicle.AllPawnsAboard.Any(Able);
        if (unattended && !set.automaticLink) return null;
        return new RelayNode(end, vehicle.Map.Tile, vehicle.LabelShort, vehicle, SiteMetres: RelayNode.SiteOf(vehicle.Map.Tile));
    }

    /// <summary>The best direct link from one end on a tile to a home station that passes <paramref name="suits"/>, in a mode.</summary>
    static (RelayNode Home, LinkEvaluation Link)? BestHome(RelayNode start, ModeDef? mode, Func<CompRadio, bool>? suits, RadioRulesDef rules)
    {
        (RelayNode, LinkEvaluation)? best = null;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            double site = RelayNode.SiteOf(map.Tile);
            foreach (CompRadio station in RadioNet.For(map).Stations)
            {
                if (!RadioFlare.Works(station.parent) || suits != null && !suits(station)) continue;
                foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
                {
                    if (LinkBudgetService.EvaluateWorld(start.End, start.Tile, start.SiteMetres, end, map.Tile, site, rules, out _, mode) is not { InTouch: true } link) continue;
                    if (best is { } held && link.MarginDb <= held.Item2.MarginDb) continue;
                    best = (new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: site), link);
                }
            }
        }
        return best;
    }

    /// <summary>
    /// The best home station this HF end reaches, and how: by voice first, then by Morse where the set is keyed and a home station has a
    /// key, then by weak-signal digital where the set has a modem and a home station can send it. Null with no way.
    /// </summary>
    static (RelayNode Home, LinkEvaluation Link)? Work(RelayNode start, VehiclePawn vehicle, VehicleHfSetDef set, RadioRulesDef rules, out ModeDef? worked,
        out string how, bool voiceOnly = false)
    {
        worked = null;
        how = "voice";
        (RelayNode Home, LinkEvaluation Link)? found = BestHome(start, null, null, rules);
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

    // ---- In flight (Radio 0.95.0) ----

    /// <summary>How long a flight's answer is kept, in ticks: a tenth of a game hour, as a convoy's reach is.</summary>
    internal const int FlightKeepTicks = 250;
    static readonly Phobos.Framework.Persistence.TickCache<VehiclePawn, (double? marginDb, string? line)> aloft = new(FlightKeepTicks * 2, 64);

    /// <summary>
    /// Works out an aircraft in flight's reach home by its HF set and keeps it (docs/development/radio-vehicle-hf.md, "In flight"): from the
    /// tile under it, through its wire aerial, by voice, Morse or digital. A set that does not link by itself needs someone aboard able to
    /// talk. Called by the flight's own comp once a tenth of a game hour, only for an aircraft that carries a set.
    /// </summary>
    public static void FlightLook(AerialVehicleInFlight flight, VehiclePawn vehicle)
    {
        aloft.Set(vehicle, (null, null));
        if (SetOf(vehicle) is not { } set) return;
        if (!set.automaticLink && !vehicle.AllPawnsAboard.Any(Able))
        {
            aloft.Set(vehicle, (null, Line(HfFault.NoOperator)));
            return;
        }
        if (EndOf(vehicle) is not { } end)
        {
            aloft.Set(vehicle, (null, Line(WhyNot(vehicle))));
            return;
        }
        PlanetTile tile = WorldHelper.GetNearestTile(flight.DrawPos);
        if (!tile.Valid) return;
        double height = Math.Max(0.0, AirCombat.TrackCruiseMetres(vehicle, AirCombat.Track(vehicle), out _) - Phobos.Framework.WorldMap.TileAir.ElevationMetres(tile));
        var start = new RelayNode(end, tile, vehicle.LabelShort, vehicle, SiteMetres: height, Airborne: true, Moving: true);
        if (Work(start, vehicle, set, RadioRulesDef.Current, out _, out string how) is not { } reached)
        {
            aloft.Set(vehicle, (null, "PhobosRadioVehicleHf_OutOfReach".Translate(end.AntennaLabel.Named("ANTENNA")).Resolve()));
            return;
        }
        aloft.Set(vehicle, (reached.Link.MarginDb, LineFor(how, reached.Home, reached.Link)));
        if (Seen.Wants("radio.vehicle-hf-flight", vehicle, how))
            Seen.Note("radio.vehicle-hf-flight", vehicle, reached.Link.Band.label + ", " + reached.Link.MarginDb.ToString("0") + " dB", how);
    }

    /// <summary>An aircraft in flight's kept line, while fresh, or null.</summary>
    public static string? FlightLine(VehiclePawn vehicle) => aloft.TryGet(vehicle, out var held) ? held.line : null;

    /// <summary>What someone aboard an aircraft in flight has to spare home, from its kept answer, or null: the in-touch mood reads it.</summary>
    internal static double? FlightMargin(Pawn pawn)
    {
        if (pawn.Spawned) return null;
        return pawn.GetVehicle() is { } vehicle && aloft.TryGet(vehicle, out var held) ? held.marginDb : null;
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
        RadioRulesDef rules = RadioRulesDef.Current;
        if (BestIn(convoy, out HfFault why) is not { } hf)
        {
            if (!sayWhy || !AnyIn(convoy)) return null;
            ReachDrawing.Keep(convoy, null);
            return new ConvoyReach(false, 0, 0, double.NegativeInfinity, Line(why));
        }
        var start = new RelayNode(hf.End, convoy.Tile, convoy.LabelCap, convoy, SiteMetres: RelayNode.SiteOf(convoy.Tile));
        var found = Work(start, hf.Vehicle, hf.Set, rules, out ModeDef? worked, out string how, voiceOnly);
        if (found is not { } reached)
        {
            if (!sayWhy) return null;
            ReachDrawing.Keep(convoy, null);
            return new ConvoyReach(false, 0, 0, double.NegativeInfinity, "PhobosRadioVehicleHf_OutOfReach".Translate(hf.End.AntennaLabel.Named("ANTENNA")).Resolve());
        }
        // HF's own scale for the world (the rules' hfMetresPerWorldTile), as the link was weighed.
        double km = reached.Link.DistanceMetres / 1000.0;
        double margin = reached.Link.MarginDb;
        ReachDrawing.Keep(convoy, new List<(PlanetTile From, PlanetTile To, double MarginDb)> { (convoy.Tile, reached.Home.Tile, margin) });
        ConvoyLinks.Keep(convoy, new List<(RelayNode A, RelayNode B, ModeDef? Mode)> { (start, reached.Home, worked) });
        string line = LineFor(how, reached.Home, reached.Link);
        if (Seen.Wants("radio.vehicle-hf-reach", hf.Vehicle, how))
            Seen.Note("radio.vehicle-hf-reach", hf.Vehicle, hf.Set.label + ", " + reached.Link.Band.label + ", " + margin.ToString("0") + " dB", how);
        // No horizon on HF: the ground wave and the sky carry it past the curve of the world.
        return new ConvoyReach(true, km, km, margin, line, reached.Home.Tile, Morse: how == "morse", Digital: how == "digital");
    }

    /// <summary>
    /// The colony a vehicle on a map reaches by HF voice, and how much the link has to spare, or null (the owner's card of 30 Nov 2026:
    /// "Yes, hand-held to HF home"): for a hand-held's call its dual-band radio passes on, when its VHF finds no way home. Voice only, as
    /// the call is speech. A set with no automatic link needs someone aboard able to pass the call on; one with it stands empty.
    /// </summary>
    public static (Map Home, double MarginDb)? HomeThrough(VehiclePawn vehicle)
    {
        if (GatewayNode(vehicle, out bool unattended) is not { } start) return null;
        if (BestHome(start, null, null, RadioRulesDef.Current) is not { } reached || reached.Home.Owner is not Map home) return null;
        string how = unattended ? "unattended" : "attended";
        if (Seen.Wants("radio.vehicle-hf-pass-on", vehicle, how))
            Seen.Note("radio.vehicle-hf-pass-on", vehicle, reached.Link.Band.label + ", " + reached.Link.MarginDb.ToString("0") + " dB", how);
        return (home, reached.Link.MarginDb);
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
        // Radio 0.95.0: the set's own modem and clock answer the digital rules; people aboard an aircraft in flight read its kept reach.
        RadioDigital.RegisterEnds(VehicleHf.DigitalOf);
        // Radio 0.137.0: and its Morse key answers for a call to another faction.
        RadioMorse.RegisterEnds(VehicleHf.KeyOf);
        AwayReach.Register(VehicleHf.FlightMargin);
        foreach (VehicleDef def in DefDatabase<VehicleDef>.AllDefsListForReading)
        {
            if (def.comps.Exists(c => c is CompProperties_PhobosVehicleSystems) && !def.comps.Exists(c => c is CompProperties_PhobosVehicleHf))
                def.comps.Add(new CompProperties_PhobosVehicleHf());
        }
    }
}

/// <summary>Gives a vehicle the inspect line for its HF set. Added in code to every design with our vehicle systems; a modder need not write it.</summary>
public class CompProperties_PhobosVehicleHf : CompProperties
{
    public CompProperties_PhobosVehicleHf() => compClass = typeof(CompPhobosVehicleHf);
}

/// <summary>
/// The vehicle's inspect line for its HF set (Radio 0.90.0): the one thing it waits for (an antenna, or to stand still for its wire),
/// or which set works through which antenna. Reads the fittings only, while the vehicle is selected; nothing ticks.
/// </summary>
public class CompPhobosVehicleHf : ThingComp
{
    public override string? CompInspectStringExtra()
    {
        if (parent is not VehiclePawn vehicle || !vehicle.Spawned || vehicle.Faction != Faction.OfPlayer || VehicleHf.SetOf(vehicle) is not { } set) return null;
        NamedArgument named = set.label.Named("SET");
        switch (VehicleHf.WhyNot(vehicle))
        {
            case HfFault.NoAntenna: return "PhobosRadioVehicleHf_InspectNoAntenna".Translate(named).Resolve();
            case HfFault.WireDown: return "PhobosRadioVehicleHf_InspectWireDown".Translate(named).Resolve();
        }
        return "PhobosRadioVehicleHf_Inspect".Translate(named, VehicleHf.AntennaOf(vehicle)!.label.Named("ANTENNA")).Resolve();
    }
}

/// <summary>
/// An aircraft in flight's HF set (Radio 0.95.0; docs/development/radio-vehicle-hf.md, "In flight"): once a tenth of a game hour, for a
/// player's aircraft that carries a set, its reach home is worked out and kept; its inspect text says how it stands. Added to the flight's
/// world object by the radio's own patch. Cost: a modulo each tick for every flight; for one with a set, one link budget for each home
/// station's antenna each tenth of an hour. Saves nothing.
/// </summary>
public class WorldObjectComp_PhobosFlightHf : WorldObjectComp
{
    public override void CompTick()
    {
        if ((Find.TickManager.TicksGame + parent.ID) % VehicleHf.FlightKeepTicks != 0) return;
        if (parent is not AerialVehicleInFlight { Flying: true, Vehicle: { } vehicle } flight || vehicle.Faction != Faction.OfPlayer) return;
        if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { } systems || !systems.Fittings.Carries(VehicleHf.Grant)) return;
        VehicleHf.FlightLook(flight, vehicle);
    }

    public override string? CompInspectStringExtra() =>
        parent is AerialVehicleInFlight { Vehicle: { } vehicle } ? VehicleHf.FlightLine(vehicle) : null;
}
