using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.Services;

/// <summary>A link between two endpoints: the budget, and the band and mode it was computed for.</summary>
public sealed class LinkEvaluation
{
    public RadioEndpoint A { get; }
    public RadioEndpoint B { get; }
    public BandDef Band { get; }
    public ModeDef Mode { get; }
    public LinkBudget Budget { get; }
    public double DistanceMetres { get; }
    /// <summary>The colony's machine noise at each end's receiver input on this link's band, in 12.5 kHz, in dBm, or −∞.</summary>
    public double LocalNoiseAtADbm { get; }
    public double LocalNoiseAtBDbm { get; }
    /// <summary>Jamming at each end's receiver input on this link's band and mode, in dBm, or −∞ (Radio 0.45.0, EW1).</summary>
    public double JammingAtADbm { get; }
    public double JammingAtBDbm { get; }

    public LinkEvaluation(RadioEndpoint a, RadioEndpoint b, BandDef band, ModeDef mode, LinkBudget budget,
        double distanceMetres, double localNoiseAtADbm, double localNoiseAtBDbm,
        double jammingAtADbm = double.NegativeInfinity, double jammingAtBDbm = double.NegativeInfinity)
    {
        JammingAtADbm = jammingAtADbm;
        JammingAtBDbm = jammingAtBDbm;
        A = a;
        B = b;
        Band = band;
        Mode = mode;
        Budget = budget;
        NoiseFigureADb = a.NoiseFigureOn(band);
        NoiseFigureBDb = b.NoiseFigureOn(band);
        DistanceMetres = distanceMetres;
        LocalNoiseAtADbm = localNoiseAtADbm;
        LocalNoiseAtBDbm = localNoiseAtBDbm;
    }

    /// <summary>The noise figure each end's floor was worked out by, in dB: its receiver's, but for an antenna that looks up (Radio 0.155.0).</summary>
    public double NoiseFigureADb { get; init; }
    public double NoiseFigureBDb { get; init; }
    /// <summary>The way round by the air, when that is what carries it past the horizon (Radio 0.187.0, RU13); null for any other link.</summary>
    public ScatterPath? Scatter { get; init; }
    /// <summary>What the antenna of an end on the ground loses by looking along the ground and not up at the other, in dB (Radio 0.155.0); 0 on any other link.</summary>
    public double OverheadLossDb { get; init; }

    /// <summary>What it carries as data, kept by <see cref="RadioData.Of"/>, and the rule it was worked out by (Radio 0.142.0).</summary>
    internal DataLink? Data;
    internal DataSpeedChoice DataBy;

    public LinkOutcome Outcome => Budget.Outcome;
    public double MarginDb => Budget.MarginDb;
    /// <summary>Whether the two ends are in touch: a workable line, or where spoken words are counted any that carries some (<see cref="SpeechLines.LeastDb"/>).</summary>
    public bool InTouch => MarginDb >= SpeechLines.LeastDb(Mode, RadioRulesDef.Current);
    /// <summary>In touch with no need to count words.</summary>
    public bool Workable => Outcome >= LinkOutcome.Workable;

    /// <summary>Jamming at the receiver of the direction that limits this link, in dBm, or −∞.</summary>
    public double JammingAtLimitingReceiverDbm => Budget.ReverseLimits ? JammingAtADbm : JammingAtBDbm;

    /// <summary>
    /// Whether jamming is what holds this link back (Radio 0.45.0, EW1): at the limiting direction's receiver it raises the floor by more
    /// than the rules' figure over what that receiver hears anyway. The plain reason, the lost-link letter and the notes ask this one place.
    /// </summary>
    public bool JammingLimits
    {
        get
        {
            var jamming = JammingAtLimitingReceiverDbm;
            if (double.IsNegativeInfinity(jamming)) return false;
            var receiverDb = Budget.ReverseLimits ? NoiseFigureADb : NoiseFigureBDb;
            var local = Budget.ReverseLimits ? LocalNoiseAtADbm : LocalNoiseAtBDbm;
            var without = NoiseFloor.TotalDbm(Mode.bandwidthHz, receiverDb, local);
            return Budget.Limiting.Inputs.NoiseFloorDbm - without > RadioRulesDef.Current.jammingRaisesFloorDb;
        }
    }
}

/// <summary>
/// The single source of truth: every contact is decided here, in both directions, on the best band the
/// two ends share. The UI only shows what this returns.
/// </summary>
public static partial class LinkBudgetService
{
    /// <summary>
    /// Seen in play: a station's gear sparing it the colony's noise on a link, and by how much (the blanker Radio 0.86.0; the rest Radio 0.164.0, rows
    /// 1093 to 1095). Each figure is read first, so a station without one costs a comparison; the sums only while the setting is on and it is
    /// not yet seen.
    /// </summary>
    private static void NoteCures(RadioEndpoint station, in LocalNoise local, BandDef band)
    {
        if (double.IsNegativeInfinity(local.TotalDbm)) return;
        NoiseCuts cuts = station.NoiseCuts;
        if (cuts.ClicksDb > 0 && Seen.Wants("radio.noise-blanker", station.Thing))
            Seen.Note("radio.noise-blanker", station.Thing, "colony noise cut", null, Db("cutDb", cuts.ClicksDb));
        if (cuts.LoudestDb > 0 && Seen.Wants("radio.noise-canceller", station.Thing))
        {
            NoiseSlopes slopes = NoiseService.Slopes;
            Seen.Note("radio.noise-canceller", station.Thing, "colony noise cut", null, Db("quieterDb",
                local.HeardDbm(slopes, band.centreMHz, 0, cuts with { LoudestDb = 0 }) - local.HeardDbm(slopes, band.centreMHz, 0, cuts)));
        }
        // A software radio's own cut of the whistles is no upgrade, so only a filter's is noted.
        if (cuts.WhistlesDb > 0 && station.Radio.Props.whistleCutDb <= 0f && Seen.Wants("radio.notch-filter", station.Thing))
            Seen.Note("radio.notch-filter", station.Thing, "colony noise cut", null, Db("cutDb", cuts.WhistlesDb));
        if (station.ChokeNoiseDb > 0f && station.ChokedDb(band) is > 0 and var choked && Seen.Wants("radio.chokes-noise", station.Thing))
            Seen.Note("radio.chokes-noise", station.Thing, "colony noise cut", null, Db("cutDb", choked));
    }

