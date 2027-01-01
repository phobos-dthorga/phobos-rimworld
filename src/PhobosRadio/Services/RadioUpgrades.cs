using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Upgrades;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The radio's building upgrades (Radio 0.4.0, the owner's word of 24 Nov 2026: "use the code we created earlier to allow for
/// upgradeable buildings. Experimental, but I wish to explore it further"), through D'thorga Framework's building upgrades. Each upgrade
/// is a <see cref="PhobosBuildingUpgradeDef"/> in XML that sets one of the figures named here; the radio reads them when it works its
/// links out (about once a second), never per frame. Every figure is "larger is better", as the framework keeps the largest any fitted
/// upgrade sets.
/// </summary>
public static class RadioUpgrades
{
    /// <summary>An antenna's height above the ground, in metres: a whip's taller pole, a mast's extension.</summary>
    public const string HeightMetres = "heightMetres";
    /// <summary>Radio 0.248.0 (JAM3): the spot exciter on a band jammer, which lets it put all its power in one slice of one band.</summary>
    public const string SpotJammer = "spotJammer";
    /// <summary>Radio 0.263.0 (JAM4): the follower's receiver on a band jammer with the spot exciter, which puts its spot on whoever it hears.</summary>
    public const string FollowerJammer = "followerJammer";
    /// <summary>Radio 0.325.0 (JAM6): an aimed array on a band jammer, its forward gain in dBi; its width and back are <see cref="BeamWidthDegrees"/> and <see cref="FrontToBackDb"/>.</summary>
    public const string JammerBeamDbi = "jammerBeamDbi";
    /// <summary>Radio 0.325.0 (JAM7): radar horns on a band jammer, the radius it blinds radars across on the map, in cells, and around the home, in world tiles.</summary>
    public const string RadarJamCells = "radarJamCells", RadarJamTiles = "radarJamTiles";
    /// <summary>Radio 0.325.0 (JAM5): the protected gap, its notch's depth in dB, and the share of its power each protected place costs.</summary>
    public const string GapNotchDb = "gapNotchDb", GapShareEach = "gapShareEach";
    /// <summary>Radio 0.325.0 (JAM11): an amplifier stage (times the watts), cooling (times the hours to hot) and a taller mast (times the radar's reach).</summary>
    public const string JammerWattsFactor = "jammerWattsFactor", JammerMastFactor = "jammerMastFactor";
    /// <summary>An antenna's gain, in dBi: a longer collinear.</summary>
    public const string GainDbi = "gainDbi";
    /// <summary>The gain of a receive-only set's own small aerial, in dBi (LR51: the MF receiver's ferrite rod), on the bands it adds to hear.</summary>
    public const string ReceiveAerialGainDbi = "receiveAerialGainDbi";
    /// <summary>What an antenna's own improvement adds to its gain on every band, in dB (Radio 0.167.0): more radials, spokes at the ends of a shortened
    /// wire, a counterpoise. Added, where <see cref="GainDbi"/> takes the place of the antenna's own.</summary>
    public const string GainAddedDb = "gainAddedDb";
    /// <summary>1 when a dipole's feed line can be run as an upright against radials (Radio 0.167.0; the owner's card of 3 Dec 2026); its switch is the
    /// antenna's own (<see cref="CompAntenna.FedUpright"/>).</summary>
    public const string UprightFeed = "uprightFeed";
    /// <summary>1 with wires laid on the ground under a dipole (Radio 0.167.0; the owner's card of 3 Dec 2026): what they add is the ground's own
    /// (<see cref="Physics.WireAntennaRule.ReflectorDb"/>).</summary>
    public const string ReflectorWires = "reflectorWires";
    /// <summary>A beam with a longer boom (Radio 0.167.0): its width between half-power points in degrees, and how much less it hears behind, in dB.</summary>
    public const string BeamWidthDegrees = "beamWidthDegrees", FrontToBackDb = "frontToBackDb";
    /// <summary>1 on a station with the frequency-hopping upgrade (Radio 0.338.0; EW23 in docs/development/electronic-warfare.md).</summary>
    public const string FrequencyHopping = "frequencyHopping";
    /// <summary>Whether a station of ours hops (EW23): only a faction that hops itself overhears it, and direction finders find it more slowly.</summary>
    public static bool Hops(Thing station) => Figure(station, FrequencyHopping, 0f) >= 1f;
    /// <summary>How many 25 kHz channels a station has (Radio 0.7.0): a second transceiver.</summary>
    public const string Channels = "channels";
    /// <summary>How much quieter a station's receiver is, in dB, taken off its noise figure: a receive preamplifier.</summary>
    public const string NoiseFigureReductionDb = "noiseFigureReductionDb";
    /// <summary>Whether a station passes calls on between world tiles, 1 for yes (Radio 0.24.0): the repeater.</summary>
    public const string Repeater = "repeater";
    /// <summary>1 on a desk with the intercept desk (Radio 0.610.0; <see cref="Traffic.ListeningDesks"/>), where a listening watch can be kept on shortwave.</summary>
    public const string InterceptDesk = "interceptDesk";
    /// <summary>The cross-band link (Radio 0.141.0): 1 when the station passes the calls of the hand-helds it serves to every other station on its
    /// map, not only to those in its room (<see cref="RadioRoutes.Carriers"/>).</summary>
    public const string CrossBandLink = "crossBandLink";
    /// <summary>The station has a Morse key (Radio 0.40.0): 1 with the upgrade.</summary>
    public const string MorseKey = "morseKey";
    /// <summary>The station has a selective call (Radio 0.73.0, RN4): 1 with the upgrade; a call nobody hears wakes the on-call colonist.
    /// On the HF station the same figure is its ALE controller (Radio 0.86.0).</summary>
    public const string SelectiveCall = "selectiveCall";
    /// <summary>
    /// How much of the colony's own man-made noise a station's noise blanker cuts, in dB (Radio 0.86.0; docs/development/
    /// radio-hf-upgrades.md): the noise sources' share of its floor, never the sky's noise and never jamming.
    /// </summary>
    public const string NoiseBlankerDb = "noiseBlankerDb";
    /// <summary>How much of computers' whistles its receiver is spared, in dB (Radio 0.164.0, RU16): a notch filter's, where the set has no figure of
    /// its own.</summary>
    public const string WhistleCutDb = "whistleCutDb";
    /// <summary>How much of the one loudest source at its antenna its receiver is spared, in dB (Radio 0.164.0, RU15): the noise canceller.</summary>
    public const string NoiseCancellerDb = "noiseCancellerDb";
    /// <summary>How much less of the colony's noise comes in along its coax on HF, in dB (Radio 0.164.0, RU17): the ferrite chokes.</summary>
    public const string ChokeNoiseDb = "chokeNoiseDb";
    /// <summary>How much stronger a station's single-sideband speech is where it is heard, in dB (Radio 0.186.0, RU19): a speech processor.</summary>
    public const string SpeechProcessorDb = "speechProcessorDb";
    /// <summary>How much less signal HF speech and Morse need by the sky with a second receiver on a second antenna, in dB (Radio 0.186.0, RU20;
    /// <see cref="RadioDiversity"/>).</summary>
    public const string DiversityDb = "diversityDb";
    /// <summary>1 when what it sends on harmonics is filtered out, so it spoils no television (Radio 0.186.0, RU25; <see cref="RadioTvi"/>).</summary>
    public const string HarmonicFilter = "harmonicFilter";
    /// <summary>What a microwave dish's radio sends with, in watts (Radio 0.187.0, RU12), in place of its band's own; never a scatter band's.</summary>
    public const string MicrowaveWatts = "microwaveWatts";
    /// <summary>1 when a dish has a troposcatter set (Radio 0.187.0, RU13): it may work a band that scatters past the horizon.</summary>
    public const string ScatterSet = "scatterSet";
    /// <summary>The gain of a small beam clamped under an antenna and aimed once at one place, in dBi (Radio 0.187.0, RU2; <see cref="CompLinkBeam"/>).</summary>
    public const string LinkBeamDbi = "linkBeamDbi";
    /// <summary>1 when a radar tells what moves from the ground's echoes (Radio 0.192.0, RU26): a low target is seen as one in clear sky.</summary>
    public const string MovingTargetFilter = "movingTargetFilter";
    /// <summary>How much a jammer's power is spread thin by a radar that hops between pulses, in dB (Radio 0.192.0, RU27).</summary>
    public const string JamSpreadDb = "jamSpreadDb";
    /// <summary>1 when a radar console rings for what nobody is there to see (Radio 0.192.0, RU28; <see cref="RadarOnTheNet.WatchAlarms"/>).</summary>
    public const string WatchAlarm = "watchAlarm";
    /// <summary>1 with a camera on a tape recorder (Radio 0.223.0): what is recorded at it has pictures.</summary>
    public const string TapeCamera = "tapeCamera";
    /// <summary>1 with a camera that tracks beside a fire-control radar (Radio 0.192.0, RU29).</summary>
    public const string OpticalTracker = "opticalTracker";
    /// <summary>1 with cables buried from a fire-control radar to its launchers and guns (Radio 0.551.0, RD37): it serves them anywhere on its map.</summary>
    public const string LaunchCables = "launchCables";
    /// <summary>1 when a flat array steers a fire-control radar's beam, so nothing turns (Radio 0.192.0).</summary>
    public const string PhasedArray = "phasedArray";
    /// <summary>1 with missiles kept beside a launcher's rails (Radio 0.192.0, RU31): as many again, and half the time between launches.</summary>
    public const string ReadyRack = "readyRack";
    /// <summary>1 when a stack has an aerial at its top (Radio 0.634.0, HM424), and 1 when the cable up to it is hardline (HM426; <see cref="CompStackAerial"/>).</summary>
    public const string StackAerial = "stackAerial", StackHardline = "stackHardline";
    /// <summary>1 when a terminal listens for the echoes of others' broadcasts (Radio 0.192.0, RU23; <see cref="Services.PassiveRadar"/>).</summary>
    public const string PassiveRadar = "passiveRadar";
    /// <summary>The satellite tracking upgrade (Radio 0.105.0): 1 when the station follows a satellite's Doppler shift.</summary>
    public const string DopplerTracking = "dopplerTracking";
    /// <summary>The gain of a preamplifier at an antenna that looks up, in dB (Radio 0.155.0, SG3): what arrives is boosted before the cable weakens it. Its
    /// noise figure is the rules' <see cref="RadioRulesDef.antennaPreampNoiseFigureDb"/>.</summary>
    public const string AntennaPreampDb = "antennaPreampDb";
    /// <summary>How much of an antenna preamplifier's own noise figure a cooler takes off, in dB (Radio 0.194.0, RU11).</summary>
    public const string PreampCoolingDb = "preampCoolingDb";
    /// <summary>1 when a shortened dipole's coils are superconducting (Radio 0.194.0, RU8): they lose nothing, so hats at the wire's ends have nothing to save.</summary>
    public const string ColdCoils = "coldCoils";
    /// <summary>An adaptive array round a mast (Radio 0.194.0, RU3): the gain of the beam it forms on each caller, in dBi, and how far down it turns the loudest noise,
    /// in dB (<see cref="RadioEndpoint.ArrayOn"/>).</summary>
    public const string ArrayDbi = "arrayDbi", ArrayNullDb = "arrayNullDb";
    /// <summary>1 when a microwave dish has a laser beside it (Radio 0.194.0, RU14; <see cref="BackboneLight"/>).</summary>
    public const string LaserHead = "laserHead";
    /// <summary>1 when a station keeps radio watch by itself (Radio 0.194.0, RU22; <see cref="RadioWatch"/>).</summary>
    public const string SubpersonaOperator = "subpersonaOperator";
    /// <summary>What a fitted upgrade draws, in watts, for as long as it is fitted (Radio 0.194.0): from a station or a dish itself, or up the coax from the station for
    /// one at an antenna (<see cref="FeedlineService.CoaxWatts"/>).</summary>
    public const string ExtraWatts = "extraWatts";
    /// <summary>
    /// What each band a fan dipole's extra wires add gives up against a dipole of its own, in dB (Radio 0.88.0; docs/development/
    /// radio-hf-upgrades.md): the wires' interaction, authored at 0.5 dB.
    /// </summary>
    public const string FanBandLossDb = "fanBandLossDb";

