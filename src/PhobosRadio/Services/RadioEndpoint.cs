using System;
using System.Collections.Generic;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// One end of a link, as the budget sees it: where the antenna is, what it is, what feeds it, and what
/// the radio behind it can do. Built by <see cref="RadioNet"/> from comps, the feedline and the map.
/// </summary>
public sealed class RadioEndpoint
{
    private static readonly List<FeedSegment> NoFeedline = new();

    public Thing Thing { get; }
    /// <summary>The antenna building on its coax it is heard through, or null for its own built-in antenna (fault-read 16 Dec 2026, F2: the radio net
    /// keeps its links by it).</summary>
    public Thing? Antenna { get; init; }
    /// <summary>The radio behind it (Radio 0.142.0: its modems): the vehicle's own, or one of its sets'.</summary>
    public CompRadio Radio { get; }
    public IntVec3 Cell { get; }
    public float AntennaHeightMetres { get; }
    public float AntennaGainDbi { get; }
    public IReadOnlyList<FeedSegment> Feedline { get; }
    /// <summary>What the station sends into its cable, after any amplifier in its run (Radio 0.5.0).</summary>
    public float TransmitPowerWatts { get; init; }
    /// <summary>What the amplifiers in its run cost on receive, switched out of the line, in dB (Radio 0.5.0).</summary>
    public float ReceiveThroughAmplifiersDb { get; }
    public float NoiseFigureDb { get; }
    public IReadOnlyList<BandDef> Bands { get; }
    public ModeDef Mode { get; }
    /// <summary>The kind of channel its radio asks for (Radio 0.138.1: the radio's own, as a vehicle may carry several).</summary>
    public ChannelKindDef Kind { get; }
    /// <summary>What the sheet calls the antenna: the built-in whip, or a named antenna building.</summary>
    public string AntennaLabel { get; }
    /// <summary>Whether its antenna lies flat, as a dipole does (Radio 0.62.0): HF's ground wave on such a link is horizontally polarised,
    /// and dies within a few kilometres. Whips and masts stand upright.</summary>
    public bool Horizontal { get; init; }
    /// <summary>
    /// Its antenna's gain on bands where it differs from <see cref="AntennaGainDbi"/> (Radio 0.88.0): a multi-band antenna's own figures, and
    /// the bands a fan dipole's wires add, each a little below the dipole's own. Null when every band has the one gain.
    /// </summary>
    public IReadOnlyDictionary<BandDef, float>? GainByBand { get; init; }
    /// <summary>
    /// What the antenna's match adds to its cable's loss on a band, in dB (Radio 0.97.0; <see cref="Physics.TunerRule"/>): a mismatched line,
    /// a mismatch beyond the set's tuner, or a tuner at the antenna. Null when every band is matched.
    /// </summary>
    public IReadOnlyDictionary<BandDef, float>? MatchLossByBand { get; init; }
    /// <summary>How much louder the colony's noise is to its antenna, in dB (Radio 0.97.0: the vertical).</summary>
    public float AntennaNoiseExtraDb { get; init; }

    /// <summary>What wires laid on the ground under a flat antenna add straight up, in dB (Radio 0.167.0).</summary>
    public float OverheadDb { get; init; }

    /// <summary>A beam's width between half-power points in degrees, and how much less it hears behind, in dB (Radio 0.167.0: a longer boom changes both).</summary>
    public float BeamWidthDegrees { get; init; }
    public float FrontToBackDb { get; init; }

    /// <summary>Its antenna's gain on a band along the ground, in dBi: its own, or an adaptive array's beam where that is more (Radio 0.194.0).</summary>
    public float GainOn(BandDef band) => ArrayOn(band) ? Math.Max(OwnGainOn(band), ArrayDbi + TunedDb) : OwnGainOn(band);

    /// <summary>The same without any array: what it has toward the sky, and toward a jammer.</summary>
    float OwnGainOn(BandDef band) => (GainByBand != null && GainByBand.TryGetValue(band, out var gain) ? gain : AntennaGainDbi) + TunedDb;

