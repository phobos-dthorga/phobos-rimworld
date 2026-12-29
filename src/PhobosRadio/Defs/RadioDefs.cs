using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using System.Collections.Generic;
using Verse;

namespace Phobos.Radio;

/// <summary>A frequency band. Other mods add bands in XML; the propagation model is chosen per band.</summary>
public class BandDef : Def
{
    public float lowMHz;
    public float highMHz;
    /// <summary>The frequency every loss is computed at. Defaults to the middle of the band.</summary>
    public float centreMHz;
    /// <summary>Scales the loss through walls and built roofs: below 1 copes better indoors (UHF), above 1 worse. Rock and natural roofs are not scaled.</summary>
    public float obstructionFactor = 1f;
    /// <summary>
    /// A band only an upgrade gives a station or an antenna (Radio 0.49.0; docs/development/vehicle-standard.md, batch 1): it has the band
    /// while one of its fitted upgrades sets this figure to 1 or more. Empty for a band a radio or antenna names in its own Def. A radio's
    /// built-in antenna works only its own Def's bands.
    /// </summary>
    public string? upgradeFigure;
    /// <summary>
    /// The band's guard frequency in MHz, or 0 for none (Radio 0.478.0; docs/development/radar-and-air-defence.md, RD35): the open frequency everyone on the band keeps
    /// a watch on, where an air defence calls an aircraft it cannot name before it fires. 121.5 on the air band, 243.0 on military UHF.
    /// </summary>
    public float guardMHz;
    /// <summary>A name short enough for a table's row, such as "20 m" (Radio 0.147.0, the HF bands tab); its label where it has none.</summary>
    [MustTranslate] public string? shortLabel;
    /// <summary>How a signal travels between tiles on this band (Radio 0.62.0): line of sight (VHF and up, the default), or HF's ground
    /// wave over the tiles' grounds at HF's own scale, with the atmosphere's noise at the receiver.</summary>
    public BandPath path = BandPath.LineOfSight;
    /// <summary>
    /// The width of one channel on this band, in Hz, or 0 for the rules' width (25 kHz) (Radio 0.86.0; the owner, 30 Nov 2026: "we
    /// should probably change the 25 kHz channel width for HF, because on HF, that is [...] humongous"). HF's bands take 3 kHz. Capacity
    /// only: it is what the link sheet and the waterfall say a channel is, never what decides a contact.
    /// </summary>
    public float channelWidthHz;
    /// <summary>
    /// The radio unit behind a dish on this band (Radio 0.151.0; docs/development/radio-data-links.md, DL22 to DL28): what makes it a microwave band,
    /// worked only by a dish aimed at another dish. The unit never stands on a map; its mode is what the beam carries, and must have a modem.
    /// </summary>
    public ThingDef? microwaveRadio;

    /// <summary>A microwave band that also goes past the horizon, scattered down by the air (Radio 0.187.0, RU13): both dishes need a troposcatter set
    /// (<see cref="Services.RadioUpgrades.ScatterSet"/>).</summary>
    public bool scatter;

    /// <summary>
    /// A band that works only to and from a satellite (Radio 0.410.0; docs/development/recon-satellites.md, RS7): a satellite's fast downlink. Along
    /// the ground, on a map or between tiles, to a home in orbit or off the moon it carries nothing, so a station given it never calls another on it.
    /// </summary>
    public bool skyOnly;

    /// <summary>
    /// The frequency the band travels down the coax at, in MHz, or 0 for its own (Radio 0.410.0, RS7): a band converted down at the antenna's
    /// feed, as X-band is at the satellite dish, loses only what the coax loses at that lower frequency.
    /// </summary>
    public float coaxMHz;

    /// <summary>
    /// A band its upgrade only lets a station hear (living region LR51: the MF receiver, for 518 kHz and the 2 MHz marine band). A station that
    /// has it through <see cref="upgradeFigure"/> alone sends nothing on it, so in a two-way sum its side to the other end carries nothing; a
    /// radio that names the band in its own Def (the coast station) sends on it as on any band.
    /// </summary>
    public bool upgradeHearsOnly;

    /// <summary>The frequency its coax loss is worked out at: <see cref="coaxMHz"/>, else its centre.</summary>
    public float CoaxMHz => coaxMHz > 0 ? coaxMHz : centreMHz;

    /// <summary>Whether only dishes work this band (Radio 0.151.0): rain weakens it, and no jammer or machine noise is counted on it yet.</summary>
    public bool Microwave => microwaveRadio != null;

    /// <summary>Whether it is a VLF band (Radio 0.496.0): kept out of every list of bands people talk on, as no jammer or hand-held can work it.</summary>
    public bool Vlf => path == BandPath.Vlf;

    /// <summary>A band people talk on, that a jammer could cover (Radio 0.496.0): neither a dish's narrow beam nor VLF.</summary>
    public bool Talked => !Microwave && !Vlf;

    /// <summary>Its short name, or its label.</summary>
    public string ShortLabel => shortLabel is { Length: > 0 } name ? name : LabelCap.Resolve();

    /// <summary>One channel's width on this band, in Hz: its own, else the rules'.</summary>
    public float ChannelWidthHz => channelWidthHz > 0 ? channelWidthHz : RadioRulesDef.Current.channelWidthHz;

    /// <summary>
    /// A station's channel width, in Hz (Radio 0.86.0): the narrowest of its bands' widths, so an HF station's channels are HF's 3 kHz and
    /// a VHF desk's the rules' 25 kHz. A station with no bands takes the rules' width.
    /// </summary>
    public static float ChannelWidthHzOf(IReadOnlyList<BandDef> bands)
    {
        if (bands.Count == 0) return RadioRulesDef.Current.channelWidthHz;
        var narrowest = float.MaxValue;
        foreach (var band in bands) narrowest = System.Math.Min(narrowest, band.ChannelWidthHz);
        return narrowest;
    }

    public override void PostLoad()
    {
        base.PostLoad();
        if (centreMHz <= 0) centreMHz = (lowMHz + highMHz) / 2f;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (lowMHz <= 0 || highMHz <= lowMHz) yield return $"{defName}: lowMHz and highMHz must be positive and in order";
        if (obstructionFactor <= 0) yield return $"{defName}: obstructionFactor must be positive";
        if (channelWidthHz < 0) yield return $"{defName}: channelWidthHz must be 0 (the rules' width) or positive";
        if (scatter && microwaveRadio == null) yield return $"{defName}: scatter is for a band with a microwaveRadio";
        if (coaxMHz < 0) yield return $"{defName}: coaxMHz must be 0 (its own) or positive";
        if (skyOnly && (microwaveRadio != null || path == BandPath.Hf)) yield return $"{defName}: skyOnly is for a line-of-sight band with no microwaveRadio";
        if (Vlf && (microwaveRadio != null || skyOnly || !upgradeFigure.NullOrEmpty())) yield return $"{defName}: a VLF band takes no microwaveRadio, skyOnly or upgradeFigure";
        if (microwaveRadio == null) yield break;
        if (microwaveRadio.GetCompProperties<CompProperties_Radio>() is not { } radio) yield return $"{defName}: microwaveRadio {microwaveRadio.defName} has no radio comp";
        else if (!radio.bands.Contains(this) || radio.mode?.modem == null)
            yield return $"{defName}: microwaveRadio {microwaveRadio.defName} must work this band in a mode with a modem";
    }
}

/// <summary>How a band's signal travels between tiles (Radio 0.62.0; docs/development/radio-hf.md).</summary>
public enum BandPath
{
    /// <summary>Free space or plane earth to the horizon, and the high ground between: VHF and up.</summary>
    LineOfSight,
    /// <summary>HF: the ground wave over a smooth Earth (ITU-R P.368, by NTIA's LFMF), at HF's own scale; skywave waits for slice 2.</summary>
    Hf,
    /// <summary>
    /// VLF (Radio 0.496.0; docs/development/submarine-signals.md, VL1): in the duct between the ground and the ionosphere, through hills and walls
    /// alike, one way. No radio's band list holds it: a VLF station sends by its own comp and is heard by a VLF receiver, the sum worked by
    /// <see cref="Services.LinkBudgetService.Vlf"/>, so the line-of-sight and HF paths never see it. No jammer covers it.
    /// </summary>
    Vlf,
}

/// <summary>A mode: what a signal carries, how much bandwidth it needs and how weak it may be.</summary>
public class ModeDef : Def
{
    public float bandwidthHz;
    /// <summary>Signal-to-noise ratio the mode needs in its own bandwidth, in dB.</summary>
    public float requiredSnrDb;
    /// <summary>Fraction of the time a transmitter is keyed while a link is in use.</summary>
    public float dutyCycle = 0.2f;
    /// <summary>Transmitter efficiency for this mode's amplifier class; the rest becomes heat.</summary>
    public float transmitEfficiency = 0.6f;
    /// <summary>A keyed tone, as Morse (Radio 0.62.0): its signal report has a third figure, the tone (RST), on a QSL card.</summary>
    public bool keyed;
    /// <summary>Copied by ear (Radio 0.89.0): Morse and SSB voice, whose need the operator's practice shifts. Digital is decoded by a computer.</summary>
    public bool byEar;
    /// <summary>Needs its clock synced to about a second (Radio 0.89.0): weak-signal digital, which needs more without it.</summary>
    public bool needsTimeSync;
    /// <summary>What this mode carries as data (Radio 0.142.0; docs/development/radio-data-links.md, DL1), or null for a mode that carries none.</summary>
    public RadioModem? modem;
    /// <summary>The modem every radio that talks in this mode has built in (Radio 0.142.0): the slow one every FM set carries.</summary>
    public ModeDef? basicModem;
    /// <summary>A Morse mode's speed in words a minute (Radio 0.496.0, VL4), for how long a message takes on the key; 0 where it is not timed so.</summary>
    public float wordsPerMinute;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (bandwidthHz <= 0) yield return $"{defName}: bandwidthHz must be positive";
        if (dutyCycle <= 0 || dutyCycle > 1) yield return $"{defName}: dutyCycle must be in (0, 1]";
        if (transmitEfficiency <= 0 || transmitEfficiency > 1) yield return $"{defName}: transmitEfficiency must be in (0, 1]";
        if (modem != null && Physics.DataSpeed.Fault(modem.Figures(this)) is { } fault) yield return $"{defName}: {fault}";
        if (basicModem != null && basicModem.modem == null) yield return $"{defName}: basicModem {basicModem.defName} carries no data (it has no modem)";
    }
}

/// <summary>
/// What a mode carries as data (Radio 0.142.0; docs/development/radio-data-links.md, DL1 and DL8): its figures for each of the three ways the player
/// may choose to work a speed out, so a modder's modem works whichever it is. Its width and the signal it needs are the mode's own.
/// </summary>
public class RadioModem
{
    /// <summary>How far short of Shannon's limit it falls, in dB.</summary>
    public float shortfallDb = 6f;
    /// <summary>The fastest it runs on any signal, in bits a second.</summary>
    public float topBitsPerSecond;
    /// <summary>Its one speed while the player has chosen fixed speeds, in bits a second.</summary>
    public float fixedBitsPerSecond;
    /// <summary>Its steps while the player has chosen steps, the weakest signal first.</summary>
    public List<RadioModemStep> steps = new();
    /// <summary>The figure an upgrade sets to 1 to give it to a station, as a band's does; empty for a modem only built in.</summary>
    public string? upgradeFigure;
    /// <summary>The bands it works on alone (Radio 0.410.0, RS7: the X-band downlink's), or none for any band its radio works.</summary>
    public List<BandDef> bands = new();
    /// <summary>It works on HF alone (Radio 0.188.0; docs/development/radio-mail.md, ML7): elsewhere a wider modem is always the better one.</summary>
    public bool hfOnly;
    /// <summary>What a fading path takes off the signal on HF, in dB [authored for each modem]: the sky is never still.</summary>
    public float fadingDb;
    /// <summary>The largest message it carries, in kilobytes (1,000 bytes); 0 for any.</summary>
    public float largestKilobytes;

    private Physics.ModemFigures? figures;

    /// <summary>Its figures for the sums, with the mode's width and need; made once.</summary>
    public Physics.ModemFigures Figures(ModeDef mode)
    {
        if (figures != null) return figures;
        var list = new List<Physics.ModemStep>(steps.Count);
        foreach (RadioModemStep step in steps) list.Add(new Physics.ModemStep(step.snrDb, step.bitsPerSecond));
        return figures = new Physics.ModemFigures(mode.bandwidthHz, mode.requiredSnrDb, shortfallDb, topBitsPerSecond, fixedBitsPerSecond, list);
    }
}

/// <summary>One step of a modem in XML: from this much signal over the noise, in dB, it runs at this many bits a second.</summary>
public class RadioModemStep
{
    public float snrDb;
    public float bitsPerSecond;
}

/// <summary>
/// A kind of channel use in the ledger (Radio 0.8.0; the owner, 24 Nov 2026: "Start on Phase 2's ledger kinds", after D'thorga
/// Mechanised Specialist Expansion's BVR channels, which count artillery, local, world and strike apart). A radio names its kind; the
/// kind's mode sets how many channels one use takes and how many radios share it by turns. Kinds never share a block of channels, so a
/// station's tooltip can count them apart. Other mods add kinds in XML, never a second system of frequencies (the radio's rules).
/// </summary>
public class ChannelKindDef : Def
{
    /// <summary>The defName of the kind a radio has when it names none: the colony's local voice net.</summary>
    public const string LocalVoiceName = "PhobosRadio_KindLocalVoice";