    private static void NoteDiversity(RadioEndpoint station, BandDef band, ModeDef mode)
    {
        if (station.DiversityOn(band, mode) is > 0f and var db && Seen.Wants("radio.diversity", station.Thing))
            Seen.Note("radio.diversity", station.Thing, band.label + ", " + mode.label, null, Db("helpDb", db));
    }

    private static void NoteProcessor(RadioEndpoint station, LinkEvaluation link)
    {
        if (station.SpeechHelpDb(link.Mode) is > 0f and var db && link.InTouch && Seen.Wants("radio.speech-processor", station.Thing))
            Seen.Note("radio.speech-processor", station.Thing, link.Band.label, null, Db("helpDb", db));
    }

    /// <summary>An adaptive array's beam at work (Radio 0.194.0, RU3).</summary>
    private static void NoteArray(RadioEndpoint station, LinkEvaluation link)
    {
        if (station.ArrayOn(link.Band) && link.InTouch && Seen.Wants("radio.adaptive-array", station.Thing))
            Seen.Note("radio.adaptive-array", station.Thing, link.Band.label + ", " + station.AntennaLabel, null, Db("gainDbi", station.GainOn(link.Band)));
    }

    /// <summary>The gain each kind of ground-plane had on the last link by it, in dBi, for test row 466. Filled only while notes are taken.</summary>
    private static float compactDbi = float.NaN, fullSizeDbi = float.NaN;

    /// <summary>Test row 466: what the two kinds of ground-plane gain, as links by them had it. With no tune-up or array on them, which would add to it.</summary>
    private static void NoteWhip(RadioEndpoint station, BandDef band)
    {
        // Asked first (Radio 0.579.1): once the note is written, nothing below is read again.
        if (!Seen.Wants("radio.ground-plane-gain")) return;
        if (station.TunedDb != 0f || station.ArrayDbi > 0f || !UnityData.IsInMainThread || station.Thing is not { Spawned: true, Map: { } map } || !station.Cell.InBounds(map)) return;
        foreach (Thing thing in station.Cell.GetThingList(map))
        {
            if (thing.def.defName == "PhobosRadio_Whip") compactDbi = station.GainOn(band);
            else if (thing.def.defName == "PhobosRadio_WhipFullSize") fullSizeDbi = station.GainOn(band);
        }
        if (!float.IsNaN(compactDbi) && !float.IsNaN(fullSizeDbi))
            Seen.Note("radio.ground-plane-gain", null, band.label, null, new[] { new KeyValuePair<string, double>("compactDbi", compactDbi), new KeyValuePair<string, double>("fullSizeDbi", fullSizeDbi) });
    }

    private static KeyValuePair<string, double>[] Db(string figure, double db) => new[] { new KeyValuePair<string, double>(figure, db) };

    public static LinkEvaluation? Evaluate(Map map, RadioEndpoint a, RadioEndpoint b, NoiseService noise, RadioRulesDef rules,
        float metresPerCell)
    {
        var mode = a.Mode;
        var distanceMetres = a.Cell.DistanceTo(b.Cell) * metresPerCell;
        // Radio 0.117.0 (rows MN4, MN5): the colony's noise at each antenna by kind, heard by band below, the blanker cutting the clicks.
        var localAtA = noise.LocalNoiseAtAntenna(a.Cell, metresPerCell);
        var localAtB = noise.LocalNoiseAtAntenna(b.Cell, metresPerCell);
        var bands = rules.MarginBands;

        LinkEvaluation? best = null;
        var crossings = ObstructionService.Walk(map, a.Cell, a.AntennaHeightMetres, b.Cell, b.AntennaHeightMetres, rules);
        // Radio 0.248.0 (JAM8): the link is on the station's nets, wherever they sit.
        var place = b.Place.Known ? b.Place : a.Place;
        foreach (var band in a.Bands)
        {
            // Radio 0.410.0 (RS7): a band for orbit alone carries nothing across a map.
            if (!b.Bands.Contains(band) || band.skyOnly) continue;
            var sideA = a.Side(band);
            var sideB = b.Side(band);
            // Radio 0.158.0: as it reaches each receiver, through its own antenna and cable.
            var noiseAtA = a.HeardNoiseDbm(localAtA, band, sideA);
            var noiseAtB = b.HeardNoiseDbm(localAtB, band, sideB);
            NoteCures(b, localAtB, band);
            var floorAtA = NoiseFloor.TotalDbm(mode.bandwidthHz, a.NoiseFigureOn(band), noiseAtA);
            var floorAtB = NoiseFloor.TotalDbm(mode.bandwidthHz, b.NoiseFigureOn(band), noiseAtB);
            var pathLoss = PathLossDb(distanceMetres, band);
            var obstruction = crossings.LossDb(band);
            // Radio 0.45.0 (EW1): jamming on this band, through each receiver's own antenna and cable.
            var jamAtA = JammingAtInputDbm(noise.JammingDbm(a.Cell, metresPerCell, mode.bandwidthHz, band, place), sideA);
            var jamAtB = JammingAtInputDbm(noise.JammingDbm(b.Cell, metresPerCell, mode.bandwidthHz, band, place), sideB);
            var forward = new LinkDirection(Inputs(sideA, sideB, pathLoss, obstruction, NoiseFloor.WithJammingDbm(floorAtB, jamAtB), mode));
            var reverse = new LinkDirection(Inputs(sideB, sideA, pathLoss, obstruction, NoiseFloor.WithJammingDbm(floorAtA, jamAtA), mode));
            var budget = new LinkBudget(forward, reverse, bands);
            if (best == null || budget.MarginDb > best.MarginDb)
            {
                best = new LinkEvaluation(a, b, band, mode, budget, distanceMetres, noiseAtA, noiseAtB, jamAtA, jamAtB);
            }
        }
        return best;
    }