    /// <summary>
    /// An adaptive array round its antenna (Radio 0.194.0, RU3): what it gains toward whoever it listens to or sends to, and how far down it turns the loudest noise; 0
    /// for none. It beams along the ground; toward the sky the antenna is as it was [simplification].
    /// </summary>
    public float ArrayDbi { get; init; }
    public float ArrayNullDb { get; init; }

    /// <summary>Whether the array works a band: the antenna's own from VHF up, not those an aviation or a marine antenna beside it brings.</summary>
    public bool ArrayOn(BandDef band) => ArrayDbi > 0f && band.path != BandPath.Hf && band.upgradeFigure.NullOrEmpty();

    /// <summary>How much less jamming comes in than its gain would bring, in dB: the array beams at the caller, never at the jammer, and turns its null on it.</summary>
    double JamRejectDb(BandDef band) => ArrayOn(band) ? GainOn(band) - OwnGainOn(band) + ArrayNullDb : 0.0;

    /// <summary>Radio 0.130.0 (RE10): what a station's last tune-up adds at its antennas, in dB, while it lasts; 0 otherwise.</summary>
    public float TunedDb { get; internal set; }

    /// <summary>Radio 0.248.0 (JAM8): where this station's nets sit in their bands; unknown for a hand-held, which is on its station's.</summary>
    public Physics.BandPlace Place { get; internal set; }

    /// <summary>A beam antenna's rotator (Radio 0.109.0, the Yagi): the antenna's comp, or null for an antenna that hears every way alike.</summary>
    public CompYagi? Beam { get; init; }

    /// <summary>
    /// Whether its beam is counted as turned to whoever it is weighed against (Radio 0.137.0; docs/development/radio-hf-planet.md): for a call
    /// the colony makes or answers, as the operator turns the beam for it. A contact nobody turns a beam for hears it where it points.
    /// </summary>
    public bool Steered { get; internal set; }

    /// <summary>
    /// Its antenna's gain on a band toward a bearing (degrees clockwise from north), in dBi (Radio 0.109.0): a beam's pattern off where it points
    /// (<see cref="Physics.BeamRule.GainDbi"/>), with its forward gain the antenna's own; every other antenna's gain alike every way.
    /// </summary>
    public float GainToward(BandDef band, double bearing) => Beam == null || Steered ? LinkBeam?.GainToward(band, bearing, GainOn(band), TunedDb) ?? GainOn(band)
        : (float)Physics.BeamRule.GainDbi(GainOn(band), Beam.Bearing, bearing, BeamWidthDegrees, FrontToBackDb);

    /// <summary>A small beam beside its antenna, aimed at one place (Radio 0.187.0, RU2); null for none.</summary>
    public CompLinkBeam? LinkBeam { get; init; }

    /// <summary>Whether it hears some ways better than others along the ground.</summary>
    public bool Directional => Beam != null || LinkBeam != null;

    /// <summary>
    /// How its antenna hears what stands above it, on VHF and up (Radio 0.155.0; <see cref="SkyAntennas"/>): a radio worn or carried is tilted by whoever
    /// holds it, and anything else with an antenna of its own stands upright.
    /// </summary>
    public Physics.SkyShape SkyShape { get; internal set; }
    /// <summary>Its antenna's gain toward the sky, in dBi, where it has one of its own (a sky antenna, an aircraft's on its back); null for its gain as it is.</summary>
    public float? SkyGainDbi { get; internal set; }
    /// <summary>That gain on bands where it differs (Radio 0.172.0, a dish's); null for none.</summary>
    public IReadOnlyList<BandGain>? SkyGainByBand { get; init; }

    /// <summary>Its antenna's own gain toward the sky on a band, in dBi; null where it has none.</summary>
    float? SkyGainOn(BandDef band)
    {
        if (SkyGainDbi == null || SkyGainByBand == null) return SkyGainDbi;
        foreach (BandGain entry in SkyGainByBand) if (entry.band == band) return entry.gainDbi;
        return SkyGainDbi;
    }
    /// <summary>How much less a sky antenna hears at the horizon than overhead, in dB.</summary>
    public float SkyEdgeLossDb { get; internal set; }
    /// <summary>Whether its antenna sends and hears round waves, as satellites do, rather than straight ones.</summary>
    public bool Circular { get; internal set; }
    /// <summary>Whether its antenna looks up, and so hears the cold sky rather than the warm ground.</summary>
    public bool LooksUp { get; internal set; }
    /// <summary>The noise figure of a receiving amplifier at the antenna it points at the sky, in dB (Radio 0.169.0: the satellite dome); null for its radio's.</summary>
    public float? SkyNoiseFigureDb { get; private set; }