    /// <summary>What a use of this kind carries: its bandwidth and duty cycle set the channels and the turns.</summary>
    public ModeDef? mode;
    /// <summary>Kinds with a lower order are served first when channels are short, and listed first (authored).</summary>
    public int order = 100;
    /// <summary>
    /// Whether a use of this kind, finding every station it reaches full, takes channels from the kinds served after it that do not
    /// pre-empt (Radio 0.9.0), as a trunked system's emergency call does: the remote control of vehicles (authored).
    /// </summary>
    public bool preempts;

    private static List<ChannelKindDef>? inOrder;
    private static ChannelKindDef? localVoice;

    public ModeDef Mode => mode!;

    /// <summary>Every kind, lowest order first, then by defName; its index is the kind's place in the ledger.</summary>
    public static List<ChannelKindDef> InOrder
    {
        get
        {
            if (inOrder != null) return inOrder;
            inOrder = new List<ChannelKindDef>(DefDatabase<ChannelKindDef>.AllDefsListForReading);
            inOrder.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : string.CompareOrdinal(a.defName, b.defName));
            for (var i = 0; i < inOrder.Count; i++) inOrder[i].ledgerIndex = i;
            return inOrder;
        }
    }

    /// <summary>The local voice net's kind, or the first kind there is.</summary>
    public static ChannelKindDef LocalVoice => localVoice ??= DefDatabase<ChannelKindDef>.GetNamedSilentFail(LocalVoiceName) ?? InOrder[0];

    /// <summary>The defName of the guard net's kind (Radio 0.63.0; docs/development/radio-life-on-the-air.md, RN2 and RN6).</summary>
    public const string GuardVoiceName = "PhobosRadio_KindGuardVoice";
    private static ChannelKindDef? guardVoice;
    private static bool guardLooked;

    /// <summary>
    /// The guard net's kind (Radio 0.63.0): a drafted colonist's hand-held, which takes a channel from colonists talking at home when a station
    /// is full. Null if another mod has removed it, when drafted colonists stay on the local voice net as before.
    /// </summary>
    public static ChannelKindDef? GuardVoice
    {
        get
        {
            if (!guardLooked)
            {
                guardVoice = DefDatabase<ChannelKindDef>.GetNamedSilentFail(GuardVoiceName);
                guardLooked = true;
            }
            return guardVoice;
        }
    }

    /// <summary>The defName of the data kind (Radio 0.150.0; docs/development/radio-data-links.md, DL7).</summary>
    public const string DataName = "PhobosRadio_KindData";
    private static ChannelKindDef? data;
    private static bool dataLooked;

    /// <summary>The data kind (Radio 0.150.0): what the channels data holds are shown as. The ledger never serves it, since data has only what the
    /// calls leave (<see cref="Services.DataChannels"/>). Null if another mod has removed it.</summary>
    public static ChannelKindDef? Data
    {
        get
        {
            if (!dataLooked)
            {
                data = DefDatabase<ChannelKindDef>.GetNamedSilentFail(DataName);
                dataLooked = true;
            }
            return data;
        }
    }

    /// <summary>The defName of the urgent kind (Radio 0.76.0; docs/development/radio-life-on-the-air.md, RN6).</summary>
    public const string UrgentVoiceName = "PhobosRadio_KindUrgentVoice";
    private static ChannelKindDef? urgentVoice;
    private static bool urgentLooked;

    /// <summary>
    /// The urgent kind (Radio 0.76.0, RN6): a colonist's hand-held while they call for help or report a sighting, served before the guard
    /// and home nets and taking a channel from colonists talking at home when a station is full. Null if another mod has removed it, when
    /// urgent calls go on the colonist's usual net.
    /// </summary>
    public static ChannelKindDef? UrgentVoice
    {
        get
        {
            if (!urgentLooked)
            {
                urgentVoice = DefDatabase<ChannelKindDef>.GetNamedSilentFail(UrgentVoiceName);
                urgentLooked = true;
            }
            return urgentVoice;
        }
    }

    /// <summary>The defName of the road camera's kind (Radio 0.181.0; docs/development/radio-data-links.md, "More ways home").</summary>
    public const string RoadPictureName = "PhobosRadio_KindRoadPicture";
    private static ChannelKindDef? roadPicture;
    private static bool roadPictureLooked;

    /// <summary>
    /// The road camera's kind (Radio 0.181.0): a picture from a convoy while somebody watches it at home. Served after urgent calls and the guard net, which may
    /// push it aside, and before colonists talking at home. Null if another mod has removed it, when a picture holds no channel.
    /// </summary>
    public static ChannelKindDef? RoadPicture
    {
        get
        {
            if (!roadPictureLooked)
            {
                roadPicture = DefDatabase<ChannelKindDef>.GetNamedSilentFail(RoadPictureName);
                roadPictureLooked = true;
            }
            return roadPicture;
        }
    }

    [Unsaved] private int ledgerIndex = -1;

    /// <summary>This kind's place in <see cref="InOrder"/>.</summary>
    public int LedgerIndex
    {
        get
        {
            _ = InOrder;
            return ledgerIndex;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (mode == null) yield return $"{defName}: a channel kind needs a mode";
    }
}

/// <summary>
/// A radio fitted to something that does not wear one (Radio 0.10.0; the autonomous vehicles record, step 2): a vehicle's control
/// radio, written once and named by every vehicle that carries it. Its <see cref="radio"/> is the comp's figures, as on any radio:
/// bands, mode, power, antenna height and the kind of channel use it asks for. A tie-in puts it on the things that name it.
/// </summary>
public class RadioFittingDef : Def
{
    public CompProperties_Radio? radio;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (radio == null)
        {
            yield return $"{defName}: a radio fitting needs a radio";
            yield break;
        }
        if (radio.bands.Count == 0) yield return $"{defName}: its radio needs at least one band";
        if (radio.mode == null) yield return $"{defName}: its radio needs a mode";
        if (radio.isStation) yield return $"{defName}: a fitted radio is never a station";
    }
}

/// <summary>
/// A radio the world map's cover picture can be drawn for, as the far end of a link to the place selected (Radio 0.42.0; the owner's card
/// of 27 Nov 2026, "Buttons to switch"; docs/development/radio-world-coverage.md). Each is one choice in the picture's menu. Its radio is
/// a fitting's or a thing's, so its figures are the ones a real contact uses; the Def only says which radio, and what differs from it.
/// </summary>
public class RadioCoverKindDef : Def
{
    /// <summary>The fitted radio it stands for (a vehicle's), or</summary>
    public RadioFittingDef? fitting;
    /// <summary>the thing whose radio comp it stands for (a relay's radio unit).</summary>
    public ThingDef? radioThing;
    /// <summary>Its aerial's height in metres where that is not the radio's own (a raised mast); 0 keeps the radio's.</summary>
    public float antennaHeightMetres;
    /// <summary>The mode it is worked in where that is not the radio's own (Morse).</summary>
    public ModeDef? mode;
    /// <summary>Whether the place selected needs a Morse key at a station for it, as a real contact by Morse does. A relay never has one.</summary>
    public bool needsKey;
    /// <summary>
    /// Whether it is the one that calls (a vehicle), so the link is worked in its mode; a relay is called through, and takes the mode of
    /// a convoy selected.
    /// </summary>
    public bool caller = true;
    /// <summary>Its place in the menu, lowest first.</summary>
    public int order;

    /// <summary>The radio's figures, or null when the Def names none.</summary>
    public CompProperties_Radio? Radio => fitting?.radio ?? radioThing?.GetCompProperties<CompProperties_Radio>();

    /// <summary>Its aerial's height: the Def's own where given, else the radio's.</summary>
    public float AerialMetres => antennaHeightMetres > 0f ? antennaHeightMetres : Radio?.antennaHeightMetres ?? 0f;

    private static List<RadioCoverKindDef>? inOrder;

    /// <summary>Every kind, in the menu's order.</summary>
    public static IReadOnlyList<RadioCoverKindDef> InOrder
    {
        get
        {
            if (inOrder != null) return inOrder;
            inOrder = new List<RadioCoverKindDef>(DefDatabase<RadioCoverKindDef>.AllDefsListForReading);
            inOrder.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : string.CompareOrdinal(a.defName, b.defName));
            return inOrder;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        var radio = Radio;
        if (radio == null)
        {
            yield return $"{defName}: a cover kind needs a fitting or a thing with a radio";
            yield break;
        }
        if (radio.bands.Count == 0) yield return $"{defName}: its radio needs at least one band";
        if (mode == null && radio.mode == null) yield return $"{defName}: its radio needs a mode";
    }
}

/// <summary>
/// The starting values the design says to tune in play. One Def; the first one loaded wins.
/// Player preferences (display mode, metres per cell, the thought) are mod settings, not rules.
/// </summary>
public class RadioRulesDef : Def
{
    /// <summary>
    /// What one world tile counts as for radio reach between tiles, in metres (Radio 0.21.0). <b>A gameplay choice, not the world's size</b>
    /// (owner, 26 Nov 2026: "We'll have to make adjustments for the sake of gameplay. Sometimes it's not always about realism but more about
    /// gameplay", and then: "I'd even treat it as 1 tile = 1 km for the sake of radios"): the world is about 30 km a tile for everything
    /// else (owner, 18 Nov 2026), at which VHF would never leave home's tile. At 1 km a convoy's VHF reaches home from about 20 tiles, 26
    /// with a 10 m mast.
    /// </summary>
    public float metresPerWorldTile = 1000f;
    /// <summary>What a world tile measures for HF (Radio 0.62.0; the owner's card of 28 Nov 2026: HF at the world's own scale, about 30 km a
    /// tile, so a planet is about 40,000 km round), while VHF keeps <see cref="metresPerWorldTile"/>.</summary>
    public float hfMetresPerWorldTile = 30000f;
    /// <summary>The sun's cycle for HF, in game years (the owner's card of 28 Nov 2026: about one cycle in 3 game years; authored).</summary>
    public float hfSolarCycleYears = 3f;
    /// <summary>Where the game's year begins on Earth's, as a fraction from 1 January, for the HF tables' months (agent's choice: Aprimay
    /// opens the northern spring, so day 0 is about 20 March, 0.214).</summary>
    public float hfYearStartFraction = 0.214f;
    /// <summary>What lies past the radio horizon between two tiles, in dB: enough that no VHF or UHF link closes (authored; diffraction
    /// beyond the horizon is not modelled).</summary>
    public float overHorizonLossDb = 200f;
    /// <summary>
    /// Whether high ground between two tiles costs a link signal (Radio 0.41.0; the owner's card of 27 Nov 2026, "Add terrain blocking"):
    /// the hills of the tiles on the way, by the knife-edge rule (Physics.TerrainRule). A rule, never a player's setting; here so a pack
    /// of Defs can switch it off.
    /// </summary>
    public bool terrainBlocksBetweenTiles = true;

    // Calling other factions by radio (Radio 0.53.0; docs/development/radio-comms-console.md). The owner chose the benefits and the
    // downsides by card on 27 Nov 2026; every figure here is the agent's, for the owner to revise.
    /// <summary>A trader caravan asked for over a clean line costs this much goodwill (B2), where the console takes 15.</summary>
    public float radioTraderGoodwillClean = 10f;
    /// <summary>Military aid asked for over a clean line costs this much goodwill (B2), where the console takes 25.</summary>
    public float radioAidGoodwillClean = 20f;
    /// <summary>The share of the console's price that anything a faction sends costs over a clean line (Radio 0.204.0): a supply drop 10 goodwill where the console takes 15, as from 0.54.0.</summary>
    public float radioDispatchCleanShare = 2f / 3f;
    /// <summary>The chance a request over a marginal line is misheard, the goodwill spent (the owner's card: one in four).</summary>
    public float radioMishearChance = 0.25f;
    // Voice by the words that get through (Radio 0.177.0; docs/development/radio-data-links.md, slice 7 part 3), asked only while data links run as clear as
    // the signal is. How many words get through is measured (SpeechRule); these four are authored, for the owner to revise.
    /// <summary>The words of a request that must be right: what, how many, where to. Eight, so that the weakest line mishears about one in four, the
    /// owner's own card for a marginal line.</summary>
    public int requestKeyWords = 8;
    /// <summary>How many times each is said: once, and read back.</summary>
    public int requestTimesSaid = 2;
    /// <summary>The words of a call for help that must be right, said once: three, so that the weakest hop loses about half, as personRelayMishearChance.</summary>
    public int urgentKeyWords = 3;
    /// <summary>How long a request takes to say and answer, in ticks: what is said again on a weak line is a part of this (half a game hour, as Morse's).</summary>
    public int requestTalkTicks = 1250;
    /// <summary>A check-in's goodwill (B5), how often one faction can be checked in with, in days, and the goodwill above which it adds none.</summary>
    public int radioCheckInGoodwill = 2;
    public float radioCheckInDays = 5f;
    public int radioCheckInGoodwillCap = 75;
    /// <summary>The Social experience a check-in gives the one who called.</summary>
    public float radioCheckInSocialXp = 200f;
    /// <summary>Regular calls (Radio 0.138.0, HP2; agent defaults): the days between them, the goodwill one earns, how many hours past its own one
    /// is tried while no band is open, and how many in a row with nobody listening end them.</summary>
    public float skedEveryDays = 3f;
    public int skedGoodwill = 2;
    public int skedTryHours = 3;
    public int skedMissesToEnd = 3;
    /// <summary>The goodwill a far faction's news earns, for the chat, up to the check-in's cap (Radio 0.138.0, HP3; an agent default).</summary>
    public int farNewsGoodwill = 1;
    /// <summary>Calls to hostile factions (Radio 0.138.0, HP4; agent defaults): the chance they agree, and what each point of the caller's negotiation
    /// ability adds; the days before they are asked for the same again, and the hours before another offer to their raiders; the silver peace costs
    /// for each point of goodwill below nought and at least; the silver raiders want for each point of their strength and at least; and the
    /// hours within which a dare brings their raid.</summary>
    public float parleyBaseChance = Phobos.Framework.Rules.ParleyRule.BaseChance;
    public float parleyChancePerNegotiation = Phobos.Framework.Rules.ParleyRule.ChancePerNegotiation;
    public float parleyWaitDays = 5f;
    public float payoffWaitHours = 6f;
    public float peaceSilverPerGoodwill = 20f;
    public int peaceLeastSilver = 500;
    public float payoffSilverPerPoint = Phobos.Framework.Rules.ParleyRule.PayoffPerPoint;
    public int payoffLeastSilver = Phobos.Framework.Rules.ParleyRule.PayoffLeast;
    public IntRange dareHours = new(6, 24);
    /// <summary>The chance each hostile listener ambushes a trader caravan asked for by radio, and the share of ambushes it is lost in.</summary>
    public float radioListenerAmbushChance = 0.25f;
    public float radioAmbushLostShare = 0.5f;
    /// <summary>How many game hours an ally's warning holds a raid back (B4).</summary>
    public float radioRaidWarningHours = 3f;
    /// <summary>A walking caravan's ticks a tile are multiplied by this for the ground (B1): an approximation, the path not walked.</summary>
    public float radioTraderTravelFactor = 1.5f;