    /// <summary>
    /// A link between two ends on different world tiles (Radio 0.21.0, phase 2's first step; EM33): free space over the distance between the
    /// tiles (the greater of free space and plane earth since 0.22.0), both directions as on a map, and nothing past the radio horizon of the
    /// two antennas, each lifted by its tile's ground (Propagation.SiteHeightMetres). No walls or local noise between tiles: a quiet rural
    /// floor at each end (simplifications, labelled in the radio's records), save for jamming since 0.75.0 (EW3): each end hears its map's
    /// jammers and any jammer flying over its tile. Since Radio 0.41.0 the high ground between the two tiles costs
    /// signal inside the horizon (<paramref name="terrainFigure"/>, from <see cref="WorldTerrain.Between"/>; nothing by default).
    /// <b>A contact between two tiles goes through the overload that takes the tiles</b>, which reads the ground between them; this one is
    /// the arithmetic, for a caller that has read the ground already (the world map's picture).
    /// </summary>
    public static LinkEvaluation? EvaluateWorld(RadioEndpoint a, RadioEndpoint b, double distanceMetres, RadioRulesDef rules,
        double siteAMetres = 0, double siteBMetres = 0, ModeDef? mode = null, double terrainFigure = double.NegativeInfinity)
        => EvaluateWorld(a, b, distanceMetres, rules, siteAMetres, siteBMetres, mode, terrainFigure, null, null);