    /// <summary>The noise figure it hears the sky with, in dB, before any preamplifier fitted at a mast's antenna.</summary>
    public double NoiseFigureTowardSkyDb => SkyNoiseFigureDb ?? NoiseFigureDb;

    /// <summary>
    /// Points an antenna at the sky from this end (Radio 0.169.0, SG6 to SG8: a manpack's at rest, a hand-pointed beam, a vehicle's dome). Links along the ground
    /// read nothing of it. Returns this end, so whoever builds it can say so at once; nothing given changes nothing.
    /// </summary>
    /// <summary>
    /// What this end brings to a link on the map, as one number (Radio 0.481.0; docs/development/performance-savings.md, N1): its cell and the
    /// figures of its gear that a link budget reads. The radio net keeps a link while both ends' fingerprints stay the same; a figure left out
    /// here is still caught within the net's most kept rounds, as every kept link is worked out again by then. Without <paramref name="withCell"/>
    /// (a radio that walks; fault-read 16 Dec 2026, F1) the cell is left out, and the net weighs how far it moved itself.
    /// </summary>
    public int Fingerprint(bool withCell = true)
    {
        var hash = new System.HashCode();
        hash.Add(Thing);
        if (withCell) hash.Add(Cell);
        hash.Add(TransmitPowerWatts);
        hash.Add(AntennaGainDbi);
        hash.Add(AntennaHeightMetres);
        hash.Add(ReceiveThroughAmplifiersDb);
        hash.Add(NoiseFigureDb);
        hash.Add(NoiseCuts);
        hash.Add(ChokeNoiseDb);
        hash.Add(Filtered);
        hash.Add(Mode);
        hash.Add(Kind);
        hash.Add(Bands.Count);
        // By index (fault-read 16 Dec 2026, F3): a foreach over the read-only list boxed its enumerator, once for every end of every link.
        for (int i = 0; i < Bands.Count; i++) hash.Add(Bands[i]);
        hash.Add(Feedline.Count);
        hash.Add(Horizontal);
        hash.Add(OverheadDb);
        hash.Add(AntennaPreampDb);
        hash.Add(AntennaNoiseExtraDb);
        hash.Add(ArrayDbi);
        hash.Add(TunedDb);
        hash.Add(Place);
        hash.Add(Steered);
        hash.Add(Beam?.Bearing ?? float.NaN);
        hash.Add(LinkBeam);
        return hash.ToHashCode();
    }

    public RadioEndpoint PointAtSky(SkyGear? gear)
    {
        if (gear is not { } antenna) return this;
        SkyGainDbi = antenna.GainDbi;
        Circular = antenna.Circular;
        SkyNoiseFigureDb = antenna.NoiseFigureDb;
        SkyShape = antenna.Shape;
        SkyEdgeLossDb = antenna.EdgeLossDb;
        LooksUp = true;
        return this;
    }
    /// <summary>The gain of a preamplifier at its antenna, in dB; 0 for none.</summary>
    public float AntennaPreampDb { get; init; }
    /// <summary>That preamplifier's own noise figure, in dB: the rules', or less in a cooler (Radio 0.194.0, RU11).</summary>
    public float PreampNoiseFigureDb { get; init; } = RadioRulesDef.Current.antennaPreampNoiseFigureDb;

    /// <summary>The noise figure of a preamplifier at this antenna, in dB, with what a cooler takes off it.</summary>
    internal static float PreampFigureOf(Thing antenna) =>
        Math.Max(0f, RadioRulesDef.Current.antennaPreampNoiseFigureDb - RadioUpgrades.Figure(antenna, RadioUpgrades.PreampCoolingDb, 0f));