    // The cover picture on the world map (Radio 0.42.0). Performance is the mod's first concern: these bound what it costs. All authored.
    /// <summary>The most real time the world picture spends working out tiles in one frame, in milliseconds.</summary>
    public float worldCoverBudgetMsPerFrame = 1.5f;
    /// <summary>The furthest the world picture looks from its site, in tiles, however high the aerials.</summary>
    public int worldCoverMaxTiles = 200;
    /// <summary>Signal to spare, in dB, at which the world picture reaches its brightest colour: less than on a map, as tiles are far apart.</summary>
    public float worldCoverFullScaleDb = 60f;
    /// <summary>How opaque the world picture is over the globe, from 0 to 1.</summary>
    public float worldCoverOpacity = 0.55f;
    /// <summary>The most places the whole network's picture is worked out from, colonies first, then relays (Radio 0.43.0).</summary>
    public int worldCoverMaxPlaces = 24;
    /// <summary>The most hops a relayed call may take (Radio 0.22.0): two relays, three hops (radio-autonomy's lean, agent default).</summary>
    public int maxRelayHops = 3;
    /// <summary>
    /// Radio 0.125.0 (the owner's answer of 1 Dec 2026, "Class breaks ties"): a chain through fixed kit alone is used over one through a
    /// vehicle when its worst hop is within this many dB of the best's [authored: "a few dB"].
    /// </summary>
    public float relayClassTieDb = 3f;
    /// <summary>How many 25 kHz channels a repeater has between tiles (Radio 0.24.0): one pair, in and out, as the relay design leans
    /// (agent default). A relay node can name its own (a relay post's two repeaters).</summary>
    public int repeaterChannels = 2;
    /// <summary>How long a call keeps its place at a relay without being asked about again, in ticks (Radio 0.24.0; agent default: a game
    /// hour, ten times the longest a convoy's reach is kept).</summary>
    public int relayLeaseTicks = 2500;

    // Microwave links (Radio 0.151.0; docs/development/radio-data-links.md, DL22 to DL28). Every figure authored, for the owner to revise.
    /// <summary>The most microwave hops a call or a transfer may take in a row; together they count as one hop of the call's own [authored; the owner's
    /// answer of 3 Dec 2026 was a higher limit for microwave].</summary>
    public int backboneMaxHops = 12;
    /// <summary>Rain in mm an hour for each unit of the game's rain rate, on a microwave link [authored]: 25, the heart of a shower, where
    /// <see cref="radarRainMmPerHourPerRainRate"/> is the whole map's rain evened out.</summary>
    public float backboneRainMmPerRainRate = 25f;
    /// <summary>How much of a hop one shower covers, in km [authored].</summary>
    public float backboneRainCellKm = 10f;
    /// <summary>The laser beside a dish (Radio 0.194.0, RU14) [authored, with figures real ones are near; unverified]: its power in watts, how wide its glass is in
    /// metres, how far its beam spreads in thousandths of a radian, and what aim, glass and shimmering air lose, in dB.</summary>
    public float laserWatts = 1f;
    public float laserGlassMetres = 0.2f;
    public float laserSpreadMilliradians = 0.1f;
    public float laserOtherLossDb = 9f;
    /// <summary>How long two dishes take to find each other, and how long changing a link's band takes, in game hours [authored].</summary>
    public float backboneAimHours = 1f;
    public float backboneRefitHours = 4f;
    /// <summary>The most dishes one relay mast holds [authored].</summary>
    public int backboneDishesPerMast = 4;

    // What the colony's own homes send each other (Radio 0.153.0; docs/development/radio-data-links.md). Every figure authored, for the owner to revise.
    /// <summary>How well a colonist must know a skill to record a lesson in it, and how long that takes, in game hours.</summary>
    public int lessonTeacherLevel = 8;
    public float lessonRecordHours = 4f;
    /// <summary>How well a colonist must know a piece's making to draw it up, and how long that takes, in game hours.</summary>
    public int drawingsMakerLevel = 8;
    public float drawingsHours = 4f;
    /// <summary>How long printing what came as data takes at the desk, in game hours.</summary>
    public float dataPrintHours = 1f;

    // Mail across the planet (Radio 0.188.0; docs/development/radio-mail.md, ML7 to ML11). Every figure authored, for the owner to revise.
    /// <summary>How many places may hold the colony's mail, how many times one piece may be held on one leg, and how many hours a day a station connects by itself.</summary>
    public int mailHolders = 3;
    public int mailMostStops = 3;
    public int mailHours = 4;
    /// <summary>The least goodwill at which a town holds the colony's mail.</summary>
    public int mailHolderGoodwill = 20;
    /// <summary>How much weaker a signal somebody at the desk works mail by, in dB, and how long they sit at it, in game hours.</summary>
    public float mailDeskDb = 3f;
    public float mailDeskHours = 0.6f;
    /// <summary>What a mailbox at a relay mast or a relay post takes.</summary>
    public List<ThingDefCountClass> mailboxCosts = new();

    // A second relay radio at a mast (Radio 0.250.0; docs/development/relay-mast-sharing.md; the owner's decisions of 6 Dec 2026). Prices authored.
    /// <summary>What a second relay radio at a relay mast takes, besides its combiner [authored].</summary>
    public List<ThingDefCountClass> secondRelayRadioCosts = new();
    /// <summary>What the combiner takes that lets two transmitters share one antenna [authored].</summary>
    public List<ThingDefCountClass> combinerCosts = new();
    /// <summary>What a combiner costs every transmitter through it, in dB: Sinclair's TJ2 and TJA2 VHF combiner sheets give 2.9 to 3.5 dB, rounded to 3.</summary>
    public float combinerLossDb = 3f;
    /// <summary>What a tuned cavity combiner takes, fitted by a caravan in place of the plain one (Radio 0.490.0; docs/development/rtg-carried.md) [authored].</summary>
    public List<ThingDefCountClass> cavityCombinerCosts = new();
    /// <summary>
    /// What a cavity combiner costs every transmitter through it, in dB, with no power: about 1 to 1.5 dB for a cavity and isolator combiner on well
    /// spaced channels (KH6CQ's Ham Tip 19 build, 1.5 dB at most a leg; repeater builders' reports), up to 3.5 dB on close channels. 1.5 [a ballpark].
    /// </summary>
    public float cavityCombinerLossDb = 1.5f;
    // A weather station at a relay mast (Radio 0.488.0; docs/development/rtg-carried.md, RC10). Authored, for the owner to revise.
    /// <summary>What an automatic weather station at a mast takes, fitted by a caravan [authored].</summary>
    public List<ThingDefCountClass> mastWeatherStationCosts = new();
    /// <summary>The power it draws from the mast's generators, in watts [authored; small automatic stations draw a few watts, unverified].</summary>
    public float mastWeatherStationWatts = 5f;
    // A radio beacon at a repeater mast (Radio 0.495.0; docs/development/way-finding.md, WF9 and WF10). Authored, for the owner to revise.
    /// <summary>What a radio beacon at a mast takes, fitted by a caravan [authored: 20 steel, 2 components].</summary>
    public List<ThingDefCountClass> mastBeaconCosts = new();
    /// <summary>
    /// What it sends with and draws from the mast's generators, in watts [authored: about a small non-directional beacon's power, unverified].
    /// Its reach is worked out at this power through the mast's own antenna, by the link budget, one way: the mast sends, the radio aboard hears.
    /// </summary>
    public float mastBeaconWatts = 25f;
    /// <summary>How far off a beacon is looked for at all, in tiles, before its link is worked out [authored: well past a mast's reach on the ground].</summary>
    public float mastBeaconSearchTiles = 60f;
    // A listening post at a repeater mast (Radio 0.545.0; docs/development/rtg-carried.md, RC17 to RC20). Authored, for the owner to revise.
    /// <summary>What a listening post with a tall antenna takes, fitted by a caravan [authored: 50 steel, 3 components].</summary>
    public List<ThingDefCountClass> mastListeningTallCosts = new();
    /// <summary>What a listening post with a long HF wire takes, fitted by a caravan [authored: 30 steel, 4 components].</summary>
    public List<ThingDefCountClass> mastListeningWireCosts = new();
    /// <summary>What each of a post's receivers draws from the mast's generators, in watts [authored; unverified].</summary>
    public float mastListeningWatts = 10f;
    /// <summary>How far off a tall antenna looks for a town at all, in tiles [authored: two mountains see each other at about 148].</summary>
    public float mastListeningSearchTiles = 150f;
    /// <summary>At how many hours of the day gone by, evenly spread, a day's look asks whether a wire heard a town [authored]: HF opens and shuts with the hour.</summary>
    public int mastListeningDayLooks = 4;
    /// <summary>How many of a mast's fittings add one component to a service, where masts wear [authored].</summary>
    public int serviceFittingsPerComponent = 2;

    // Along a power line (Radio 0.210.0; docs/development/remote-power.md, RP7 and RP8). Every figure authored, for the owner to revise.
    /// <summary>How fast data goes along a power line, in bits a second, whatever its length.</summary>
    public float lineDataBps = 1200f;
    /// <summary>And along a telephone cable (Radio 0.555.0): one digital telephone channel, 64,000 bits a second.</summary>
    public float cableDataBps = 64000f;
    /// <summary>An old line's hum on HF: how many years one that was seen to stays silent, how much louder it grows each year after, the most it comes to, and the frequency below which a band has all of it.</summary>
    public float lineHumQuietYears = 0.5f;
    public float lineHumDbPerYear = 3f;
    public float lineHumMostDb = 12f;
    public float lineHumWholeBelowMHz = 10f;

    // Your own people report (Radio 0.189.0; docs/development/radio-mail.md, slice 3). Every figure authored, for the owner to revise.
    /// <summary>How long a silence lasts before somebody away is overdue.</summary>
    public OverdueFigures overdue = new();
    /// <summary>The places one trail keeps: at one an hour while it moves, some days of driving.</summary>
    public int trailPlaces = 96;
    /// <summary>The fewest days between two letters that people away write home, whoever writes; and between two from the same person.</summary>
    public float roadLetterEveryDays = 3f;
    public float roadLetterPersonDays = 8f;
    /// <summary>How long writing two code books alike takes at a desk, in game hours (Radio 0.197.0).</summary>
    public float codeBookHours = 4f;
    /// <summary>The chance, each evening hour at rest, that somebody sits down to write once it is time for one.</summary>
    public float roadLetterChance = 0.3f;
    /// <summary>The stores another home counts in its reports, with the least it would like to have of each.</summary>
    public List<StoresWatched> storesWatched = new();
    /// <summary>The days of food under which a home says so.</summary>
    public float storesFoodDays = 8f;
    /// <summary>How long a far doctor's written advice on one patient counts, in days, and the share of the gap between carer and doctor it closes.</summary>
    public float mailedAdviceDays = 3f;
    public double mailedAdviceShare = 0.5;

    // The world writes (Radio 0.196.0; docs/development/radio-mail.md, slice 5). Every figure authored, for the owner to revise.
    /// <summary>How many days pass, taken over a long time, between two letters from towns, and between two from strangers.</summary>
    public float worldTownDays = 6f;
    public float worldStrangerDays = 9f;
    /// <summary>The chance that a faction the colony has done a favour writes to say thank you.</summary>
    public float worldThanksChance = 0.35f;