    /// <summary>
    /// The arithmetic, with the two tiles when known (Radio 0.62.0): an HF band between tiles is weighed only with them, as its loss is the
    /// ground wave over their grounds at HF's own scale and its floor takes the atmosphere's noise at each receiver
    /// (<see cref="HfService"/>; no horizon and no hills, a smooth Earth). Without the tiles an HF band is left out.
    /// </summary>
    static LinkEvaluation? EvaluateWorld(RadioEndpoint a, RadioEndpoint b, double distanceMetres, RadioRulesDef rules, double siteAMetres,
        double siteBMetres, ModeDef? mode, double terrainFigure, RimWorld.Planet.PlanetTile? tileA, RimWorld.Planet.PlanetTile? tileB,
        bool space = false, double untrackedDopplerElevationRadians = double.NaN, double bounceSquareMetres = 0, double bounceRangeBMetres = 0,
        bool hfOnly = false, SkyHop? sky = null, bool guardOnly = false, bool oneWay = false, BandDef? only = null)
    {
        // Radio 0.22.0: each end's height above the plain is its aerial and its tile's ground (hilltops), for the horizon and plane earth.
        var heightA = a.AntennaHeightMetres + siteAMetres;
        var heightB = b.AntennaHeightMetres + siteBMetres;
        // Radio 0.40.0: a link may be worked in another mode than the radio's own (Morse, when both ends have a key).
        mode ??= a.Mode;
        // Radio 0.117.0 (the owner's card of 1 Dec 2026): an end standing on a map hears its colony's machine noise, by band below.
        var localAtA = ColonyNoiseAt(a);
        var localAtB = ColonyNoiseAt(b);
        // Radio 0.90.0: and what a tie-in adds at an end of its own (a moving vehicle's engine noise at its HF set).
        // Radio 0.186.0 (RU19): and what the other end's speech processor spares it.
        double shiftA = RadioDigital.NeedShiftDb(a, mode) + EndNeeds.Of(a, mode) - b.SpeechHelpDb(mode),
            shiftB = RadioDigital.NeedShiftDb(b, mode) + EndNeeds.Of(b, mode) - a.SpeechHelpDb(mode);
        // Radio 0.109.0 (slice F): a beam's gain is toward the far end, on a link between two tiles of one layer; along the ground the
        // bearing from each end to the other (degrees clockwise from north).
        double? bearingAB = null, bearingBA = null;
        // Radio 0.260.0 (OH10): and between the ground and orbit, toward the ground beneath the one up there.
        if ((a.Directional || b.Directional) && tileA is { } fromTile && tileB is { } toTile && fromTile != toTile && SpacePath.Pairs(fromTile, toTile))
        {
            bearingAB = SpacePath.Heading(fromTile, toTile);
            bearingBA = SpacePath.Heading(toTile, fromTile);
        }
        LinkEvaluation? best = null;
        foreach (var band in a.Bands)
        {
            if (!b.Bands.Contains(band) || hfOnly && band.path != BandPath.Hf || only != null && band != only) continue;
            // Radio 0.478.0 (RD35): a call on guard goes only on a band with a guard frequency.
            if (guardOnly && band.guardMHz <= 0f) continue;
            // Radio 0.410.0 (RS7): a band for satellites alone carries nothing but a hop to or from one (no call along the ground, to a home in orbit or off the moon).
            if (band.skyOnly && !(space && sky is { } toOrbit && (toOrbit.SatelliteA || toOrbit.SatelliteB))) continue;
            // Radio 0.89.0: with what each end needs more or less in this mode.
            EndSide sideA = a.Side(band) with { NeedShiftDb = shiftA }, sideB = b.Side(band) with { NeedShiftDb = shiftB };
            double heardA = Heard(a, localAtA, band, sideA), heardB = Heard(b, localAtB, band, sideB);
            double floorAtA = NoiseFloor.TotalDbm(mode.bandwidthHz, a.NoiseFigureOn(band), heardA);
            double floorAtB = NoiseFloor.TotalDbm(mode.bandwidthHz, b.NoiseFigureOn(band), heardB);
            double pathLoss, obstruction, floorA = floorAtA, floorB = floorAtB, metres = distanceMetres;
            ScatterPath? scattered = null;
            if (space)
            {
                // Radio 0.100.0: ground to orbit is free space, with no ground wave, hills or horizon; HF only from the ionosphere's limit up,
                // which follows the sky where the path pierces it since Radio 0.251.0 (docs/development/radio-from-orbit.md, OH4).
                if (!SpacePath.CrossesNow(band, tileA, tileB, sky, bounceSquareMetres > 0, rules)) continue;
                // Radio 0.132.0 (EM1): a bounce off an object in orbit is the bistatic sum over both ranges, never two hops.
                pathLoss = bounceSquareMetres > 0 ? EmeRule.LossDb(band.centreMHz, bounceSquareMetres, distanceMetres, bounceRangeBMetres)
                    : PathLossDb(distanceMetres, band);
                if (!double.IsNaN(untrackedDopplerElevationRadians))
                    pathLoss += DopplerRule.LossDb(DopplerRule.ShiftHz(band.centreMHz, rules.satelliteSpeedMetresPerSecond, untrackedDopplerElevationRadians),
                        mode.bandwidthHz, rules.dopplerLossCapDb);
                obstruction = 0;
            }
            else if (band.path == BandPath.Hf)
            {
                if (tileA is not { } ta || tileB is not { } tb) continue;
                metres = distanceMetres / rules.metresPerWorldTile * rules.hfMetresPerWorldTile;
                double km = metres / 1000.0;
                double? groundWave = HfService.GroundWaveDb(band, ta, tb, km, a.AntennaHeightMetres, b.AntennaHeightMetres, a.Horizontal, b.Horizontal);
                // Radio 0.64.0: the skywave too, when the band is open on this path today; the stronger of the two carries the call.
                double? skywave = HfService.SkywaveDb(band, ta, tb, km, a.AntennaHeightMetres, b.AntennaHeightMetres, a.Horizontal, b.Horizontal,
                    a.OverheadDb, b.OverheadDb);
                // Radio 0.205.0 (docs/development/radio-over-the-horizon.md, OH9): on the clearest channel, as a radar that listens to this sky hears it.
                if (skywave != null) skywave -= RadarBands.ClearChannelDb(ta, tb);
                if (groundWave is null && skywave is null) continue;
                pathLoss = System.Math.Min(groundWave ?? double.PositiveInfinity, skywave ?? double.PositiveInfinity);
                bool bySky = skywave is { } skyLoss && skyLoss < (groundWave ?? double.PositiveInfinity);
                // Radio 0.186.0 (RU20): what comes by the sky fades, and seldom on two antennas at once.
                if (bySky && (a.DiversityDb > 0f || b.DiversityDb > 0f))
                {
                    sideA = sideA with { NeedShiftDb = sideA.NeedShiftDb - a.DiversityOn(band, mode) };
                    sideB = sideB with { NeedShiftDb = sideB.NeedShiftDb - b.DiversityOn(band, mode) };
                    NoteDiversity(a, band, mode);
                    NoteDiversity(b, band, mode);
                }
                if (bySky && Seen.Wants("radio.hf-skywave", a.Thing, band.defName))
                    Seen.Note("radio.hf-skywave", a.Thing, band.label + ", " + km.ToString("0") + " km by the sky, loss " + pathLoss.ToString("0") + " dB",
                        band.defName);
                obstruction = 0;
                floorA = HfService.FloorWithAtmosphereDbm(floorAtA, band, ta, mode.bandwidthHz, a.NoiseToInputDb(band, sideA));
                floorB = HfService.FloorWithAtmosphereDbm(floorAtB, band, tb, mode.bandwidthHz, b.NoiseToInputDb(band, sideB));
            }
            else
            {
                WorldLosses(distanceMetres, band, heightA, heightB, terrainFigure, rules, out pathLoss, out obstruction);
                // Radio 0.187.0 (RU13): or round by the air, where that loses less.
                if (band.scatter && tileA is { } scatterA && tileB is { } scatterB && ScatterPaths.Between(scatterA, scatterB, band, distanceMetres, heightA, heightB,
                        (siteAMetres + siteBMetres) / 2.0, sideA.AntennaGainDbi, sideB.AntennaGainDbi, rules) is { } round && round.LossDb < pathLoss + obstruction)
                {
                    scattered = round;
                    (pathLoss, obstruction) = (round.LossDb, 0.0);
                }
                // Radio 0.151.0 (DL25): rain over either end weakens a dish's beam, the higher the band the more.
                if (band.Microwave && tileA is { } wetA && tileB is { } wetB) obstruction += BackboneWeather.FadeDb(band, wetA, wetB, distanceMetres, rules);
            }
            // Radio 0.75.0 (EW3): the jamming at each end, its map's jammers and any overhead, through its own antenna and cable.
            if (bearingAB is { } ab && a.Directional) sideA = sideA with { AntennaGainDbi = a.GainToward(band, ab) };
            if (bearingBA is { } ba && b.Directional) sideB = sideB with { AntennaGainDbi = b.GainToward(band, ba) };
            if (bearingAB != null && (a.Beam ?? b.Beam) is { } beam && Seen.Wants("radio.yagi-gain", beam.parent))
                Seen.Note("radio.yagi-gain", beam.parent, band.label, null, new[] { new System.Collections.Generic.KeyValuePair<string, double>("gainDbi",
                    a.Beam != null ? sideA.AntennaGainDbi : sideB.AntennaGainDbi) });
            // Jamming comes along the ground, so it is heard by an antenna's gain there, before its gain toward the sky is taken.
            // Radio 0.248.0 (JAM8): on whichever end's nets sit somewhere known.
            var worldPlace = a.Place.Known ? a.Place : b.Place;
            var jamAtA = WorldEndJammingDbm(a, tileA, band, mode.bandwidthHz, sideA, worldPlace);
            var jamAtB = WorldEndJammingDbm(b, tileB, band, mode.bandwidthHz, sideB, worldPlace);
            // Radio 0.155.0 (SG1): between the ground and orbit, antennas hear by height, round waves or straight, and the quiet sky.
            double figureA = a.NoiseFigureOn(band), figureB = b.NoiseFigureOn(band);
            if (space)
            {
                SkyHop hop = sky ?? SkyHop.None;
                (sideA, figureA) = SkyAntennas.Toward(a, band, sideA, hop.ElevationARadians, rules);
                (sideB, figureB) = SkyAntennas.Toward(b, band, sideB, hop.ElevationBRadians, rules);
                // Radio 0.158.0: the colony's noise again by the side as it now is, for a preamplifier at the antenna makes up the cable's loss of it too.
                heardA = Heard(a, localAtA, band, sideA);
                heardB = Heard(b, localAtB, band, sideB);
                floorA = NoiseFloor.TotalDbm(mode.bandwidthHz, figureA, heardA);
                floorB = NoiseFloor.TotalDbm(mode.bandwidthHz, figureB, heardB);
                obstruction = SkyAntennas.PolarisationDb(a, b, band, hop);
            }
            var forward = new LinkDirection(Inputs(sideA, sideB, pathLoss, obstruction, NoiseFloor.WithJammingDbm(floorB, jamAtB), mode));
            var reverse = new LinkDirection(Inputs(sideB, sideA, pathLoss, obstruction, NoiseFloor.WithJammingDbm(floorA, jamAtA), mode));
            var budget = new LinkBudget(forward, reverse, rules.MarginBands);
            // Radio 0.545.0: where the second end only listens, the best band is the one it hears the first best on.
            if (best == null || (oneWay ? budget.Forward.MarginDb > best.Budget.Forward.MarginDb : budget.MarginDb > best.MarginDb))
                best = new LinkEvaluation(a, b, band, mode, budget, metres, heardA, heardB, jamAtA, jamAtB)
                {
                    NoiseFigureADb = figureA, NoiseFigureBDb = figureB, Scatter = scattered,
                    OverheadLossDb = sky is { } up ? System.Math.Max(SkyAntennas.OverheadLossDb(a, band, up.ElevationARadians), SkyAntennas.OverheadLossDb(b, band, up.ElevationBRadians)) : 0.0,
                };
        }
        if (best != null && !double.IsNegativeInfinity(best.LocalNoiseAtADbm) && Seen.Wants("radio.colony-noise-world", a.Thing, best.Band.path == BandPath.Hf ? "hf" : "vhf"))
            Seen.Note("radio.colony-noise-world", a.Thing, best.Band.label + ", colony noise " + best.LocalNoiseAtADbm.ToString("0") + " dBm heard",
                best.Band.path == BandPath.Hf ? "hf" : "vhf");
        if (best != null)
        {
            a.LinkBeam?.NoteUse(best.Band, bearingAB, a.GainOn(best.Band));
            b.LinkBeam?.NoteUse(best.Band, bearingBA, b.GainOn(best.Band));
            NoteProcessor(a, best);
            NoteProcessor(b, best);
            NoteArray(a, best);
            NoteArray(b, best);
            if (Seen.On)
            {
                NoteWhip(a, best.Band);
                NoteWhip(b, best.Band);
            }
        }
        if (best != null && localAtA is { } nearNoise) NoteCures(a, nearNoise, best.Band);
        if (best != null && localAtB is { } farNoise) NoteCures(b, farNoise, best.Band);
        if (best != null && (!double.IsNegativeInfinity(best.JammingAtADbm) || !double.IsNegativeInfinity(best.JammingAtBDbm)))
        {
            var variant = !double.IsNegativeInfinity(best.JammingAtADbm) ? "near end" : "far end";
            if (Seen.Wants("radio.jamming-world", a.Thing, variant))
                Seen.Note("radio.jamming-world", a.Thing, best.Band.label + ", margin " + best.MarginDb.ToString("0.0") + " dB", variant);
        }
        if (best != null && best.Band.path == BandPath.Hf && best.InTouch && Seen.Wants("radio.hf-ground-wave", a.Thing, best.Band.defName))
            Seen.Note("radio.hf-ground-wave", a.Thing, best.Band.label + ", " + (best.DistanceMetres / 1000.0).ToString("0") + " km, margin "
                + best.MarginDb.ToString("0.0") + " dB", best.Band.defName);
        return best;
    }