    /// <summary>Its antenna's gain by height, on a band.</summary>
    public Physics.SkyPattern PatternOn(BandDef band) => band.path == BandPath.Hf
        ? new Physics.SkyPattern(Horizontal ? Physics.SkyShape.HfFlat : Physics.SkyShape.HfUpright, GainOn(band), 0, AntennaHeightMetres, band.centreMHz,
            BeamWidthDegrees, FrontToBackDb, OverheadDb)
        : new Physics.SkyPattern(SkyShape, SkyGainOn(band) is { } up ? up + TunedDb : OwnGainOn(band), SkyEdgeLossDb);

    /// <summary>
    /// What this end's gear spares it of the colony's noise (Radio 0.164.0): a noise blanker (Radio 0.86.0) cuts the clicks, a software radio
    /// (Radio 0.158.0) or a notch filter the whistles, and a noise canceller the loudest source alone. Nothing without any.
    /// </summary>
    public Physics.NoiseCuts NoiseCuts { get; }
    /// <summary>How much less of that noise its ferrite chokes let in along its coax on HF, in dB (Radio 0.164.0, RU17): 0 without them.</summary>
    public float ChokeNoiseDb { get; }
    /// <summary>What its speech processor adds to its single-sideband speech where it is heard, in dB (Radio 0.186.0, RU19).</summary>
    readonly float speechProcessorDb;
    /// <summary>What this end's own processor adds at the other end in a mode, in dB: speech on one sideband only, never Morse, FM or digital.</summary>
    public float SpeechHelpDb(ModeDef mode) => mode.byEar && !mode.keyed ? speechProcessorDb : 0f;

    /// <summary>The HF bands its station hears on two antennas at once, and what that is worth (Radio 0.186.0, RU20; <see cref="RadioDiversity"/>); null for none.</summary>
    internal IReadOnlyCollection<BandDef>? DiversityBands { get; set; }
    internal float DiversityDb { get; set; }
    /// <summary>How much less signal it needs by the sky on a band in a mode copied by ear, in dB: the two antennas seldom fade together.</summary>
    public float DiversityOn(BandDef band, ModeDef mode) => mode.byEar && DiversityBands != null && System.Linq.Enumerable.Contains(DiversityBands, band) ? DiversityDb : 0f;

    /// <summary>Whether what it sends is clean of harmonics (Radio 0.186.0, RU25): the amplifiers at work in its run are each filtered, or with none the station is.</summary>
    public bool Filtered { get; }

    /// <summary>Whether this end follows a satellite's Doppler shift (Radio 0.105.0, the satellite tracking upgrade).</summary>
    public bool TracksDoppler { get; init; }

    /// <summary>
    /// The colony's machine noise at this end's antenna as its receiver hears it on a band (Radio 0.117.0, rows MN4 and MN5): each kind by
    /// its slope, the antenna's extra pick-up added, what its own gear spares it taken off (<see cref="NoiseCuts"/>), and since Radio 0.158.0
    /// as it reaches the receiver, through the antenna and cable of this side of the link (<see cref="NoiseToInputDb"/>).
    /// </summary>
    public double HeardNoiseDbm(in Physics.LocalNoise noiseAtAntenna, BandDef band, in EndSide side) =>
        noiseAtAntenna.HeardDbm(NoiseService.Slopes, band.centreMHz, AntennaNoiseExtraDb + NoiseToInputDb(band, side) - ChokedDb(band)
            - (ArrayOn(band) ? ArrayNullDb : 0.0), NoiseCuts);

    /// <summary>
    /// What its ferrite chokes take off the colony's noise on a band, in dB (Radio 0.164.0, RU17): on HF, where the outside of a long coax picks noise up and
    /// brings it to the antenna's feed. Nothing for a set on its own whip, with no coax to choke.
    /// </summary>
    internal double ChokedDb(BandDef band) => band.path == BandPath.Hf && Feedline.Count > 0 ? ChokeNoiseDb : 0.0;