    // Joint research with towns (Radio 0.160.0; docs/development/radio-data-links.md, "Joint research: the figures"). Every figure authored, for the owner to revise.
    /// <summary>What each side does, how big a round is, how long it takes and what is asked back.</summary>
    public Phobos.Framework.Rules.JointWorkFigures jointWork = new();
    /// <summary>How a project with no pin finds its field: each kind of evidence's vote (Radio 0.473.0, DL89).</summary>
    public Phobos.Framework.Rules.JointFieldVoteFigures jointFieldVotes = new();
    /// <summary>The least goodwill at which a faction's towns take a project up with the colony, and what finishing one together gives.</summary>
    public int jointResearchGoodwillLeast = 10;
    public int jointResearchGoodwill = 6;
    /// <summary>What turning down something a town asked for in return costs (Radio 0.165.0).</summary>
    public int jointAskRefusedGoodwill = 3;
    /// <summary>The days from one town's own letter to the next one's, whichever town it is (Radio 0.171.0); what helping them gives; and what it costs when they close a file.</summary>
    public FloatRange jointWritesDays = new(12f, 24f);
    public int jointFavourGoodwill = 4;
    public int jointQuietGoodwill = 3;
    /// <summary>The research net (Radio 0.176.0, DL77): the hour of each colony's evening it is on (below nought for never) and the days from one to the next; how many towns
    /// are listened for besides those already reached, and how many are heard at most; how often a town asks for somebody to work with; and what listening teaches of research.</summary>
    public int jointNetHour = 21;
    public int jointNetEveryDays = 7;
    public int jointNetTried = 24;
    public int jointNetMostTowns = 7;
    public float jointNetCallChance = 0.6f;
    public float jointNetLearning = 200f;
    /// <summary>How far away a town may be, in tiles, to be listed for papers taken there by road (Radio 0.168.0).</summary>
    public float jointRoadTiles = 60f;
    /// <summary>The highest tech level of project a town with no radio helps with in the fields it is good at; in any other, its own level.</summary>
    public RimWorld.TechLevel jointElderMostTech = RimWorld.TechLevel.Industrial;
    /// <summary>The part of its usual share a town adds to a project above every town in the world, when it is among the best there are and stretches to help
    /// (Radio 0.382.0; an agent default, the owner's "cap, but slower").</summary>
    public float jointBeyondShare = 0.5f;
    /// <summary>What a visitor learns of research in each hour of reading papers out, or notes home.</summary>
    public float jointVisitorLearning = 100f;
    /// <summary>The hours a day somebody is taken to be at the bench, for what a project would gain.</summary>
    public float jointBenchHoursADay = 8f;
    /// <summary>How near papers must be to go in a folder at once, in cells; those farther off are brought.</summary>
    public float paperReachCells = 3f;

    // Margin bands, in dB, above which each outcome starts.
    public float marginalDb = 0f;
    public float workableDb = 6f;
    public float cleanDb = 15f;

    // What a roof over an antenna costs, in dB, by roof kind.
    public float roofConstructedLossDb = 6f;
    public float roofThinNaturalLossDb = 20f;
    public float roofThickLossDb = 60f;

    // Obstructions on the line between two antennas.
    public float rockLossDb = 30f;
    public float defaultStuffLossDb = 10f;
    /// <summary>A wall only blocks where the straight line between the antennas is below this height.</summary>
    public float wallHeightMetres = 2.5f;

    /// <summary>
    /// The width of one channel, in Hz: 25 kHz, as on a trunked radio system (the owner, 24 Nov 2026). A mode takes as many as its
    /// bandwidth needs, rounded up (Radio 0.7.0). A band may name its own (<see cref="BandDef.channelWidthHz"/>: HF's 3 kHz, Radio 0.86.0).
    /// <para>The ledger counts every kind's uses at this width. On an HF station each use goes in the station's own SSB or Morse, which
    /// fits one 3 kHz channel, so it takes one channel there too: the same count, which <c>ChannelsTests</c> holds.</para>
    /// </summary>
    public float channelWidthHz = 25000f;

    /// <summary>
    /// The station extras (Radio 0.89.0; docs/development/radio-hf-upgrades.md, all authored): what an operator's ear shifts Morse and SSB
    /// voice at most, in dB; what weak-signal digital needs more without its clock synced, in dB; and RF in the radio room, from this many
    /// watts sent into an antenna whose feed is within this many cells of the station.
    /// </summary>
    public float operatorEarDb = 3f;
    public float unsyncedDigitalDb = 3f;
    public float rfInShackWatts = 100f;
    public float rfInShackCells = 10f;
    /// <summary>TVI (Radio 0.110.0; docs/development/radio-hf-upgrades.md, slice G, authored): from this many watts sent, a television within
    /// this many cells of the antenna is spoilt.</summary>
    public float tviWatts = 100f;
    public float tviCells = 15f;

    /// <summary>
    /// How many vehicles one colonist at a station can drive at once (Radio 0.12.0; docs/development/autonomous-vehicles.md: an agent
    /// default). A station takes one operator, so this is also how many vehicles one station drives.
    /// </summary>
    public int vehiclesPerOperator = 2;

    // Noise sources without a radius of their own reach as far as their level carries them: RadioMachineNoiseDef (Radio 0.115.0).
    /// <summary>
    /// Where a source's noise starts to fade, as a fraction of its radius; it reaches nothing at the radius (the owner's choice of a
    /// taper, 23 Nov 2026). 1 keeps the old hard edge. Authored.
    /// </summary>
    public float noiseFadeStartFraction = 0.67f;
    /// <summary>
    /// How far jamming must raise a receiver's floor, in dB over what it hears anyway, to be called the reason a link is held back (Radio
    /// 0.45.0, EW1): the plain reason, the lost-link letter. The same 6 dB the plain reason already uses for local noise. Authored.
    /// </summary>
    public float jammingRaisesFloorDb = 6f;
    /// <summary>
    /// A call sent off the map by another mod's building (Radio 0.46.0; docs/development/electronic-warfare.md, EW18: The Dead Man's
    /// Switch's reinforcement and fire support uplinks). Its band and mode, and how strong the far end's reply arrives: jamming at the
    /// building that drowns the reply stops the call. All authored: a data link on VHF, its reply arriving at -90 dBm (a long link,
    /// well above a quiet floor of about -125 dBm), heard through a 0 dBi antenna and an 8 dB noise figure.
    /// </summary>
    public BandDef? callOutBand;
    public ModeDef? callOutMode;
    public float callOutReplyDbm = -90f;
    public float callOutNoiseFigureDb = 8f;
    /// <summary>
    /// The radio jamming pod for any aircraft (Radio 0.75.0; docs/development/electronic-warfare.md, EW10), all authored: the watts it sends
    /// out, the frequencies it covers (30 to 512 MHz: VHF and UHF, never HF, as a pod's aerial is far too short for HF's wavelengths), and the
    /// grid its place is rounded to over a map, in cells, so a pod crossing the map changes the noise picture only at each grid line.
    /// </summary>
    public float jamPodRadiatedWatts = 150f;
    public List<FloatRange> jamPodMHz = new();
    public int jamPodGridCells = 8;
    /// <summary>How often the jammers in flight over the world map are read again, in ticks (Radio 0.75.0, EW3; authored).</summary>
    public int worldJammerRefreshTicks = 250;
    /// <summary>
    /// Allies resent our jamming (slice 14 of the 6 Dec 2026 round), all authored [A]: how far a jammer's noise reaches a town's VHF and UHF radios,
    /// in world tiles (about the horizon: the neighbouring tiles), and its HF radios, by the sky; the hours a town is drowned before its faction is
    /// warned of; the hours after that for each point of goodwill lost; and the goodwill it never falls below.
    /// </summary>
    public float jammerAlliesNearTiles = 1.5f;
    public float jammerAlliesHfTiles = 8f;
    public int jammerAlliesWarnHours = 6;
    public int jammerAlliesHoursPerGoodwill = 6;
    public int jammerAlliesGoodwillFloor = 0;
    /// <summary>
    /// Other factions find our jammers (Radio 0.327.0, slice 21; JammerHunters), all authored [A]: the watts at which a jammer adds one hour to the
    /// trail each hour it sends, and the least and most it adds; how much the trail cools in a silent hour; the trail at which they have a bearing
    /// (a warning) and a fix; how many days they know its place after a fix; and the least technology a faction listens with.
    /// </summary>
    public float jammerFoundReferenceWatts = 400f;
    public float jammerFoundLeast = 0.5f;
    public float jammerFoundMost = 3f;
    public float jammerFoundCoolPerHour = 0.5f;
    public float jammerFoundBearingHours = 6f;
    public float jammerFoundFixHours = 18f;
    public float jammerFoundKnownDays = 5f;
    public RimWorld.TechLevel jammerFoundLeastTech = RimWorld.TechLevel.Industrial;
    /// <summary>
    /// Our radars and stations found too (Radio 0.336.0; RD17), all authored [A]: the least a radar or station adds to the trail in an hour it sends
    /// (lower than a jammer's, so a quiet station is found slowly); a radar's duty, the share of its peak watts it sends on average; the share of an
    /// hour a station talks; and a radar's short bursts, on for the first ticks of each period.
    /// </summary>
    public float emitterFoundLeast = 0.1f;
    public float radarFoundDuty = 0.002f;
    public float stationFoundTalkShare = 0.15f;
    public int radarBurstOnTicks = 250;
    public int radarBurstEveryTicks = 2500;
    /// <summary>
    /// Places in a band and the spot jammer (slice 18 of the 6 Dec 2026 round; JAM3, JAM8 and JAM9 in docs/development/radio-jammers.md), all
    /// authored [A]: how many places a net may sit at across a band; how far below a slice's density its spill outside it lies, in dB; the
    /// widths a spot may take, in Hz (0: one channel of its band), never wider than the band; how near a pirate or propaganda station's town
    /// must be for it to broadcast on VHF, in tiles, and the HF bands a farther one picks from (evening bands, as it broadcasts in the evening).
    /// </summary>
    public int netPlaces = 16;
    public float spotSpillDb = 40f;
    public List<float> spotWidthsHz = new();
    public float pirateVhfTiles = 6f;
    public List<BandDef> pirateHfBands = new();
    /// <summary>
    /// Frequency hopping (Radio 0.328.0; EW23), authored [A]: the technology from which every pirate or propaganda station hops across its band, and
    /// the share of factions one step below it whose stations hop too (seeded per faction).
    /// </summary>
    public RimWorld.TechLevel pirateHopTech = RimWorld.TechLevel.Spacer;
    public float pirateHopShareBelow = 0.34f;
    /// <summary>Our own stations hopping (Radio 0.338.0; EW23): what a hopping station's loudness to other factions' direction finders is multiplied by [A].</summary>
    public float hopFoundFactor = 0.5f;

    // The coverage overlay (Radio 0.2.0). Performance is the mod's first concern: these bound what it costs.
    /// <summary>Signal to spare, in dB, at which the overlay reaches its brightest colour. Authored from the mock-up's open ground.</summary>
    public float coverageFullScaleDb = 130f;
    /// <summary>The most real time the overlay spends working out cells in one frame, in milliseconds. Authored; measure and tune.</summary>
    public float coverageBudgetMsPerFrame = 1.5f;
    /// <summary>
    /// The most real time the overlay spends a frame finishing the last picture shown after its station or antenna is deselected, in
    /// milliseconds (Radio 0.44.1). Smaller than while shown, as the player is looking at something else. Authored; measure and tune.
    /// </summary>
    public float coverageBackgroundBudgetMsPerFrame = 0.5f;
    /// <summary>The first, quick pass works out one cell per square block this many cells wide and paints the block. Authored.</summary>
    public int coverageCoarseBlockCells = 4;
    /// <summary>How opaque the overlay is over the map, from 0 to 1. Authored.</summary>
    public float coverageOpacity = 0.45f;

    // Keeping to radio cover (Radio 0.14.0; autonomous-vehicles.md, step 8), worked out by the Vehicle Framework tie-in. Performance first:
    // these bound what it costs. All authored; measure and tune.
    /// <summary>The most real time the cover map spends in one tick, in milliseconds.</summary>
    public float remoteCoverBudgetMsPerTick = 0.5f;
    /// <summary>The cover map is worked out only while a vehicle on the map was asked to be driven from afar within this many ticks.</summary>
    public int remoteCoverWantedTicks = 1000;
    /// <summary>How often the cover map looks for a change it must be worked out again for, in ticks.</summary>
    public int remoteCoverLookTicks = 250;

    /// <summary>How often links are recomputed. A pawn walks about four cells in 60 ticks.</summary>
    public int recomputeIntervalTicks = 60;

    /// <summary>
    /// The longest the net spends a tick working out kept links again whose ends have moved or changed, in milliseconds (Radio 0.481.0, N2;
    /// authored: about what the whole net cost a tick on the owner's colony of 15 Dec 2026, so a busy colony is never worse off). A link to a radio
    /// the net has never worked out is always done at once, outside this. Since the fault-read of 16 Dec 2026 (F1) it is the most in any one tick, for
    /// every map together, and <see cref="netBudgetMsPerSecond"/> the most in a second.
    /// </summary>
    public float netBudgetMsPerTick = 0.5f;