    /// <summary>Whether this radio can send Morse (Radio 0.86.0): a station with the Morse key upgrade, or a radio with a key of its own
    /// (the manpack). Read when a link by Morse is looked for, never per frame.</summary>
    public static bool HasMorseKey(Thing radio) =>
        Figure(radio, MorseKey, 0f) >= 1f || radio.TryGetComp<CompRadio>()?.Props.morseKey == true;


    /// <summary>Every band an upgrade can give (Radio 0.49.0): those whose Def names an upgrade figure. Read once.</summary>
    private static List<BandDef>? upgradeBands;

    private static List<BandDef> UpgradeBands => upgradeBands ??=
        DefDatabase<BandDef>.AllDefsListForReading.Where(band => !string.IsNullOrEmpty(band.upgradeFigure)).ToList();

    private static bool? anyHearsOnlyBand;

    /// <summary>Whether any upgrade gives a band to hear only (LR51: the MF receiver), so a radio's built-in bands need a look. Read once.</summary>
    public static bool AnyHearsOnlyBand => anyHearsOnlyBand ??= UpgradeBands.Any(band => band.upgradeHearsOnly);

    /// <summary>
    /// A building's own bands with those its fitted upgrades add (Radio 0.49.0), into <paramref name="into"/>: the aviation transceiver on a
    /// station, the aviation antennas on a mast. A building with no upgrade comp adds nothing. Its callers keep the list until an upgrade
    /// is fitted or taken off (Radio 0.580.0): the net asks for a set's bands thousands of times each time it works its links out.
    /// </summary>
    public static void BandsOf(Thing building, List<BandDef> own, List<BandDef> into)
    {
        into.Clear();
        into.AddRange(own);
        if (UpgradeBands.Count == 0 || building.DefComp<CompPhobosBuildingUpgrades>() is not { } upgrades) return;
        foreach (var band in UpgradeBands)
        {
            if (!into.Contains(band) && upgrades.Figure(band.upgradeFigure!, 0f) >= 1f) into.Add(band);
        }
    }

    /// <summary>A figure on a building: what its fitted upgrades set, else its own. A hand-held has no upgrades, and is asked for about eight
    /// figures each time its end of a link is worked out, so a kind that takes none answers at once (Radio 0.189.1).</summary>
    public static float Figure(Thing thing, string name, float own) =>
        thing.DefComp<CompPhobosBuildingUpgrades>()?.Figure(name, own) ?? own;

    /// <summary>A station's noise figure once its upgrades are fitted, never below 0 dB.</summary>
    public static float NoiseFigureDb(Thing station, float own) =>
        System.Math.Max(0f, own - Figure(station, NoiseFigureReductionDb, 0f));

    /// <summary>
    /// Hears that an upgrade was fitted or taken off (the framework's signal on the building), and tells the net and the coverage
    /// picture, which would otherwise wait for their next look. Called from the radio's comps.
    /// </summary>
    public static void Notice(ThingWithComps building, string signal)
    {
        if (signal != CompPhobosBuildingUpgrades.ChangedSignal || !building.Spawned) return;
        RadioNet.For(building.Map).MarkDirty();
        RadioCoverage.For(building.Map).NotifyChanged();
        DataWays.Forget();
    }
}