    /// <summary>
    /// What this end's antenna and cable do to noise from all round, in dB to add (Radio 0.158.0; <see cref="Physics.NoiseFloor.ToInputDb"/>): the
    /// colony's machines, and the atmosphere's on HF. The side says what its receive path costs, which a preamplifier at the antenna makes up.
    /// </summary>
    public double NoiseToInputDb(BandDef band, in EndSide side) => Physics.NoiseFloor.ToInputDb(GainOn(band), side.FeedLossDb + side.ReceiveOnlyLossDb);

    public RadioEndpoint(Thing thing, IntVec3 cell, CompRadio radio, IReadOnlyList<BandDef> bands, float antennaHeightMetres,
        float antennaGainDbi, IReadOnlyList<FeedSegment> feedline, string antennaLabel, IReadOnlyList<CompAmplifier>? amplifiers = null)
    {
        Thing = thing;
        Radio = radio;
        Cell = cell;
        AntennaHeightMetres = antennaHeightMetres;
        AntennaGainDbi = antennaGainDbi;
        Feedline = feedline;
        TransmitPowerWatts = ThroughAmplifiers(radio.Props.transmitPowerWatts, amplifiers, out var receiveLossDb);
        ReceiveThroughAmplifiersDb = receiveLossDb;
        // A station's receive preamplifier (Radio 0.4.0); a hand-held takes no upgrades and keeps its own.
        NoiseFigureDb = RadioUpgrades.NoiseFigureDb(radio.parent, radio.Props.noiseFigureDb);
        NoiseCuts = new Physics.NoiseCuts(RadioUpgrades.Figure(radio.parent, RadioUpgrades.NoiseBlankerDb, 0f),
            RadioUpgrades.Figure(radio.parent, RadioUpgrades.WhistleCutDb, radio.Props.whistleCutDb),
            RadioUpgrades.Figure(radio.parent, RadioUpgrades.NoiseCancellerDb, 0f));
        ChokeNoiseDb = RadioUpgrades.Figure(radio.parent, RadioUpgrades.ChokeNoiseDb, 0f);
        TracksDoppler = RadioUpgrades.Figure(radio.parent, RadioUpgrades.DopplerTracking, 0f) >= 1f;
        speechProcessorDb = RadioUpgrades.Figure(radio.parent, RadioUpgrades.SpeechProcessorDb, 0f);
        Filtered = FilteredThrough(radio, amplifiers);
        Bands = bands;
        Mode = radio.Mode;
        Kind = radio.Kind;
        AntennaLabel = antennaLabel;
        // A sky antenna that is set up by hand is added by whoever knows the radio is at rest (PointAtSky).
        bool ownSky = radio.Props.skyGainDbi != null && !radio.Props.skyAtRest;
        SkyGainDbi = ownSky ? radio.Props.skyGainDbi : null;
        Circular = ownSky;
        SkyShape = ownSky || radio.parent.def.IsApparel ? Physics.SkyShape.Even : Physics.SkyShape.Upright;
    }

    /// <summary>What this end brings to a link on a band.</summary>
    /// <para>With a preamplifier at the antenna (Radio 0.167.0 along the ground, RU1; toward the sky since 0.155.0) what arrives is not weakened by the cable:
    /// the receiver's figure is stated at the antenna instead (<see cref="NoiseFigureOn"/>). Sending is as it was.</para>
    public EndSide Side(BandDef band)
    {
        float feed = FeedLossDb(band) + MatchLossOn(band);
        return new EndSide(SendsOn(band) ? Physics.Decibels.FromWatts(TransmitPowerWatts) : SilentDbm, GainOn(band), feed,
            PreampOn(band) ? -feed : ReceiveThroughAmplifiersDb, JamRejectDb: JamRejectDb(band));
    }

    /// <summary>What a set that only hears sends, in dBm: so little that no sum hears it, and finite, so no sum turns it into a fault.</summary>
    public const double SilentDbm = -300;

    /// <summary>Whether it sends on a band (LR51): every band but one its upgrade only lets it hear (<see cref="BandDef.upgradeHearsOnly"/>),
    /// unless its own radio names that band.</summary>
    public bool SendsOn(BandDef band) => !band.upgradeHearsOnly || Radio.Props.bands.Contains(band);