    /// <summary>
    /// The most the nets of every map spend together on those links in a game second, in milliseconds (fault-read 16 Dec 2026, F1; an agent default:
    /// a sixth of what the net cost on the owner's colony that day). <see cref="netBudgetMsPerTick"/> is then the most in any one tick. A queue that
    /// outgrows it waits longer, oldest first, and shows in a recording as <c>radio.net.waiting</c>.
    /// </summary>
    public float netBudgetMsPerSecond = 5f;

    /// <summary>
    /// The longest an hour's search for open orbit bounces goes on in one tick, in milliseconds (Radio 0.579.0; an agent default, for the owner to
    /// revise: the net's own most a tick). A home's first search is done at once whatever this says. On the owner's world of 28 Dec 2026 a whole
    /// search took 233 ms, so at this figure it is spread over about 470 ticks, a fifth of the game hour its answer stands for
    /// (<see cref="Services.RadioEme"/>).
    /// </summary>
    public float bounceBudgetMsPerTick = 0.5f;

    /// <summary>How far a moving radio may go before its link is worked out again, as a share of the link's length (fault-read 16 Dec 2026, F1;
    /// authored): a fifth, which changes the path loss by under 2 dB (<see cref="Physics.KeptLinkRule"/>).</summary>
    public float netWalkerSlackShare = 0.2f;

    /// <summary>How far, beyond what a move could change, a moving radio's margin must sit from a threshold for its link to be kept, in dB
    /// (fault-read 16 Dec 2026, F1; authored).</summary>
    public float netEdgeDb = 1f;

    /// <summary>How many rounds a kept link may stand before it is worked out again whatever happens (Radio 0.481.0, N1; authored): what catches a door
    /// swinging open, HF opening by day, or anything else the link's fingerprint does not hold.</summary>
    public int netMostKeptRounds = 10;

    // Advice by radio (Radio 0.23.0; docs/development/radio-advice-and-relays.md). The shares are the owner's card of 26 Nov 2026 ("Half");
    // the rest are agent defaults, authored, for the owner to revise.
    /// <summary>The share of the skill gap a call closes on a workable or clean link: half (the owner's card).</summary>
    public float adviceShareSolid = 0.5f;
    /// <summary>The share on a marginal link: a quarter (the owner's card).</summary>
    public float adviceShareMarginal = 0.25f;
    /// <summary>Work speed while talked through, every step spoken: about 30% longer (agent default).</summary>
    public float adviceWorkSpeedFactor = 0.77f;
    /// <summary>How often colonists' work is looked at for a call to open or end, in ticks (agent default; a tend takes several hundred).</summary>
    public int adviceLookTicks = 60;
    /// <summary>How long a colonist no adviser was found for waits before the next search, in ticks (agent default).</summary>
    public int adviceRetryTicks = 250;
    /// <summary>How long an offer of help found for an act with no job is kept before it is looked for again, in ticks (agent default).</summary>
    public int adviceOfferKeepTicks = 250;

    // The Elmer and another faction's doctor (Radio 0.26.0; the owner's cards of 27 Nov 2026). The learning factor, the Social to the adviser,
    // the ally's day and the goodwill model are the owner's; the figures marked agent default are authored, for the owner to revise.
    /// <summary>How much faster a carer learns the skill while talked through: half again (the owner's card).</summary>
    public float adviceLearnFactor = 1.5f;
    /// <summary>Social experience the adviser gains a tick on a call, "a little" (the owner's card): half what a crafter gains at a bench
    /// (agent default; the game gives 0.1 a tick of work at 1x).</summary>
    public float adviceTeachSocialPerTick = 0.05f;
    /// <summary>A faction's doctor's Medicine by how advanced it is (agent defaults): industrial, spacer, ultra and beyond. None before
    /// industry: no radio.</summary>
    public int factionDoctorIndustrial = 10;
    public int factionDoctorSpacer = 14;
    public int factionDoctorUltra = 16;
    /// <summary>An ally opens a new call at most once a day (the owner's card), in ticks.</summary>
    public int factionAllyEveryTicks = 60000;
    /// <summary>Goodwill a neutral faction asks for a new call (agent default; the owner's card: "a small goodwill cost").</summary>
    public int factionNeutralGoodwillCost = 3;
    /// <summary>A neutral faction never takes goodwill below this for its doctor (agent default), so the help never turns it hostile.</summary>
    public int factionGoodwillFloor = 0;
    /// <summary>A call stays open this long after its last use, so a convoy's tends an hour apart are one call (agent default), in ticks.</summary>
    public int factionCallWindowTicks = 2500;
    /// <summary>How long a search for a faction's settlement in reach is kept, for a map or a convoy (agent default), in ticks.</summary>
    public int factionReachKeepTicks = 2500;
    /// <summary>Settlements further than this in tiles are not looked at by VHF, UHF and relays (agent default): past three hops of the best
    /// masts.</summary>
    public int factionSearchTiles = 100;
    /// <summary>The same from an aircraft in flight, at most (Radio 0.139.0): it looks as far as its own radio horizon, which is hundreds of tiles.</summary>
    public int factionSearchAirTiles = 400;
    /// <summary>And of each faction only this many of the nearest settlements, from the air (Radio 0.139.0).</summary>
    public int factionSearchAirTowns = 3;
    /// <summary>A town's antenna for a call through a satellite, in dBi (Radio 0.139.0): a small beam its operator points by hand [authored].</summary>
    public float townSatelliteGainDbi = 12f;
    /// <summary>How far HF looks for a settlement, in tiles, straight and through no relay (Radio 0.137.0; the owner's card of 2 Dec 2026,
    /// "Everything planet-wide"): 0 for the whole planet.</summary>
    public int hfSearchTiles = 0;
    /// <summary>How often one more faction's reach is worked out afresh for a home with stations, in ticks (Radio 0.137.0, agent default): so every
    /// faction is fresh within the hour a reach is kept, and no single moment works them all out.</summary>
    public int factionReachStepTicks = 200;
    /// <summary>
    /// The longest that round goes on in one tick, in milliseconds (Radio 0.580.0; an agent default, for the owner to revise: the same as
    /// <see cref="bounceBudgetMsPerTick"/>). One faction's reach took 74 ms at the longest on the owner's world of 28 Dec 2026, so at this figure it
    /// is spread over about 150 ticks, inside the <see cref="factionReachStepTicks"/> before the next faction's turn. The search near home through
    /// the repeaters is one piece and may take longer than this; a reach somebody asks for that nobody holds is still worked out at once
    /// (<see cref="Services.FactionDoctors"/>).
    /// </summary>
    public float factionReachBudgetMsPerTick = 0.5f;
    /// <summary>How long a call keeps a beam antenna turned to whoever it is to, in ticks (Radio 0.137.0, agent default: a game hour).</summary>
    public int callBeamTicks = 2500;
    /// <summary>How long a call by Morse takes to key and copy before the other side has answered, in ticks (Radio 0.137.0, agent default, authored:
    /// half a game hour; speech is at once).</summary>
    public int morseCallTicks = 1250;
    /// <summary>How many beacons the planet's chain keeps (Radio 0.112.0): the NCDXF/IARU project's schedule lists 18 (ncdxf.org, read 30 Nov
    /// 2026); fewer where fewer towns keep a radio.</summary>
    public int beaconChainCount = 18;

    // A radio friend (Radio 0.29.0; the owner's card of 27 Nov 2026: "Mood, and a little goodwill"). Every figure an agent default, authored.
    /// <summary>Hours of chat before a new friend is a friend, and before a friend is a close friend.</summary>
    public float friendHours = 10f;
    public float friendCloseHours = 30f;
    /// <summary>Goodwill a chat of at least <see cref="friendGoodwillChatTicks"/> gives the friend's faction, at most
    /// <see cref="friendGoodwillPerQuadrum"/> times a quadrum for each faction.</summary>
    public int friendGoodwill = 1;
    public int friendGoodwillChatTicks = 2500;
    public int friendGoodwillPerQuadrum = 3;

    /// <summary>School of the Air (Radio 0.31.0): a radio lesson teaches at this share of the game's lesson rate, not being face to face
    /// (agent default, authored).</summary>
    public float schoolLessonFactor = 0.75f;
    /// <summary>A lesson with the teacher beside the child at the desk (Radio 0.56.0; the owner's answer of 28 Nov 2026, "The full lesson rate"):
    /// the game's own lesson rate, face to face.</summary>
    public float schoolInPersonFactor = 1f;
    /// <summary>Radio work in a ham shack (Radio 0.68.0; the owner's card of 28 Nov 2026: a room role with a work bonus): how much faster a
    /// lesson, a neighbour's call and work under advice go there (authored).</summary>
    public float hamShackWorkFactor = 1.1f;
    /// <summary>How impressive a ham shack must be before radio operators enjoy it (authored; the game's own scale, 30 "decent").</summary>
    public float hamShackMoodImpressiveness = 30f;

    // Neighbours ask for yours (Radio 0.32.0; the owner's card of 27 Nov 2026: "Goodwill, now and then"). The goodwill is the card's figure;
    // the rest are agent defaults, authored.
    /// <summary>Days between neighbours' calls on average, across every faction.</summary>
    public float neighbourMtbDays = 15f;
    /// <summary>The least Medicine or Construction a colonist they ask for has.</summary>
    public int neighbourMinSkill = 6;
    /// <summary>Goodwill a call done in full earns (the owner's card).</summary>
    public int neighbourGoodwill = 5;
    /// <summary>How long the call lasts, and how long an unanswered request waits, in ticks.</summary>
    public int neighbourCallTicks = 2500;
    public int neighbourExpiryTicks = 15000;
    /// <summary>Experience a tick in the skill asked for: half an adviser's Social rate.</summary>
    public float neighbourSkillXpPerTick = 0.025f;

    // Life on the air (Radio 0.63.0; docs/development/radio-life-on-the-air.md, slice 1). "Lone workers chat often" is the owner's card of
    // 28 Nov 2026; every figure is an agent default, authored, for the owner to revise.
    /// <summary>How often the talk pass looks, in ticks, and how many colonists of a map it looks at each time (the record's budget).</summary>
    public int talkLookTicks = 250;
    public int talkPeoplePerLook = 8;
    /// <summary>Hours between chats on average: for someone working alone, and for someone with others near.</summary>
    public float talkChatGapLoneHours = 3f;
    public float talkChatGapHours = 12f;
    /// <summary>Nobody else within this many cells: a lone worker. Two people closer than the second figure talk face to face, not by radio.</summary>
    public int talkLoneCells = 12;
    public int talkMinCells = 15;
    /// <summary>The least opinion either may have of the other for a chat; the opinion a friend has, for an evening call.</summary>
    public int talkFloorOpinion = -20;
    public int talkFriendOpinion = 20;
    /// <summary>Recreation a chat gives each who is short of it (a tenth of a full bar is 0.1).</summary>
    public float talkChatJoy = 0.02f;
    /// <summary>How long each kind of over lasts, in ticks, and each speaker's turn within it.</summary>
    public int talkChatTicks = 300;
    public int talkEveningCallTicks = 1250;
    public int talkCompanyTicks = 2500;
    public int talkTurnTicks = 60;
    /// <summary>The evening hours for calls to colonists away, and the night hours for company on the radio (the map's own hours).</summary>
    public int talkEveningFrom = 19;
    public int talkEveningTo = 21;
    public int talkNightFrom = 22;
    public int talkNightTo = 6;
    /// <summary>Ticks between two nights' company for one colonist (half a day).</summary>
    public int talkCompanyGapTicks = 30000;

    // Radio watch (Radio 0.73.0, slice 2; moved here from RadioWatch's constants in 0.76.0). Authored, for the owner to revise.
    /// <summary>Hours after a missed neighbour's call before they try once more.</summary>
    public float watchRetryHours = 3f;
    /// <summary>One stint of radio watch at the desk, in ticks (an hour), before the colonist looks again at what else needs them.</summary>
    public int watchStintTicks = 2500;
    /// <summary>The hour of the map's day the standing order to ask a trader in is looked at.</summary>
    public int watchTraderHour = 10;

    // Acting on what is heard (Radio 0.76.0; docs/development/radio-life-on-the-air.md, slice 3). Every figure authored, for the owner to revise.
    /// <summary>How often the urgent look runs, in ticks (calls for help, sightings).</summary>
    public int urgentLookTicks = 250;
    /// <summary>How long an urgent over lasts, in ticks: a call for help or a sighting report.</summary>
    public int urgentOverTicks = 600;
    /// <summary>A bleed rate (blood a day, as the game counts it) at or over which a colonist alone calls for help.</summary>
    public float helpBleedRate = 0.3f;
    /// <summary>Hurt within this many ticks: under attack.</summary>
    public int helpHurtTicks = 250;
    /// <summary>Ticks before a call for help that was missed or never got a channel is tried again, if the trouble lasts (an hour).</summary>
    public int helpRetryTicks = 2500;
    /// <summary>How far a colonist sees a threat to report it, in cells, and how many of a group's members are looked at.</summary>
    public int sightCells = 40;
    public int sightMembersLooked = 30;
    /// <summary>How long a colonist stays under cover after a sighting, in ticks (an hour), and how many regions they search for a room.</summary>
    public int coverTicks = 2500;
    public int coverRegions = 200;
    /// <summary>Hours on the air that earn a colonist a callsign of their own (the Framework's "regular" figure).</summary>
    public float operatorCallsignHours = 12f;
    /// <summary>What the chance of mishearing a faint chat falls towards with many hours on the air (40% of the rules' figure).</summary>
    public float practisedMishearFactor = 0.4f;
    /// <summary>The chance an abrasive colonist's chat on a clear link still ends in a slight.</summary>
    public float abrasiveSlightChance = 0.2f;