    /// <summary>
    /// The colony's machine noise at an end's antenna, when the end stands on a map (a station, a parked vehicle; Radio 0.117.0): null for an
    /// end away from any map (a caravan, a settlement, a satellite), which keeps its quiet floor. One sum over the map's merged sources.
    /// </summary>
    static LocalNoise? ColonyNoiseAt(RadioEndpoint end)
    {
        if (end.Thing is not { Spawned: true, Map: { } map }) return null;
        return RadioNet.For(map).LocalNoiseAt(end.Cell);
    }

    /// <summary>That noise as it reaches the end's receiver on a band, in dBm, or −∞ away from any map.</summary>
    static double Heard(RadioEndpoint end, LocalNoise? atAntenna, BandDef band, in EndSide side) =>
        atAntenna is { } local ? end.HeardNoiseDbm(local, band, side) : double.NegativeInfinity;

    /// <summary>
    /// What distance and the ground cost a link between two tiles on one band, in dB: the sums every contact between tiles and the
    /// world map's picture share, so the picture cannot disagree with a contact (Radio 0.42.0). The path loss is the greater of free space
    /// and plane earth (Radio 0.22.0, the owner's card: plane-earth fading). What stands in the way is everything past the horizon of the
    /// two aerials, and inside it what the high ground's edge costs on this band (Radio 0.41.0). Heights are aerial and site together.
    /// </summary>
    public static void WorldLosses(double distanceMetres, BandDef band, double heightAMetres, double heightBMetres, double terrainFigure,
        RadioRulesDef rules, out double pathLossDb, out double obstructionDb)
    {
        pathLossDb = System.Math.Max(PathLossDb(distanceMetres, band), Propagation.PlaneEarthPathLossDb(distanceMetres, heightAMetres, heightBMetres));
        obstructionDb = distanceMetres > Propagation.RadioHorizonMetres(heightAMetres, heightBMetres)
            ? rules.overHorizonLossDb
            : TerrainRule.LossDb(terrainFigure, band.centreMHz);
    }

    /// <summary>
    /// A link between two ends on two world tiles, the way every contact between tiles is decided (Radio 0.41.0): the distance between the
    /// tiles at the rules' metres a tile, each aerial lifted by its site, and the high ground on the way between them
    /// (<see cref="WorldTerrain"/>). <paramref name="blocking"/> says what stood in the way, for the caller's line to the player.
    /// </summary>
    public static LinkEvaluation? EvaluateWorld(RadioEndpoint a, RimWorld.Planet.PlanetTile tileA, double siteAMetres, RadioEndpoint b,
        RimWorld.Planet.PlanetTile tileB, double siteBMetres, RadioRulesDef rules, out WorldTerrain.Blocking blocking, ModeDef? mode = null)
        => EvaluateTiles(a, tileA, siteAMetres, b, tileB, siteBMetres, rules, out blocking, mode, namesHills: true);