    /// <summary>Whether a preamplifier at its antenna works on a band: from VHF up, as on HF the sky's own noise is far above any receiver's.</summary>
    public bool PreampOn(BandDef band) => AntennaPreampDb > 0 && band.path != BandPath.Hf;

    /// <summary>
    /// Its receiver's noise figure on a band, in dB (Radio 0.167.0): its own, or with a preamplifier at the antenna the whole chain's, by Friis's formula
    /// (<see cref="Physics.SkyAntennaRule.NoiseFigureDb"/>). The desk's own preamplifier adds nothing to one at the antenna, so the radio's figure as built is taken.
    /// </summary>
    public double NoiseFigureOn(BandDef band) => !PreampOn(band) ? NoiseFigureDb
        : Physics.SkyAntennaRule.NoiseFigureDb(Radio.Props.noiseFigureDb, FeedLossDb(band) + MatchLossOn(band) + ReceiveThroughAmplifiersDb,
            Physics.SkyAntennaRule.GroundKelvin, AntennaPreampDb, PreampNoiseFigureDb);

    /// <summary>What the antenna's match adds to the cable's loss on a band, in dB (Radio 0.97.0).</summary>
    public float MatchLossOn(BandDef band) => MatchLossByBand != null && MatchLossByBand.TryGetValue(band, out var loss) ? loss : 0f;

    /// <summary>The last thing to amplify makes the harmonics that count, so a filter on the station does nothing for an amplifier after it.</summary>
    static bool FilteredThrough(CompRadio radio, IReadOnlyList<CompAmplifier>? amplifiers)
    {
        bool amplified = false;
        if (amplifiers != null)
            foreach (CompAmplifier amplifier in amplifiers)
            {
                if (!amplifier.Powered) continue;
                amplified = true;
                if (RadioUpgrades.Figure(amplifier.parent, RadioUpgrades.HarmonicFilter, 0f) < 1f) return false;
            }
        return amplified || RadioUpgrades.Figure(radio.parent, RadioUpgrades.HarmonicFilter, 0f) >= 1f;
    }

    /// <summary>
    /// The power a station sends through the amplifiers in its cable run, read as they are now (powered or not), and what they cost on
    /// receive: each one's loss, as every amplifier is switched out of the line while the station listens.
    /// </summary>
    internal static float ThroughAmplifiers(float driveWatts, IReadOnlyList<CompAmplifier>? amplifiers, out float receiveLossDb)
    {
        receiveLossDb = 0f;
        if (amplifiers == null || amplifiers.Count == 0) return driveWatts;
        Span<(double, double, double, bool)> figures = stackalloc (double, double, double, bool)[amplifiers.Count];
        for (var i = 0; i < amplifiers.Count; i++)
        {
            var props = amplifiers[i].Props;
            figures[i] = (props.gainDb, amplifiers[i].RatedNow, props.lossDb, amplifiers[i].Powered);
            receiveLossDb += props.lossDb;
        }
        return (float)Physics.Amplifier.ThroughWatts(driveWatts, figures);
    }

    public float FeedLossDb(BandDef band)
    {
        // By index (Radio 0.579.1): the list is read through its interface, and a foreach made a new object on every call, several a band a link.
        var total = 0f;
        for (int i = 0; i < Feedline.Count; i++) total += Feedline[i].LossDb(band);
        return total;
    }

    public float FeedlineMetres
    {
        get
        {
            var total = 0f;
            for (int i = 0; i < Feedline.Count; i++) total += Feedline[i].Metres;
            return total;
        }
    }

    /// <summary>An endpoint using the radio's own built-in antenna at the radio's cell.</summary>
    public static RadioEndpoint BuiltIn(Thing thing, IntVec3 cell, CompRadio radio)
    {
        var bands = radio.BuiltInBands;
        return new(thing, cell, radio, bands, radio.Props.antennaHeightMetres, radio.Props.antennaGainDbi, NoFeedline,
            "PhobosRadio_AntennaBuiltIn".Translate())
        {
            GainByBand = BuiltInGains(radio, bands), Horizontal = radio.Props.antennaHorizontal,
        };
    }