    // The network (Radio 0.82.0 and 0.83.0; docs/development/radio-life-on-the-air.md, slice 5). Every figure authored, for the owner to revise.
    /// <summary>The hours of a colony's own day the roll call is made (RN3: the row's 08:00 and 20:00).</summary>
    public int rollCallMorningHour = 8;
    public int rollCallEveningHour = 20;
    /// <summary>The goodwill an ally loses when its check-in at the roll call goes unanswered, at most once a check-in wait.</summary>
    public int checkInMissedGoodwill = 1;
    /// <summary>The set people on the move carry, as one figure (EW17's least form): raiders' nets and other travellers on the road channel.</summary>
    public ThingDef? fieldSet;
    /// <summary>How far out, in tiles, an approaching raid's net is heard from, along the way it comes (RN30).</summary>
    public float overheardRaidTiles = 3f;
    /// <summary>How long an overheard raid is held, in game hours (RN30).</summary>
    public float overheardRaidHours = 2f;
    /// <summary>How long raiders on foot are warned of, at most, by each source that knows of them (Radio 0.546.0; docs/development/raid-warnings.md, RH18), in game hours
    /// [the owner's card rh-balance, "Yes, these hours"]: a friend whose town they pass, within so many tiles; our radios at home on a good line; a listening post;
    /// a radar at home that tells people from the ground; our own people beside their way; and travellers.</summary>
    public float raidFriendTiles = 8f;
    public float raidFriendMostHours = 6f, raidRadioMostHours = 6f, raidPostMostHours = 12f, raidFootRadarMostHours = 4f, raidPicketMostHours = 6f, wordOfMouthRaidHours = 1.5f;
    /// <summary>How far out, in tiles, a trader caravan's call ahead comes from, towards its faction's nearest town (NR9, Radio 0.339.0) [A].</summary>
    public float traderCallTiles = 3f;
    /// <summary>How many game hours before it comes a trader caravan calls ahead, and so how long a storyteller's caravan is held (NR9) [A].</summary>
    public float traderCallHours = 3f;
    /// <summary>How often a trader's call says it wants some goods (NR9 1b) [A].</summary>
    public float traderWantsChance = 0.6f;
    /// <summary>The most different goods it asks for (1b) [A].</summary>
    public int traderWantsMost = 3;
    /// <summary>The chance each wanted good is something the colony makes, not any good (1b) [A].</summary>
    public float traderWantsMadeShare = 0.5f;
    /// <summary>How much more they pay for wanted goods, as a factor, capped at their own selling price (1b) [A].</summary>
    public float traderWantsFactor = 1.25f;
    /// <summary>How long, in game hours after they come, the better price lasts (1b, MD3) [A].</summary>
    public float traderVisitHours = 48f;
    /// <summary>How often a trader's call says someone is hurt on the road (1c) [A].</summary>
    public float traderHelpChance = 0.25f;
    /// <summary>Goodwill when someone hurt on the road is seen to (1c) [A].</summary>
    public int traderHelpGoodwill = 4;
    /// <summary>MD3 production orders (Radio 0.340.0) [A]: what an order is worth in silver at market, least and most.</summary>
    public float townOrderWorthLeast = 400f, townOrderWorthMost = 900f;
    /// <summary>MD3 [A]: days the town gives to make and deliver it, least and most.</summary>
    public int townOrderDaysLeast = 8, townOrderDaysMost = 14;
    /// <summary>MD3 [A]: the quote for goods brought, as a factor of their market value; and how much more their collecting caravan pays in the trade window.</summary>
    public float townOrderFactor = 1.3f, townOrderCollectFactor = 1.4f;
    /// <summary>MD3 [A]: goodwill lost for an order accepted and missed.</summary>
    public int townOrderBrokenGoodwill = 8;
    /// <summary>MD3 [A]: the chance an order is for something the colony makes (the owner's card: made goods first).</summary>
    public float townOrderMadeShare = 0.75f;
    /// <summary>MD17 ordering goods from towns (Radio 0.341.0) [A]: their caravan's delivery charge in silver a tile, and the least it charges.</summary>
    public float townGoodsCaravanPerTile = 2f;
    public int townGoodsChargeLeast = 20;
    /// <summary>MD17 [A]: days a town holds goods for the colony to collect; for a town that trusts the colony by letter (MA14).</summary>
    public int townGoodsHoldDays = 15, townGoodsHoldTrustedDays = 30;
    /// <summary>MD17 [A]: goodwill lost when goods held for collection are not collected.</summary>
    public int townGoodsMissedGoodwill = 2;
    /// <summary>MD17 #2, their truck (Radio 0.343.0) [A]: its delivery charge in silver a tile (the least is <see cref="townGoodsChargeLeast"/>), and its time as a share of their caravan's.</summary>
    public float townGoodsTruckPerTile = 4f, townGoodsTruckTimeShare = 0.5f;
    /// <summary>MD17 #2 [A]: the longest their truck waits at the colony for its goods to be bought, in game hours.</summary>
    public float townGoodsTruckStayHours = 12f;
    /// <summary>Traffic on the ground (Radio 0.350.0; living region LR32 to LR34) [A]: parties at once by the setting; how near a home a town must be,
    /// in tiles; the farthest trip; how near the colony's people see one pass, and a home's radar sees one.</summary>
    public int groundTrafficFew = 3, groundTrafficSome = 6, groundTrafficMany = 12;
    public float groundTrafficRegionTiles = 30f, groundTrafficTripTiles = 25f, groundTrafficSeenTiles = 1f, groundTrafficRadarTiles = 3f;
    /// <summary>Habits and absences (Radio 0.351.0; LR36) [A]: days between a town's runs; times found before the colony knows a run; how long a run goes on, in days;
    /// days an ended one is kept; the raid losses a town still feels (as its pane counts them) that keep it home. Since world industry's slice 2, piece 5, a run's
    /// length in days is used only for a run with no deal behind it (one from a deal lasts while the deal does), chosen in it by the run's seed.</summary>
    public int groundTrafficRouteEveryDays = 7, groundTrafficRouteKnownAfter = 2, groundTrafficRouteKeepDays = 15;
    public IntRange groundTrafficRouteDays = new(30, 60);
    public float groundTrafficHurtFelt = 0.5f;
    /// <summary>Retired by world industry's slice 2, piece 5 (the owner's card <c>wi2-route-dice</c>): a run misses a week only for a real cause now, never by
    /// chance. Read by nothing; kept so a patch of another mod's that sets it still loads, until the next version that raises the first number.</summary>
    [System.Obsolete("Retired in Signals and Society 0.531.0: a run misses a week only for a real cause. Read by nothing.")]
    public float groundTrafficRouteMissChance = 0.05f;
    /// <summary>Meeting them (Radio 0.354.0; LR37) [A]: goodwill each ally of an attacked party's faction loses with the colony when it hears.</summary>
    public int groundTrafficFriendsGoodwill = 10;
    /// <summary>Traffic at sea (Radio 0.397.0; living region LR39 to LR41) [A]: coasters at once by their own setting; how near a home a port must be,
    /// in tiles; the farthest trip; how near a home on the coast or a caravan sees one; their pace as a share of a walking caravan's.</summary>
    public int seaTrafficFew = 2, seaTrafficSome = 4, seaTrafficMany = 8;
    public float seaTrafficRegionTiles = 30f, seaTrafficTripTiles = 25f, seaTrafficSeenTiles = 1f, seaTrafficPace = 2f;
    /// <summary>Sea forecasts sent to ships (Radio 0.464.0; living region LR52) [A]: hours between a coast station's sendings (each NAVTEX station has a slot every
    /// four hours: the IMO's NAVTEX Manual, section 5.2.5), and the farthest port a home tells, in tiles (past it the link sum would fail anyway; this spares the sums).</summary>
    public int seaForecastHours = 4;
    public float seaForecastFarthestTiles = 70f;
    /// <summary>MD17 #3, rescue on the road (Radio 0.349.0) [A]: hours the couriers hold out; days the place stays after; the share of the goods
    /// left there then; goodwill for saving them; their number by caravan and by truck; the attackers' strength as a share of the home's raid points.</summary>
    public float townGoodsRescueHours = 6f, townGoodsLateDays = 3f, townGoodsLateShare = 0.5f, townGoodsRescuePoints = 0.6f;
    public int townGoodsRescueGoodwill = 5, townGoodsCaravanCouriers = 3, townGoodsTruckCouriers = 2;
    /// <summary>MD17 #4, a market that remembers (Radio 0.345.0) [A]: days an order's goods are remembered; the share of a good's stock orders must take to leave a town short of it.</summary>
    public float marketMemoryDays = 15f, marketShortShare = 0.75f;
    /// <summary>MD17 #4 [A]: how near a town must be, in tiles, to sell dearer what its neighbour is short of; the rise for each short neighbour, and the most.</summary>
    public float marketNeighbourTiles = 10f, marketNeighbourRise = 0.1f, marketNeighbourRiseMost = 0.2f;
    /// <summary>MD17 #4 [A]: deals within the window (days) that make the colony a regular, for how many days, and its discount.</summary>
    public int marketRegularDeals = 3;
    public float marketRegularWindowDays = 30f, marketRegularDays = 60f, marketRegularDiscount = 0.05f;
    /// <summary>How long a raid whose net our aircraft overhead drown on every band stops to regroup, in game hours (NR2, Radio 0.335.0) [A].</summary>
    public float jammedRaidHoldHours = 3f;
    /// <summary>How long a raid's vehicles wait behind its people when our map's jammers drown its net where it comes in, in game hours (NR5, Radio 0.335.0) [A].</summary>
    public float vehiclesBehindHours = 1f;
    /// <summary>How far, in tiles, a convoy hears other travellers on the road channel (RN27, Radio 0.83.0).</summary>
    public float roadChannelTiles = 3f;
    /// <summary>A call for a load (RN18, Radio 0.83.0): how many loose stacks near the caller, within how many cells, how far from the loop's drop-off.</summary>
    public int liftLooseStacks = 4;
    public int liftNearCells = 8;
    public int liftFarCells = 60;

    // A person as a relay (Radio 0.120.0; docs/development/radio-life-on-the-air.md, RN19). Every figure authored, for the owner to revise.
    /// <summary>How far from a caller, in cells, colonists are looked at as a relay, and how many of the nearest have their link worked out.</summary>
    public int personRelayCells = 80;
    public int personRelayLooked = 3;
    /// <summary>How long the relay takes to pass a call for help on, in ticks: a call relayed is heard this much later.</summary>
    public int personRelayDelayTicks = 250;
    /// <summary>Ticks before a colonist out of touch with nobody to relay for them looks for one again, unless their trouble worsens.</summary>
    public int personRelayRetryTicks = 750;
    /// <summary>How long the relay stops what they are doing to take the call down, in ticks (three seconds).</summary>
    public int personRelayPauseTicks = 180;
    /// <summary>The chance a call relayed over a faint hop loses its detail on the way.</summary>
    public float personRelayMishearChance = 0.5f;

    // The regional net (Radio 0.121.0; docs/development/radio-life-on-the-air.md, RN25). Every figure authored, for the owner to revise.
    /// <summary>Days on average between two neighbours' requests to pass traffic on, while neighbours' calls are on.</summary>
    public float regionalMtbDays = 8f;
    /// <summary>How many of the settlements in reach are paired up, at most (eight give 28 pairs, each one world link sum).</summary>
    public int regionalSettlementsLooked = 8;
    /// <summary>How long passing traffic on takes, in ticks (half an hour).</summary>
    public int regionalCallTicks = 1250;
    /// <summary>The goodwill each faction gives when it is done, and how much closer the two come to each other.</summary>
    public int regionalGoodwill = 2;
    public int regionalBetweenGoodwill = 1;

    // The trade net (Radio 0.122.0; docs/development/radio-life-on-the-air.md, RN26). Every figure authored, for the owner to revise.
    /// <summary>The hour of each colony's day the trade net is heard (-1: never).</summary>
    public int tradeNetHour = 18;
    /// <summary>How many of a settlement's costliest stacks it calls out, and how many goods it is short of.</summary>
    public int tradeNetPlenty = 3;
    public int tradeNetShort = 3;
    /// <summary>The goods a settlement may call itself short of, in order: those its trader deals in and holds none of.</summary>
    public List<ThingDef>? tradeNetGoods;

    // Guests and prisoners (Radio 0.123.0; docs/development/radio-life-on-the-air.md, RN31). Every figure authored, for the owner to revise.
    /// <summary>The hour of each colony's day guests call home, how long a call takes in ticks (ten minutes), and its goodwill.</summary>
    public int guestCallHour = 19;
    public int guestCallTicks = 420;
    public int guestCallGoodwill = 1;
    /// <summary>The least time, in game hours, before a prisoner's people arrive after their call: the travel time when it is longer.</summary>
    public float prisonerRaidMinHours = 6f;

    // The signal that should not be there (Radio 0.124.0; docs/development/radio-life-on-the-air.md, RN43). Authored, for the owner to revise.
    /// <summary>The hour of each colony's night the roll is made, and the chance for each step of the monolith's level, plus one.</summary>
    public int strangeHour = 2;
    public float strangeChancePerLevel = 0.03f;