    /// <summary>
    /// The same, for a caller with no line to say what stood in the way (<paramref name="namesHills"/> false; Radio 0.137.0): past the horizon
    /// the ground between the tiles changes nothing (<see cref="WorldLosses"/>), so it is not walked. A search over many far places needs it.
    /// </summary>
    static LinkEvaluation? EvaluateTiles(RadioEndpoint a, RimWorld.Planet.PlanetTile tileA, double siteAMetres, RadioEndpoint b,
        RimWorld.Planet.PlanetTile tileB, double siteBMetres, RadioRulesDef rules, out WorldTerrain.Blocking blocking, ModeDef? mode, bool namesHills)
    {
        blocking = WorldTerrain.Blocking.None;
        // Radio 0.100.0 (docs/development/radio-orbit-and-satellites.md): between the ground and orbit, the straight line through free
        // space while the one in orbit stands high enough; across any other pair of layers, no link (Radio 0.97.1).
        if (!WorldPlaces.SameLayer(tileA, tileB))
        {
            if (SpacePath.SlantMetres(tileA, tileB, rules, out double elevation) is not { } slant) return null;
            bool aUp = SpacePath.InSpace(tileA);
            // Radio 0.261.0 (OH6): a home that circles moves across the sky, so a station that does not follow its Doppler shift loses some, as with a satellite.
            bool circles = OrbitalHomes.DirectionOf(aUp ? tileA : tileB) != null;
            double untracked = circles && !(aUp ? b : a).TracksDoppler ? elevation : double.NaN;
            LinkEvaluation? up = EvaluateWorld(a, b, slant, rules, siteAMetres, siteBMetres, mode, double.NegativeInfinity, tileA, tileB, space: true,
                untrackedDopplerElevationRadians: untracked, sky: new SkyHop(aUp ? double.NaN : elevation, aUp ? elevation : double.NaN, false, false));
            // Test row 2014: a contact with a circling home, during its pass.
            if (up != null && circles && Seen.Wants("radio.home-pass", a.Thing))
                Seen.Note("radio.home-pass", a.Thing, up.Band.label + ", elevation " + (elevation * 180.0 / System.Math.PI).ToString("0") + " degrees", null,
                    new[] { new KeyValuePair<string, double>("elevation", elevation * 180.0 / System.Math.PI) });
            if (up != null && Seen.Wants("radio.space-path", a.Thing, up.Band.path == BandPath.Hf ? "hf" : "vhf-up"))
                Seen.Note("radio.space-path", a.Thing, up.Band.label + ", " + (slant / 1000.0).ToString("0") + " km slant, margin "
                    + up.MarginDb.ToString("0.0") + " dB", up.Band.path == BandPath.Hf ? "hf" : "vhf-up");
            return up;
        }
        double metres = WorldPlaces.TilesApart(tileA, tileB) * rules.metresPerWorldTile;
        double heightA = a.AntennaHeightMetres + siteAMetres, heightB = b.AntennaHeightMetres + siteBMetres;
        if (namesHills || metres <= Propagation.RadioHorizonMetres(heightA, heightB))
            blocking = WorldTerrain.Between(tileA, tileB, heightA, heightB, metres, rules);
        return EvaluateWorld(a, b, metres, rules, siteAMetres, siteBMetres, mode, blocking.Figure, tileA, tileB);
    }

    /// <summary>
    /// A call on guard between two ends on one layer (Radio 0.478.0; docs/development/radar-and-air-defence.md, RD35): the same sum as every contact between tiles, held to the
    /// bands with a guard frequency (<see cref="BandDef.guardMHz"/>), in the second end's mode (the aircraft's set's). Null across layers or with no such band in common.
    /// </summary>
    public static LinkEvaluation? EvaluateGuard(RelayNode a, RelayNode b, RadioRulesDef rules)
    {
        if (!WorldPlaces.SameLayer(a.Tile, b.Tile)) return null;
        double figure = GroundBetween(a, b, rules, out double metres);
        return EvaluateWorld(a.End, b.End, metres, rules, a.SiteMetres, b.SiteMetres, b.End.Mode, figure, a.Tile, b.Tile, guardOnly: true);
    }

    /// <summary>
    /// How well <paramref name="to"/>, which only listens, hears <paramref name="from"/> on one layer (Radio 0.545.0; docs/development/rtg-carried.md, RC20): the
    /// same sum as every contact between tiles, in the listener's mode, on the band it hears best. Only <see cref="LinkBudget.Forward"/> means anything, as
    /// nobody there sends. Null across layers or with no band in common.
    /// </summary>
    public static LinkEvaluation? EvaluateOneWay(RelayNode from, RelayNode to, RadioRulesDef rules)
    {
        if (!WorldPlaces.SameLayer(from.Tile, to.Tile)) return null;
        double figure = GroundBetween(from, to, rules, out double metres);
        return EvaluateWorld(from.End, to.End, metres, rules, from.SiteMetres, to.SiteMetres, to.End.Mode, figure, from.Tile, to.Tile, oneWay: true);
    }

    /// <summary>
    /// The same on the one band a message went on (Radio 0.609.0; docs/development/signals-intelligence-files.md, SI8): what an ear of the colony's hears of others' talk, whatever other bands the two
    /// share. <paramref name="leastMetres"/> stands in for the distance between two ends on one tile.
    /// </summary>
    public static LinkEvaluation? EvaluateOnBand(RelayNode from, RelayNode to, BandDef band, RadioRulesDef rules, double leastMetres)
    {
        if (!to.End.Bands.Contains(band) || !WorldPlaces.SameLayer(from.Tile, to.Tile)) return null;
        double figure = GroundBetween(from, to, rules, out double metres);
        return EvaluateWorld(from.End, to.End, System.Math.Max(leastMetres, metres), rules, from.SiteMetres, to.SiteMetres, to.End.Mode, figure, from.Tile, to.Tile, oneWay: true, only: band);
    }

    /// <summary>How far two places on one layer lie apart, in metres, and how much the high ground between them stands in the way; past the horizon it is not walked.</summary>
    static double GroundBetween(RelayNode a, RelayNode b, RadioRulesDef rules, out double metres)
    {
        metres = WorldPlaces.TilesApart(a.Tile, b.Tile) * rules.metresPerWorldTile;
        double heightA = a.End.AntennaHeightMetres + a.SiteMetres, heightB = b.End.AntennaHeightMetres + b.SiteMetres;
        return (metres <= Propagation.RadioHorizonMetres(heightA, heightB)
            ? WorldTerrain.Between(a.Tile, b.Tile, heightA, heightB, metres, rules) : WorldTerrain.Blocking.None).Figure;
    }