    /// <summary>
    /// The same, its transmitter feeding the antenna through a loss (Radio 0.250.0: a relay mast's combiner, <see cref="RadioRulesDef.combinerLossDb"/>);
    /// what it hears is as before, as a combined site's receivers have their own way in.
    /// </summary>
    public static RadioEndpoint BuiltIn(Thing thing, IntVec3 cell, CompRadio radio, float transmitLossDb) =>
        transmitLossDb <= 0f ? BuiltIn(thing, cell, radio)
        : new(thing, cell, radio, radio.Props.bands, radio.Props.antennaHeightMetres, radio.Props.antennaGainDbi, NoFeedline, "PhobosRadio_AntennaBuiltIn".Translate())
        {
            GainByBand = BuiltInGains(radio.Props),
            TransmitPowerWatts = radio.Props.transmitPowerWatts * UnityEngine.Mathf.Pow(10f, -transmitLossDb / 10f),
        };

    /// <summary>
    /// The same for a radio as fitted (LR51): a receive-only band an upgrade adds is heard by that upgrade's own small aerial, at its figure
    /// <see cref="RadioUpgrades.ReceiveAerialGainDbi"/>. Where outside noise limits a receiver, as at MF, a weak aerial loses signal and noise
    /// alike (<see cref="Physics.NoiseFloor.ToInputDb"/>), so the figure barely moves what is heard.
    /// </summary>
    public static Dictionary<BandDef, float>? BuiltInGains(CompRadio radio, List<BandDef> bands)
    {
        var own = BuiltInGains(radio.Props);
        if (ReferenceEquals(bands, radio.Props.bands)) return own;
        var byBand = own ?? new Dictionary<BandDef, float>();
        float aerial = RadioUpgrades.Figure(radio.parent, RadioUpgrades.ReceiveAerialGainDbi, radio.Props.antennaGainDbi);
        foreach (var band in bands) if (band.upgradeHearsOnly && !byBand.ContainsKey(band)) byBand[band] = aerial;
        return byBand;
    }

    /// <summary>The built-in antenna's own figures by band (Radio 0.113.0, whips per band); null when it has none, so nothing is allocated.</summary>
    public static Dictionary<BandDef, float>? BuiltInGains(CompProperties_Radio props)
    {
        if (props.gainByBand.Count == 0) return null;
        var byBand = new Dictionary<BandDef, float>();
        foreach (var entry in props.gainByBand) if (entry.band != null) byBand[entry.band] = entry.gainDbi;
        return byBand;
    }