    // Everyday radio (Radio 0.127.0; docs/development/radio-everyday-and-radar.md, RE8, RE16, RE17). Authored, for the owner to revise.
    /// <summary>The hour of each colony's day the HF band report is logged (-1: never).</summary>
    public int bandReportHour = 7;
    /// <summary>The Elmer: how much faster one new to the air learns talking with a colonist with a callsign, and the Social it brings an hour.</summary>
    public float elmerFactor = 2f;
    public float elmerSocialXpPerHour = 200f;
    /// <summary>How much longer an abrasive colonist's chat holds the channel.</summary>
    public float hogChatFactor = 1.5f;

    // The radar in everyday life (Radio 0.128.0; RR7, RR10). Authored, for the owner to revise.
    /// <summary>How much faster a radar watcher learns with a better one on watch beside them.</summary>
    public float scopeTrainingFactor = 2f;
    /// <summary>A green radar operator: Intellectual this or less; and the chance an hour on watch they log a flock of birds, once a day at most.</summary>
    public int turkeySkill = 5;
    public float turkeyChancePerHour = 0.15f;

    // Net control, spotters and weather on the net (Radio 0.129.0; RE12, RR8, RR9). Authored, for the owner to revise.
    /// <summary>How long net control waits before calling a group that moved again, in ticks (a tenth of an hour).</summary>
    public int netControlUpdateTicks = 250;
    /// <summary>How much further a spotter sees with the radar blind.</summary>
    public float spotterRangeFactor = 2f;
    /// <summary>The conditions put on the net as they begin, sending those in touch outdoors indoors.</summary>
    public List<GameConditionDef>? weatherNetConditions;

    // Tinkering and the logbook (Radio 0.130.0; RE10, RE11). Authored, for the owner to revise.
    /// <summary>What a tune-up adds at a station's antennas, in dB, and for how many days.</summary>
    public float tuneGainDb = 1f;
    public float tuneDays = 3f;
    /// <summary>How long a kept logbook counts, in ticks (a day), and how long without a delivery before the bureau posts by drop pod (three days).</summary>
    public int logbookKeepTicks = 60000;
    public int logbookMailAfterTicks = 180000;

    // The region and found radios (Radio 0.131.0; RE9, RE14). Authored, for the owner to revise.
    /// <summary>The fewest days between two letters about something overheard on the air (Radio 0.610.0: what is overheard is what was really sent, never a roll).</summary>
    public float regionListenLeastDays = 4f;
    /// <summary>The chance a map with ruins holds an old radio, the walls of no faction it needs, and how battered the radio is.</summary>
    public float foundRadioChance = 0.25f;
    public int foundRuinsWalls = 8;
    public FloatRange foundRadioHitPoints = new(0.3f, 0.6f);

    // SSTV pictures (Radio 0.133.0; docs/development/radio-eme-sstv-propaganda.md, SS1 to SS6). Authored, for the owner to revise.
    /// <summary>How long a swap takes at the desk, in ticks (a quarter hour); the chance a picture back is a portrait; a swap's goodwill, once a day.</summary>
    public int sstvSendTicks = 625;
    /// <summary>A swap sent as data (Radio 0.173.0; docs/development/radio-data-links.md, DL44): the talk round it, in ticks, and how big each picture is.</summary>
    public int sstvTalkTicks = 240;
    public float sstvKilobytes = 30f;
    public float sstvPortraitChance = 0.35f;
    public int sstvGoodwill = 1;
    /// <summary>Days on average between two pictures a radio friend sends by themselves, while someone listens.</summary>
    public float sstvFriendMtbDays = 5f;
    /// <summary>How many pictures the album keeps, and of them map shots (which hold their pixels in the save).</summary>
    public int sstvAlbumMax = 60;
    public int sstvMapShotsMax = 12;

    // Pirate and propaganda stations (Radio 0.134.0; Ideology; PP1 to PP5). Authored, for the owner to revise.
    /// <summary>How far a foreign station is heard from, in tiles (HF in the evening reaches far).</summary>
    public float propagandaTiles = 40f;
    /// <summary>The evening hours stations broadcast, from and to (the map's hours).</summary>
    public int propagandaFromHour = 19;
    public int propagandaToHour = 22;
    /// <summary>Certainty lost an hour by a colonist who hears it, at full certainty (half again for each step below; 0.01 is one percent).</summary>
    public float propagandaCertaintyPerHour = 0.01f;
    /// <summary>Certainty our own broadcast evening gives a listener on a day a foreign station is on the air.</summary>
    public float propagandaCounterCertainty = 0.02f;
    /// <summary>Nights a pirate station must be logged with a beam antenna before it is fixed, and days a raided one stays off the air.</summary>
    public int propagandaFixNights = 3;
    public float propagandaSilenceDays = 60f;

    /// <summary>
    /// Heat pushed into the room per watt of waste per second. The vanilla heater turns 175 W into
    /// 21 heat per second, so 0.12 (read from Core's Buildings_Temperature.xml, 19 Oct 2026).
    /// </summary>
    public float heatPerWattSecond = 0.12f;

    // Radar (Radio 0.74.0; docs/development/radar-and-air-defence.md, slices 1 and 2). Every figure authored unless it names a source.

    /// <summary>A world tile for radar, in metres: 30 km, the planet's own scale, as HF uses (the owner's card 1 of 28 Nov 2026).</summary>
    public float radarMetresPerWorldTile = 30000f;
    /// <summary>How often a running radar looks at what is in the sky, in ticks (RD6: every 30 ticks while a radar runs).</summary>
    public int radarLookTicks = 30;
    /// <summary>A drop pod's radar size, in m² [authored]; a drop raid's is one pod a raider.</summary>
    public float radarDropPodSquareMetres = 2f;
    /// <summary>A person's radar size, in m² (1 m²: the worked example's source, Skolnik's table as quoted by the record).</summary>
    public float radarPersonSquareMetres = 1f;
    /// <summary>An aircraft's radar size when its loadout names none, in m² per body size [authored].</summary>
    public float radarAircraftSquareMetresPerBodySize = 2f;
    /// <summary>How high a drop raid's carrier comes in, for the horizon, in metres [authored].</summary>
    public float radarDropCarrierMetres = 5000f;
    /// <summary>How high an air raid's aircraft come in, for the horizon, in metres [authored]: low, under the radar where they can.</summary>
    public float radarAirRaidMetres = 300f;
    /// <summary>
    /// How fast a raid closes on the colony in game time, in km a game hour [authored, the owner's card of 28 Nov 2026: "by the sum, at
    /// play speed"]: an air-search radar seeing a ten-pod drop at about 71 km gives about an hour and a half.
    /// </summary>
    public float radarApproachKmPerGameHour = 45f;
    /// <summary>A warning shorter than this is not worth holding the raid for; it is announced as it lands [authored].</summary>
    public float radarMinimumWarningHours = 0.25f;
    /// <summary>The longest a radar holds a raid, in game hours [authored]: a long-range radar would otherwise hold one for most of a day.</summary>
    public float radarMaximumWarningHours = 4f;
    /// <summary>Raid points for each raider the warning counts, to blur into a range [authored].</summary>
    public float radarPointsPerRaider = 90f;
    /// <summary>How much the counted raiders are blurred either way, as a share (0.3: "7 to 13" for ten) [authored].</summary>
    public float radarCountBlur = 0.3f;
    /// <summary>
    /// How far through the warning an unknown raid is identified with nobody on watch, as a share of it [authored; the owner's card of 28
    /// Nov 2026, "unknown, then identified"].
    /// </summary>
    public float radarIdentifyShareUnmanned = 0.6f;
    /// <summary>How much sooner each level of the watch's Intellectual skill identifies it, as a share of the warning [authored].</summary>
    public float radarIdentifySharePerSkill = 0.04f;
    /// <summary>The soonest a raid can be identified, as a share of the warning [authored].</summary>
    public float radarIdentifyShareBest = 0.15f;
    /// <summary>How long an aircraft or missile in sight takes to identify with nobody on watch, before the share is applied, in ticks [authored: a game hour].</summary>
    public int radarIdentifyBaseTicks = 2500;
    /// <summary>The skill the automatic plot extractor identifies as, with nobody on watch [authored].</summary>
    public int radarPlotExtractorSkill = 8;
    /// <summary>How long a colonist's watch counts after they leave the console, in ticks [authored]: a short break does not blind it.</summary>
    public int radarWatchKeepTicks = 2500;
    /// <summary>How long the data link's reach between two colonies is kept before it is asked again, in ticks (a game hour).</summary>
    public int radarDataLinkKeepTicks = 2500;
    /// <summary>How another colony's radar picture crosses (Radio 0.173.0; docs/development/radio-data-links.md, DL45): the radar data link's own modem, how big
    /// a whole picture is, and how often the plots alone come over a line too slow for it, in ticks [authored].</summary>
    public ModeDef? radarPictureMode;
    public float radarPictureKilobytes = 200f;
    public int radarPictureSlowestTicks = 2500;
    /// <summary>A machine's camera on a weak signal (Radio 0.173.0; DL46): how far its picture falls short of Shannon's limit, in dB; the least share of the
    /// whole picture that is still served; and what that coarsest picture leaves of a gun's accuracy [authored].</summary>
    public float pictureShortfallDb = 6f;
    public float pictureLeastShare = 0.4f;
    public float pictureWorstAim = 0.5f;

    /// <summary>Signal delay (Radio 0.461.0; docs/development/signal-delay.md, LT1 and LT2): a control frame's size, in bytes [authored, from UA24], sent at the full
    /// picture's speed, as hands-on control needs a picture; and the round trip, in seconds, past which Plain names the delay (people notice it from about
    /// 0.1 to 0.2 s, the record's sources) [authored].</summary>
    public float controlFrameBytes = 64f;
    public float delayFeltSeconds = 0.2f;
    /// <summary>The rest of the hands-on curve (Radio 0.474.0, LT3; <see cref="Phobos.Framework.Rules.HandsOnDelayRule"/>), all authored from the record's
    /// sources: the round trip past which work by hand is handed to a flight computer (useful work ends about 1.5 to 2 s, one telesurgery study,
    /// unverified); how many times as long aiming and landing take there; and what accuracy against a moving target falls to there.</summary>
    public float delayHandOverSeconds = 2f;
    public float delaySlowestAim = 2f;
    public float delayWorstAim = 0.8f;

    // Radar slice 3 (Radio 0.79.0; RD4 and RD5; the owner's cards of 29 Nov 2026).

    /// <summary>
    /// Rain in mm/h for each unit of the game's rain rate: 6, Atmosphere Overhaul's own figure when it has no forecast (Acutus,
    /// GlobalMapWeather, read 29 Nov 2026); the game's rain is 1, so 6 mm/h, moderate rain. Snow and freezing air count as no rain: dry snow
    /// barely touches radar [simplification].
    /// </summary>
    public float radarRainMmPerHourPerRainRate = 6f;
    /// <summary>How far round a radar its map's rain reaches, in km [authored]: rain is a map's weather, not the planet's.</summary>
    public float radarRainCellKm = 20f;
    /// <summary>A target below this height, in metres, is among the ground's echoes [authored].</summary>
    public float radarClutterMetres = 100f;
    /// <summary>How much more echo a target among the ground's echoes needs, in dB [authored].</summary>
    public float radarClutterDb = 10f;
    /// <summary>
    /// The reference radar each jammer's radius is calibrated on (the owner's card of 29 Nov 2026, "worked out from its radius"): an aircraft's
    /// fire-control radar, 10 kW peak, 30 dBi [authored]. A radar of more power and gain sees through jamming further, by the fourth root.
    /// </summary>
    public float radarReferencePeakWatts = 10000f;
    public float radarReferenceGainDbi = 30f;
    /// <summary>A jammer further than this many of its radii from a radar is left out of its sums [authored]: by then it barely matters.</summary>
    public float radarJamReachRadii = 3f;

    /// <summary>The least time between two rings of a radar console's bell, in ticks (Radio 0.192.0, RU28) [authored: a game hour].</summary>
    public int radarAlarmQuietTicks = 2500;

    // Passive radar (Radio 0.192.0; docs/development/radio-upgrades-review.md, RU23). All authored.

    /// <summary>What a town's broadcast station radiates, in watts, and how high its mast is, in metres: a small town's FM station.</summary>
    public float passiveRadarTownWatts = 10000f;
    public float passiveRadarTownMastMetres = 100f;
    /// <summary>A town farther than this many radar tiles is not listened for, and no more than this many are: past it the curve of the planet hides even a
    /// drop's carrier from the broadcast.</summary>
    public float passiveRadarTownTiles = 12f;
    public int passiveRadarTownsMost = 12;
    /// <summary>How far out it follows anything at all, in metres (the review's "about 100 km").</summary>
    public float passiveRadarFarthestMetres = 100000f;

    // Air defence (Radio 0.85.0; docs/development/radar-and-air-defence.md, slice 4: RD10 and RD11). Every figure authored unless it names a
    // source; each launcher's own envelope and kill probability are in its Def, with their sources in the record.