    /// <summary>
    /// A link between two ends on two tiles of one layer, weighing only their HF bands (Radio 0.112.0, the beacon chain): HF's loss is the
    /// sky and the ground wave, which read no high ground, so the walk over the ground between the tiles that <see cref="EvaluateWorld(
    /// RadioEndpoint, RimWorld.Planet.PlanetTile, double, RadioEndpoint, RimWorld.Planet.PlanetTile, double, RadioRulesDef, out
    /// WorldTerrain.Blocking, ModeDef)"/> takes is left out. Null across layers or with no HF band in common.
    /// </summary>
    public static LinkEvaluation? EvaluateHfWorld(RadioEndpoint a, RimWorld.Planet.PlanetTile tileA, double siteAMetres, RadioEndpoint b,
        RimWorld.Planet.PlanetTile tileB, double siteBMetres, RadioRulesDef rules, ModeDef? mode = null)
    {
        if (!WorldPlaces.SameLayer(tileA, tileB)) return null;
        bool shared = false;
        foreach (var band in a.Bands) if (band.path == BandPath.Hf && b.Bands.Contains(band)) { shared = true; break; }
        if (!shared) return null;
        double metres = WorldPlaces.TilesApart(tileA, tileB) * rules.metresPerWorldTile;
        return EvaluateWorld(a, b, metres, rules, siteAMetres, siteBMetres, mode, double.NegativeInfinity, tileA, tileB, hfOnly: true);
    }

    /// <summary>The same between two relay nodes, each with its tile and its site.</summary>
    /// <summary>
    /// A bounce off an object in orbit between two ends on the ground (Radio 0.132.0; docs/development/radio-eme-sstv-propaganda.md, EM1): free
    /// of the ground and the horizon, as a path through space is, with the bistatic loss over the two slant ranges and the object's radar size
    /// in place of free space. HF only from the ionosphere's limit up, as for any path to orbit.
    /// </summary>
    public static LinkEvaluation? EvaluateBounce(RelayNode a, RelayNode b, double rangeAMetres, double rangeBMetres, double squareMetres, RadioRulesDef rules,
        ModeDef? mode, double elevationARadians, double elevationBRadians) =>
        EvaluateWorld(a.End, b.End, rangeAMetres, rules, a.SiteMetres, b.SiteMetres, mode, double.NegativeInfinity, a.Tile, b.Tile, space: true,
            bounceSquareMetres: squareMetres, bounceRangeBMetres: rangeBMetres, sky: new SkyHop(elevationARadians, elevationBRadians, false, false));

    public static LinkEvaluation? EvaluateWorld(RelayNode a, RelayNode b, RadioRulesDef rules, ModeDef? mode = null)
    {
        // Radio 0.101.0: a hop to or between satellites is measured from their exact places, through free space.
        if (!SpacePath.HasSpaceNode(a, b)) return EvaluateTiles(a.End, a.Tile, a.SiteMetres, b.End, b.Tile, b.SiteMetres, rules, out _, mode, namesHills: false);
        if (SpacePath.NodeMetres(a, b, rules, out double elevation) is not { } metres) return null;
        // Radio 0.181.0: a far ground station talks to it by its own radio and antenna.
        (a, b) = (GroundStations.Facing(a, b), GroundStations.Facing(b, a));
        // Radio 0.105.0: a ground station that does not follow the satellite's Doppler shift loses some of the signal near the horizon.
        bool aSatellite = a.Owner is ISpaceNode, bSatellite = b.Owner is ISpaceNode;
        RadioEndpoint ground = aSatellite ? b.End : a.End;
        // One that stays put (a geostationary one) has no shift.
        bool passes = !double.IsNaN(elevation) && (aSatellite ? a.Owner : b.Owner) is ISpaceNode { Moves: true };
        double untracked = !passes || ground.TracksDoppler ? double.NaN : elevation;
        LinkEvaluation? link = EvaluateWorld(a.End, b.End, metres, rules, a.SiteMetres, b.SiteMetres, mode, double.NegativeInfinity, a.Tile, b.Tile, space: true,
            untrackedDopplerElevationRadians: untracked, sky: new SkyHop(aSatellite ? double.NaN : elevation, aSatellite ? elevation : double.NaN, aSatellite, bSatellite));
        if (link != null && ground.LooksUp && !double.IsNaN(elevation) && link.InTouch && Seen.Wants("radio.sky-antenna", ground.Thing, ground.SkyShape.ToString()))
            Seen.Note("radio.sky-antenna", ground.Thing, a.Label + " to " + b.Label, ground.SkyShape.ToString(), new[]
            {
                new KeyValuePair<string, double>("marginDb", link.MarginDb), new KeyValuePair<string, double>("elevation", elevation * 180.0 / System.Math.PI),
                new KeyValuePair<string, double>("preampDb", ground.AntennaPreampDb),
            });
        if (link is { OverheadLossDb: >= 3 } && Seen.Wants("radio.upright-overhead", ground.Thing))
            Seen.Note("radio.upright-overhead", ground.Thing, a.Label + " to " + b.Label, null, new[] { new KeyValuePair<string, double>("lossDb", link.OverheadLossDb) });
        if (link != null && passes)
        {
            string how = ground.TracksDoppler ? "tracked" : "untracked";
            if (Seen.Wants("radio.satellite-doppler", ground.Thing, how))
                Seen.Note("radio.satellite-doppler", ground.Thing, a.Label + " to " + b.Label + ", elevation " + (elevation * 180.0 / System.Math.PI).ToString("0") + " degrees", how);
        }
        string kind = a.Owner is ISpaceNode && b.Owner is ISpaceNode ? "crosslink" : "up";
        if (link is { InTouch: true } && Seen.Wants("radio.satellite-hop", a.End.Thing, kind))
            Seen.Note("radio.satellite-hop", a.End.Thing, a.Label + " to " + b.Label + ", " + (metres / 1000.0).ToString("0") + " km, margin "
                + link.MarginDb.ToString("0.0") + " dB", kind);
        return link;
    }

    /// <summary>
    /// A station or a town's set and a satellite as if it stood straight overhead, its carrier not shifted (Radio 0.144.0;
    /// docs/development/radio-data-links.md, DL10): what a pass is summed from, as everything else about a moment of it is distance and shift.
    /// Nothing is noted or booked. <paramref name="ground"/> is the first end.
    /// </summary>
    public static LinkEvaluation? EvaluateOverhead(RelayNode ground, RadioEndpoint satellite, double heightMetres, RadioRulesDef rules) =>
        EvaluateWorld(ground.End, satellite, heightMetres, rules, ground.SiteMetres, 0, null, double.NegativeInfinity, null, null, space: true,
            sky: new SkyHop(System.Math.PI / 2.0, double.NaN, false, true));