    /// <summary>A station heard through an antenna building on its coax; the bands are those both support.</summary>
    public static RadioEndpoint ViaAntenna(CompRadio station, CompAntenna antenna, FeedPath path)
    {
        var feedline = path.Segments;
        // Radio 0.634.0 (HM426): an aerial up a stack has the stack's height of cable more. The path's own list is kept and shared, so it is copied.
        if (antenna.Riser is { } riser) feedline = new List<FeedSegment>(feedline) { riser };
        var bands = new List<BandDef>();
        // Since Radio 0.49.0 each with the bands its upgrades add (the aviation transceiver and antennas).
        var antennaBands = antenna.Bands;
        foreach (var band in station.Bands) if (antennaBands.Contains(band)) bands.Add(band);
        // The antenna's own figures, or what its fitted upgrades set (Radio 0.4.0).
        var figures = AntennaFigures.Now(antenna);
        var skyGain = antenna.SkyGainDbi;
        // Radio 0.466.0: a receive-only band heard through an aerial on the coax (the MF whip on a mast).
        if (RadioUpgrades.AnyHearsOnlyBand && Seen.Wants("radio.mf-whip", station.parent) && HearsOnlyBand(bands, antenna) is { } heard)
            Seen.Note("radio.mf-whip", station.parent, antenna.parent.LabelCap + ": " + heard.LabelCap, null, new[] { new KeyValuePair<string, double>("gainDbi", figures.GainOn(heard)) });
        return new RadioEndpoint(station.parent, antenna.parent.Position, station, bands,
            figures.HeightMetres, figures.GainDbi, feedline, antenna.parent.LabelCap,
            path.Amplifiers)
        {
            Antenna = antenna.parent,
            Horizontal = figures.Horizontal, GainByBand = GainsByBand(figures, bands), OverheadDb = figures.OverheadDb,
            MatchLossByBand = MatchLossesByBand(station, antenna, bands, feedline, figures.TunerAtAntenna), AntennaNoiseExtraDb = figures.NoiseExtraDb,
            LinkBeam = antenna.parent.TryGetComp<CompLinkBeam>() is { Works: true } aimed ? aimed : null,
            Beam = antenna.parent.TryGetComp<CompYagi>(), BeamWidthDegrees = figures.BeamWidthDegrees, FrontToBackDb = figures.FrontToBackDb,
            SkyGainDbi = skyGain, SkyGainByBand = antenna.Props.skyGainByBand.Count > 0 ? antenna.Props.skyGainByBand : null, SkyEdgeLossDb = antenna.Props.skyEdgeLossDb, Circular = antenna.Props.LooksUp, LooksUp = skyGain != null,
            // One that looks up and cannot (no power, a roof over it) hears the sky by its sides, as it hears along the ground.
            SkyShape = !antenna.Props.LooksUp ? Physics.SkyShape.Upright
                : skyGain != null && antenna.Props.skyEdgeLossDb > 0 ? Physics.SkyShape.Domed : Physics.SkyShape.Even,
            AntennaPreampDb = RadioUpgrades.Figure(antenna.parent, RadioUpgrades.AntennaPreampDb, 0f), PreampNoiseFigureDb = PreampFigureOf(antenna.parent),
            ArrayDbi = RadioUpgrades.Figure(antenna.parent, RadioUpgrades.ArrayDbi, 0f), ArrayNullDb = RadioUpgrades.Figure(antenna.parent, RadioUpgrades.ArrayNullDb, 0f),
        };
    }

    /// <summary>The first receive-only band an antenna's upgrade adds among these (the MF whip's), or null.</summary>
    private static BandDef? HearsOnlyBand(List<BandDef> bands, CompAntenna antenna)
    {
        foreach (var band in bands) if (band.upgradeHearsOnly && !antenna.Props.bands.Contains(band)) return band;
        return null;
    }

    /// <summary>
    /// What each band's match adds to the cable's loss (Radio 0.97.0; <see cref="Physics.TunerRule.FeedLossDb"/> less the matched loss): the
    /// antenna's SWR there, the station's own tuner, or a tuner at the antenna. Null when nothing is added, so a dipole allocates nothing.
    /// </summary>
    private static Dictionary<BandDef, float>? MatchLossesByBand(CompRadio station, CompAntenna antenna, List<BandDef> bands, IReadOnlyList<FeedSegment> feedline, bool tunerAtAntenna)
    {
        Dictionary<BandDef, float>? byBand = null;
        foreach (var band in bands)
        {
            float swr = antenna.Props.SwrOn(band);
            if (swr <= 1f && !tunerAtAntenna) continue;
            float matched = 0f;
            foreach (var segment in feedline) matched += segment.LossDb(band);
            double whole = Physics.TunerRule.FeedLossDb(matched, swr, station.Props.tunerMaxSwr, tunerAtAntenna, antenna.Props.antennaTunerLossDb);
            float added = (float)(whole - matched);
            if (added <= 0f) continue;
            (byBand ??= new Dictionary<BandDef, float>())[band] = added;
        }
        return byBand;
    }

    /// <summary>
    /// An antenna's gain band by band where it differs from its one gain (Radio 0.88.0; <see cref="AntennaFigures.GainOn"/>). Null when none differs, so a
    /// single-band antenna allocates nothing.
    /// </summary>
    private static Dictionary<BandDef, float>? GainsByBand(in AntennaFigures figures, List<BandDef> bands)
    {
        Dictionary<BandDef, float>? byBand = null;
        foreach (var band in bands)
        {
            float on = figures.GainOn(band);
            if (on != figures.GainDbi) (byBand ??= new Dictionary<BandDef, float>())[band] = on;
        }
        return byBand;
    }
}