    /// <summary>How often a map with a working battery looks for something to fire at, in ticks [authored]: a pod falls for a second or two.</summary>
    public int samLookTicks = 15;
    /// <summary>
    /// The longest minimum range a system may have and still fire over the colony's own map, in metres [authored]. A map is a few hundred
    /// metres across, inside every missile's real arming distance; the map is taken to stand for the last half-kilometre of the way in, so
    /// only a system that arms within it fires there (the short-range one), and over a map its minimum range is not applied [simplification].
    /// </summary>
    public float samMapMinimumRangeMetres = 500f;
    /// <summary>How high a falling pod is taken to be when a battery fires at it, in metres [authored].</summary>
    public float samFallingMetres = 300f;
    /// <summary>What an aircraft over the map leaves of a missile's kill probability [authored]: it turns and flies low.</summary>
    public float samAircraftTargetFactor = 0.8f;
    /// <summary>The same for an air raid still on its way in [authored]; a drop's carrier flies straight and takes the whole probability.</summary>
    public float samAirRaidTargetFactor = 0.8f;
    /// <summary>What a colonist on radar watch, or the plot extractor, adds to every shot's chance [authored].</summary>
    public float samWatchBonus = 0.1f;
    /// <summary>How fast a missile crosses the map, in cells a tick [authored, for looks, as aircraft's own speeds over a map are].</summary>
    public float samMissileCellsPerTick = 1.2f;
    /// <summary>A missile still flying after this many ticks destroys itself [authored].</summary>
    public int samMissileMaxTicks = 900;
    /// <summary>
    /// What a fire-control radar's track multiplies a gun turret's own hit chance by, against an aircraft in the air or a falling thing
    /// (Radio 0.96.0, RD13) [authored]: half as good again.
    /// </summary>
    public float radarGunAccuracyFactor = 1.5f;
    /// <summary>Under Combat Extended, the least aiming accuracy a radar-laid gun has against the same targets (Radio 0.96.0) [authored].</summary>
    public float radarGunAimingAccuracy = 0.9f;

    // Orbital surveillance (Radio 0.96.0; RD33). The planet's radius is Earth's mean radius (6,371 km); the rest is authored.

    /// <summary>The planet's radius for looking into orbit, in metres: Earth's mean radius.</summary>
    public float orbitPlanetRadiusMetres = 6371000f;
    /// <summary>How high the orbit's objects are taken to circle, in metres [authored]: 400 km, a low orbit.</summary>
    public float orbitHeightMetres = 400000f;
    /// <summary>
    /// An orbital object's radar size, in m² [authored]: a station or a rock, far bigger than an aircraft. With it the long-range radar
    /// (1 MW, 38 dBi) sees about 1,000 km, so about 8 degrees round straight overhead: some 30 world tiles each way.
    /// </summary>
    public float orbitObjectSquareMetres = 1000f;
    /// <summary>
    /// The radar sizes of what other mods put in orbit, in m² (Radio 0.603.0; docs/development/things-in-orbit.md, TO8), each authored: a named
    /// ship; a wreck or an outpost; a station; a starship. No mod gives a figure, and a hull's true radar size depends on its shape. How far a
    /// radar sees goes with the fourth root of the size, so a ship is seen from about 670 km and a starship from about 1,500 km.
    /// </summary>
    public float orbitShipSquareMetres = 200f;
    public float orbitPostSquareMetres = 500f;
    public float orbitStationSquareMetres = 2000f;
    public float orbitStarshipSquareMetres = 5000f;
    /// <summary>
    /// What a missile does to a place in orbit (Radio 0.605.0; docs/development/things-in-orbit.md, TO10), each authored: one hit breaks up this much of
    /// a place's radar size, in m²; on an open map it bursts with the strike missile's radius and damage, since a 50 kg body met at 7.67 km/s brings
    /// about 350 kg of TNT, near that missile's 500 kg warhead.
    /// </summary>
    public float orbitStrikeSquareMetresAHit = 1500f;
    public float orbitStrikeBurstRadius = 8f;
    public int orbitStrikeBurstDamage = 120;
    /// <summary>Radio 0.132.0 (EM2): one of our satellites' radar size as a passive reflector for a bounce, m² [authored: a small satellite].</summary>
    public float satelliteReflectorSquareMetres = 2f;

    // Radio between the ground and orbit (Radio 0.100.0; docs/development/radio-orbit-and-satellites.md, step 1).

    /// <summary>
    /// How high above a ground station's horizon something in orbit must stand for a radio link, in degrees [authored]: 5, a common
    /// amateur satellite station's working mask, where trees, buildings and ground noise end the pass.
    /// </summary>
    public float orbitMinElevationDegrees = 5f;
    /// <summary>
    /// The lowest frequency that passes through the ionosphere between the ground and orbit, in MHz [approximation]: below the F2 layer's
    /// critical frequency (about 3 to 12 MHz by day and season) a signal bounces back; 12 MHz takes a busy daytime sky, so 20 m and up
    /// pass and 40 m and down never do. A fixed figure, not the hour's sky.
    /// </summary>
    public float orbitIonosphereMHz = 12f;

    // Antennas and the sky (Radio 0.155.0; docs/development/radio-orbit-gear.md, SG1 and SG3).

    /// <summary>
    /// How hot the quiet sky is at 408 MHz, in kelvin [approximate: the colder half of ITU-R P.372-15's maps, not read off them]. With the next figure it
    /// makes about 65 K on 70 cm and 400 K on 2 m.
    /// </summary>
    public float skyKelvinAt408MHz = 21f;
    /// <summary>The warm ground that leaks into an antenna looking up, in kelvin [authored].</summary>
    public float skyGroundLeakKelvin = 45f;
    /// <summary>An antenna preamplifier's noise figure, in dB [authored]: 1, a good one's.</summary>
    public float antennaPreampNoiseFigureDb = 1f;

    // Ships passing overhead (Radio 0.182.0; docs/development/radio-orbit-gear.md, SG14 and SG15). Every figure authored, for the owner to revise.
    /// <summary>The radio aboard a passing ship.</summary>
    public ThingDef? shipSet;
    /// <summary>How fast a ship comes in from far out, in m/s: 10 km/s, about what a craft from another planet has as it arrives.</summary>
    public float shipApproachMetresPerSecond = 10000f;
    /// <summary>How long before it is overhead a ship heard coming is told of, in hours: at most (the owner's pick of 3 Dec 2026), and the least worth saying.</summary>
    public float shipHeardMostHours = 6f;
    public float shipHeardLeastHours = 1f;
    /// <summary>A child's talk with a ship's crew: how long it lasts, in ticks, how many questions are asked, about what (see PhobosRadio_ShipTalk), and the share of the
    /// learning need it fills for the child who asks and for one who listens beside them.</summary>
    public int shipTalkTicks = 2500;
    public int shipTalkQuestions = 4;
    public List<string> shipTalkTopics = new();
    public float shipTalkLearning = 0.6f;
    public float shipTalkListenerLearning = 0.3f;
    /// <summary>How far from the radio children sit and listen, in cells, in the same room.</summary>
    public int shipTalkListenCells = 12;

    // Satellites (Radio 0.101.0; docs/development/radio-orbit-and-satellites.md, steps 2 and 3).

    /// <summary>How far above the globe a satellite is drawn on the world map, as a share of its radius [authored, looks only].</summary>
    public float satelliteDrawLift = 0.04f;
    /// <summary>
    /// How high above the ground the line between two satellites must stay for them to link, in metres [authored]: 100 km, the dense air.
    /// </summary>
    public float crosslinkGrazingMetres = 100000f;
    /// <summary>A satellite's speed for its Doppler shift, in m/s: a real low orbit's, 7.67 km/s (Radio 0.105.0), though its lap is slowed for play.</summary>
    public float satelliteSpeedMetresPerSecond = 7670f;
    /// <summary>The most an untracked Doppler shift costs, in dB [authored]: a signal pushed past its channel's edge.</summary>
    public float dopplerLossCapDb = 10f;
    // How satellites age (Radio 0.107.0) is on their kinds since Radio 0.390.0: the satellite kit's PhobosSpaceWear, in Satellites.xml.
    /// <summary>How far east or west of its silo a geostationary satellite can be put, in degrees of longitude (Radio 0.240.0, SPL13) [authored].</summary>
    public float satelliteGeoSlotReachDegrees = 60f;
    /// <summary>The step the planner's launch-window search takes through a day, in game minutes (Radio 0.240.0, SPL9) [authored].</summary>
    public int satelliteWindowStepMinutes = 15;
    /// <summary>How long before a planned launch window its letter comes, in game hours (Radio 0.240.0, SPL9) [authored].</summary>
    public float satelliteWindowLetterHours = 2f;

    // The map of the sky in hydrogen (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL16 to HL20): every figure authored.
    /// <summary>How long a strip takes to work out at a research bench, in hours, for somebody who researches at the ordinary speed.</summary>
    public float skyChartHours = 0.5f;
    /// <summary>The points a strip gives the project in hand the first time it is seen, a cloud's, and each great finding's.</summary>
    public float skyStripPoints = 20f;
    public float skyCloudPoints = 60f;
    public float skyFindingPoints = 250f;
    /// <summary>How much of the galaxy's plane must be mapped before its arms, and before how it turns, can be made out.</summary>
    public float skyArmsShare = 0.6f;
    public float skyCurveShare = 0.97f;
    /// <summary>MD18 the town credit union (Radio 0.342.0) [A]: the joining share in silver, kept in the account until the colony leaves.</summary>
    public int creditUnionShare = 50;
    /// <summary>MD18 [A]: the members' dividend, a share of the balance a year, paid each quarter; below what the vanilla economy returns.</summary>
    public float creditUnionDividendYearly = 0.02f;
    /// <summary>MD18 [A]: the part of an account a fallen town's faction honours, and the part when the town trusted the colony (MA14).</summary>
    public float creditUnionFallShare = 0.5f, creditUnionFallTrustedShare = 0.75f;
    /// <summary>MD18 [A]: a transfer's fee between two credit unions, in silver a world tile between the towns, and the least it costs.</summary>
    public float creditUnionFeePerTile = 0.5f;
    public int creditUnionFeeLeast = 5;
    /// <summary>MD18 slice C (Radio 0.348.0) [A]: the share of the credit union's vault the town puts into its shop's silver each day, to trade with.</summary>
    public float creditUnionLendDaily = 0.1f;
    /// <summary>MD18 slice D (Radio 0.356.0): loans. The yearly rate before the economy's mood [A: 12%]; the share of a town's vault it lends at
    /// familiar and at trusted [A: 25%, 50%]; the goodwill a missed loan costs at each step, from the lightest debt to the heaviest [A: 5 to 15].</summary>
    public float creditUnionLoanYearly = 0.12f;
    public float creditUnionLoanFamiliarShare = 0.25f, creditUnionLoanTrustedShare = 0.5f;
    public int creditUnionLoanGoodwillLeast = 5, creditUnionLoanGoodwillMost = 15;
    /// <summary>Crop insurance (Radio 0.391.0, CI2) [A]: the most cover the colony may take at one credit union, in silver of a quadrum's harvest; never
    /// more than the town holds.</summary>
    public int creditUnionCoverMost = 2000;
    /// <summary>The living economy's figures (Radio 0.367.0; docs/development/living-economy.md), every one the agent's [A] for the owner to tune.</summary>
    public EconomyFigures economy = new();
    /// <summary>World industry's town sums and deals (Radio 0.518.0; docs/development/world-industry.md, slice 1, watch only), every one the agent's [A]
    /// for the owner to tune, as the Framework's rules default them.</summary>
    public Phobos.Framework.Rules.GoodsTownFigures industryTowns = new();
    public Phobos.Framework.Rules.IndustryDealFigures industryDeals = new();
    /// <summary>The client states' figures (Radio 0.408.0; docs/development/client-states-wars-diplomacy.md), every one the agent's [A] for the owner to tune.</summary>
    public ClientFigures clients = new();
    /// <summary>A World War's figures (Radio 0.422.0; client-states-wars-diplomacy.md, WW1 to WW12), every one the agent's [A] for the owner to tune.</summary>
    public Phobos.Framework.Rules.WorldWarFigures worldWar = new();
    /// <summary>Wars of ours between two factions' figures (Radio 0.456.0; client-states-wars-diplomacy.md, slice 6, WA1 to WA13), every one the agent's [A] for the owner to tune.</summary>
    public Phobos.Framework.Rules.WarFigures wars = new();
    /// <summary>Diplomacy's figures (Radio 0.480.0; client-states-wars-diplomacy.md, slice 7 step 1, DS6 to DS12), every one the agent's [A] for the owner to tune.</summary>
    public Phobos.Framework.Rules.TreatyFigures treaties = new();
    /// <summary>The VLF band's figures (Radio 0.496.0; docs/development/submarine-signals.md), each labelled where it is set.</summary>
    public VlfFigures vlf = new();
    /// <summary>The ELF line's figures (Radio 0.508.0; docs/development/submarine-signals.md, VL14 to VL16), each labelled where it is set.</summary>
    public ElfFigures elf = new();

    public Physics.MarginBands MarginBands => new(marginalDb, workableDb, cleanDb);

    private static RadioRulesDef? current;

    public static RadioRulesDef Current
    {
        get
        {
            if (current == null)
            {
                var all = DefDatabase<RadioRulesDef>.AllDefsListForReading;
                current = all.Count > 0 ? all[0] : new RadioRulesDef { defName = "PhobosRadio_RulesFallback" };
                if (all.Count == 0) Log.Warning("[PhobosRadio] No RadioRulesDef loaded; using built-in defaults.");
            }
            return current;
        }
    }
}