    /// <summary>
    /// A station on a home in orbit and a satellite this far apart (Radio 0.258.0; docs/development/radio-from-orbit.md, OH3): free space with
    /// both ends in orbit, so no ground end, no ionosphere below the rules' fixed limit and no antenna pattern by height [simplification].
    /// </summary>
    public static LinkEvaluation? EvaluateCrosslink(RelayNode station, RadioEndpoint satellite, double metres, RadioRulesDef rules) =>
        EvaluateWorld(station.End, satellite, metres, rules, 0, 0, null, double.NegativeInfinity, null, null, space: true,
            sky: new SkyHop(double.NaN, double.NaN, false, true));

    private static readonly List<Phobos.Framework.Emitters.Emitter> overheadScratch = new();

    /// <summary>
    /// Jamming at one end of a link between tiles, at its receiver's input on one band, in dBm, or −∞ (Radio 0.75.0; docs/development/
    /// electronic-warfare.md, EW3). An end on a map hears its map's jammers as a call on the map would (the net's last noise snapshot, which
    /// already holds nothing while the setting is off); any end hears a jammer flying over its tile, at the jammer's height above it. Cheap
    /// when nothing jams: the snapshot says so at once, and the jammers overhead are an empty list read at most every few seconds.
    /// </summary>
    internal static double WorldEndJammingDbm(RadioEndpoint end, RimWorld.Planet.PlanetTile? tile, BandDef band, double bandwidthHz, in EndSide side,
        in BandPlace place = default)
    {
        if (!RadioMod.Settings.jammingReachesRadios || band.Microwave) return double.NegativeInfinity;
        double milliwatts = 0;
        var map = end.Thing.MapHeld;
        if (map != null && RadioJamming.Any && RadioNet.For(map) is { } net && net.Noise.JammerCount > 0)
            milliwatts += Decibels.ToMilliwatts(net.Noise.JammingDbm(end.Cell, RadioMod.Settings.metresPerCell, bandwidthHz, band, place));
        var at = tile ?? map?.Tile;
        if (at is { } overTile)
        {
            overheadScratch.Clear();
            RadioJamming.Overhead(overTile, overheadScratch);
            foreach (var jammer in overheadScratch)
            {
                IReadOnlyList<BandDef>? covered = RadioJamming.BandsIn(jammer.mhz);
                if (covered != null && !covered.Contains(band)) continue;
                // Radio 0.248.0: whole bands and slices together, as the map's snapshot spreads them (no jammer overhead has slices yet).
                var span = NoiseService.SpanOfRanges(jammer.mhz);
                if (span <= 0) continue;
                milliwatts += Decibels.ToMilliwatts(Jamming.AtAntennaDbm(Decibels.FromWatts(jammer.watts), span, bandwidthHz,
                    System.Math.Max(1.0, jammer.heightMetres), band.centreMHz));
            }
            overheadScratch.Clear();
        }
        return milliwatts <= 0 ? double.NegativeInfinity : JammingAtInputDbm(Decibels.MilliwattsToDbm(milliwatts), side);
    }

    /// <summary>
    /// Jamming at a receiver's input from what reaches its antenna (Radio 0.45.0, EW1): through its antenna's gain, less its cable and
    /// anything only in its receive path (amplifiers switched out of the line). The coverage picture uses the same, so it cannot disagree.
    /// </summary>
    public static double JammingAtInputDbm(double atAntennaDbm, in EndSide receiver) =>
        Jamming.AtInputDbm(atAntennaDbm, receiver.AntennaGainDbi - receiver.JamRejectDb, receiver.FeedLossDb + receiver.ReceiveOnlyLossDb);

    /// <summary>Distance on a band: free space, the only path model on one map.</summary>
    public static double PathLossDb(double distanceMetres, BandDef band) =>
        Propagation.FreeSpacePathLossDb(distanceMetres, band.centreMHz);

    /// <summary>
    /// One direction's inputs, from the transmitting side and the receiving side. Every contact and every coverage cell builds its
    /// inputs here, so the overlay and the link sheet cannot drift apart (Radio 0.2.0).
    /// </summary>
    public static LinkInputs Inputs(in EndSide tx, in EndSide rx, double pathLossDb, double obstructionDb, double noiseFloorAtRxDbm,
        ModeDef mode) =>
        new(
            TransmitPowerDbm: tx.TransmitPowerDbm,
            TransmitAntennaGainDbi: tx.AntennaGainDbi,
            TransmitFeedLossDb: tx.FeedLossDb,
            PathLossDb: pathLossDb,
            ObstructionLossDb: obstructionDb,
            ReceiveAntennaGainDbi: rx.AntennaGainDbi,
            ReceiveFeedLossDb: rx.FeedLossDb + rx.ReceiveOnlyLossDb,
            NoiseFloorDbm: noiseFloorAtRxDbm,
            // Radio 0.89.0: what the receiving end needs more or less in this mode (its operator's ear, its digital clock).
            RequiredSnrDb: mode.requiredSnrDb + rx.NeedShiftDb);
}

/// <summary>
/// What one end brings to a link on one band: its power, its antenna's gain, its cable's loss both ways, and what costs it only on
/// receive (the amplifiers in its run, switched out of the line; Radio 0.5.0).
/// </summary>
/// <para>Radio 0.89.0: <paramref name="NeedShiftDb"/> is what this end needs more (or less, below 0) when it receives in a mode: its operator's
/// ear for Morse and SSB voice, its clock for digital (<see cref="RadioDigital.NeedShiftDb"/>). Set only on links between tiles.</para>
/// <para>Radio 0.194.0: <paramref name="JamRejectDb"/> is how much less jamming comes in than its gain would bring: an adaptive array's.</para>
public readonly record struct EndSide(double TransmitPowerDbm, double AntennaGainDbi, double FeedLossDb, double ReceiveOnlyLossDb = 0,
    double NeedShiftDb = 0, double JamRejectDb = 0);
