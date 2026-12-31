using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Computing;
using Phobos.Framework.Rules;
using Phobos.Shared;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

public enum DisplayMode
{
    Plain,
    Operator,
    Engineer,
}

/// <summary>Player preferences. Physics rules live in <see cref="RadioRulesDef"/>, not here.</summary>
public class RadioSettings : ModSettings
{
    public DisplayMode displayMode = DisplayMode.Plain;
    /// <summary>What one map cell measures. Changing it mid-save changes every path and feedline loss.</summary>
    public float metresPerCell = 1f;
    public bool inTouchThought = true;
    /// <summary>
    /// Letters from home for the colony's people at sea, by the VLF timetable, and their answers from periscope depth (Radio 0.533.0; PE26 to PE30,
    /// slice sub-pe-s5): on, as a mood detail of low risk; never life.
    /// </summary>
    public bool seaLetters = true;
    /// <summary>Whether the radio terminal's computer counts as a noise source (Radio 0.5.0; on, the owner's choice of 24 Nov 2026).</summary>
    public bool terminalNoise = true;
    /// <summary>Whether the radio desk shows a Waterfall tab too (Radio 0.6.0; off, the owner's choice of 24 Nov 2026).</summary>
    public bool deskWaterfall;
    /// <summary>A lead-acid station battery loses capacity to deep drains and to sitting run down (Radio 0.87.0; the owner's card of 30 Nov
    /// 2026, "as the vehicles'"). A slow loss shown on the station: low risk, so on (docs/development/radio-hf-upgrades.md).</summary>
    public bool stationBatteriesWear = true;
    /// <summary>A lead-acid station battery left run down in a freezing room freezes and cracks, and is lost (Radio 0.87.0). Moderate risk,
    /// warned of as it starts: on.</summary>
    public bool stationBatteriesFreeze = true;
    /// <summary>A station sending 100 W or more spoils a nearby television, a small mood hit (Radio 0.110.0; the owner's card of 30 Nov 2026).
    /// Low risk, so on (docs/development/radio-hf-upgrades.md).</summary>
    public bool strongSignalsSpoilTelevision = true;
    /// <summary>
    /// Kinds of advice by radio switched off, by Def name (Radio 0.23.0): only a kind with its own switch, a riskier one (surgery), is listed in
    /// the window, and each starts on (docs/development/radio-advice-and-relays.md, "Risk and settings").
    /// </summary>
    public List<string> adviceOff = new();
    /// <summary>
    /// Whether another faction's doctor or mechanic gives advice by radio (Radio 0.26.0, mechanics 0.27.0; the owner's cards of 27 Nov 2026). A low risk (the agent's grade:
    /// a neutral faction's goodwill, never below the rules' floor), so on by default (docs/development/radio-advice-and-relays.md).
    /// </summary>
    public bool factionAdvice = true;
    /// <summary>Whether neighbours ask for a colonist on the radio now and then (Radio 0.36.0; on by default, an agent default).</summary>
    public bool neighbourCalls = true;
    /// <summary>Who decides whether one of the colony's aircraft calls Mayday when every engine stops (Radio 0.595.0; AM10 in docs/development/airmanship.md; the
    /// owner's card of 29 Dec 2026: the player chooses between their own say, the crew's judgement and a crew that always calls). Always, as it was built, is the
    /// agent's default: a crew that calls is what a player who never opens the settings expects, and silence can cost them the help.</summary>
    public MaydayCalling maydayCalls = MaydayCalling.Always;
    /// <summary>The days between calls from far factions, on average; 0 for none (Radio 0.138.0, HP3; an agent default).</summary>
    public int farCallDays = 10;
    /// <summary>Whether hostile factions can be called, to ask for peace or pay raiders to leave (Radio 0.138.0, HP4): nothing happens but what the
    /// player asks for, so on by default (an agent default).</summary>
    public bool callHostiles = true;
    /// <summary>Whether they can be dared to attack (Radio 0.138.0, HP4): it brings a raid, so off until turned on (an agent default).</summary>
    public bool dareHostiles;

    /// <summary>
    /// Whether relay masts left on the world map wear out and can be knocked down by raiders (Radio 0.37.0; the owner's cards of 27 Nov 2026:
    /// "Raids and wear", and off by default, as losing a whole mast at once is a high risk).
    /// </summary>
    public bool relayMastLosses;

    /// <summary>
    /// Whether an ally whose settlement the colony's stations reach warns of a raid by radio, holding it back a few hours (Radio 0.53.0; the
    /// owner's card of 27 Nov 2026, "Raid warning"). A benefit with no risk: on by default.
    /// </summary>
    public bool alliesWarnOfRaids = true;

    /// <summary>
    /// Whether travellers on the map, or a nearby town the radio does not reach, warn of a raid in person now and then, holding it back a shorter
    /// while (Radio 0.81.0; docs/development/radio-life-on-the-air.md, RN45, the owner's word-of-mouth direction of 29 Nov 2026). A benefit with
    /// no risk: on by default, beside the radio's own warning.
    /// </summary>
    public bool wordOfMouthRaidWarnings = true;

    /// <summary>
    /// Whether a radar that sees a drop or air raid coming holds it back and warns of it (Radio 0.74.0; docs/development/radar-and-air-defence.md,
    /// RD7; the owner's cards of 28 Nov 2026). A benefit with no risk: on by default. Off, the radars still show what they see.
    /// </summary>
    public bool radarHoldsRaids = true;

    /// <summary>
    /// Whether missile batteries fire at contacts the radar has not yet identified (Radio 0.85.0; docs/development/radar-and-air-defence.md,
    /// RD9 and RD10). A moderate risk: off by default; anything hostile is still fired on once identified, and nothing not hostile ever is.
    /// </summary>
    public bool airDefenceFiresAtUnidentified;

    /// <summary>
    /// Whether a declared air defence zone's batteries fire at flights that cross it without calling in and look hostile (Radio 0.483.0; docs/development/air-zones-and-identification.md,
    /// AZ5 and AZ6). A moderate risk, told by a message each shot, and the zone is declared by the player: on by default.
    /// </summary>
    public bool airZonesFire = true;

    /// <summary>
    /// Whether an enemy's air raid, or its scout over a zone, may call the colony on guard as another faction's flight (Radio 0.484.0; docs/development/air-zones-and-identification.md,
    /// EB1 to EB6). A moderate risk: a believed claim costs warning time and missiles not fired, never a colonist: on by default.
    /// </summary>
    public bool enemiesBluff = true;

    /// <summary>
    /// Whether aircraft's chaff and flares can draw the colony's own missiles off (Radio 0.237.0, slice 13 of the 6 Dec 2026 round; ACM14 in
    /// docs/development/aircraft-countermeasures.md), by the same rule as missiles fired at the player's aircraft, and raiders' aircraft
    /// dispense at a launch. A moderate risk, gradual and told by a message: on by default (the record's lean). Needs D'thorga Framework's
    /// vehicle part; without it nothing dispenses.
    /// </summary>
    public bool samCountermeasures = true;

    /// <summary>
    /// Whether missile batteries fire at a held raid while it is still on its way in on the world map, thinning it (Radio 0.85.0; RD10, the
    /// owner's card of 30 Nov 2026). A benefit that spends missiles: on by default.
    /// </summary>
    public bool airDefenceEngagesInbound = true;

    /// <summary>
    /// Whether an object in orbit is hidden on the world map until discovered: by a long-range radar with space surveillance, by a quest,
    /// or by landing there (Radio 0.96.0; RD33, the owner's words of 30 Nov 2026). It changes a great deal of the game: off by default.
    /// </summary>
    public bool orbitFoundOnlyByRadar;

    /// <summary>
    /// Whether a discovered object in orbit is shown only while a surveillance radar covers it (Radio 0.96.0; RD33). Off by default.
    /// </summary>
    public bool orbitShownOnlyWhileCovered;

    /// <summary>
    /// Whether a long-range radar with space surveillance finds the places in orbit that another mod keeps hidden until a ship finds them (Radio
    /// 0.604.0; TO5 in docs/development/things-in-orbit.md, the owner's card to-radar-uncovers of 29 Dec 2026). On by default, as they chose.
    /// </summary>
    public bool radarFindsHiddenPlaces = true;

    /// <summary>
    /// Whether an anti-satellite missile may be aimed at ships and stations in orbit as well as satellites (Radio 0.605.0; TO17 in
    /// docs/development/things-in-orbit.md). On by default: the risk is moderate, and the player chooses each strike, twice where it starts a war.
    /// </summary>
    public bool missilesStrikeOrbit = true;

    /// <summary>
    /// Whether every faction at peace with the colony thinks a little less of it after a strike on a peaceful place in orbit (Radio 0.605.0; TO17, the
    /// owner's own words of 29 Dec 2026: "a setting, disabled by default ... for those who want the truest realism"). Off by default.
    /// </summary>
    public bool allHearOrbitStrike;

    /// <summary>
    /// How long a satellite takes to go round the planet once, in in-game minutes (Radio 0.102.0; the owner's answer of 30 Nov 2026: "A
    /// setting, 6 hours by default"). 90 is a real low orbit; the longer laps give passes long enough to use at the game's pace.
    /// </summary>
    public int satelliteLapMinutes = 360;

    /// <summary>
    /// Whether a home of the player's in orbit circles the planet, as a satellite does, so its contacts with the ground come in passes (Radio
    /// 0.261.0; docs/development/radio-from-orbit.md, OH6; the owner's word of 6 Dec 2026: "Setting, on by default", chosen in the setup wizard).
    /// Off, it stays over its tile.
    /// </summary>
    public bool orbitalHomesCircle = true;

    /// <summary>
    /// Whether satellites age (Radio 0.107.0): their batteries wear, a worn one goes quiet in the planet's shadow, and now and then one goes
    /// dead, or rarely comes back. On by default: it can cost a satellite, so it has its own setting (the shared design rule).
    /// </summary>
    public bool satellitesAge = true;
    /// <summary>Radio 0.413.0 (RS19): other factions save for and launch recon satellites of their own. On by default.</summary>
    public bool othersLaunchSatellites = true;
    /// <summary>
    /// Radio 0.427.0 (computers kit, CK14; the owner's card of 13 Dec 2026, "Offer all three as settings, in the appropriate areas"): what a recon
    /// satellite does when its memory is full and a new picture would not fit. Today's way by default (the vanilla default stands): the oldest
    /// pictures nobody asked for go. Waits: no new picture is taken until there is room, so none is lost unseen. Refused is the same as Waits
    /// aboard a satellite (a picture not taken is a picture lost), so it is not offered here.
    /// </summary>
    public StoreFull reconMemoryFull = StoreFull.OldestGoes;
    /// <summary>
    /// Radio 0.446.0 (docs/development/computers-kit.md, "The rogue persona core"): a persona core fitted in a rack grows restless unwatched, and now and then
    /// turns on the colony. Graded high (turrets on colonists, a mechanoid raid, a lost core), so off by default (the owner's card of 13 Dec 2026).
    /// </summary>
    public bool personaCoresGoRogue;
    /// <summary>Radio 0.414.0 (RS20): a hostile faction whose satellite pictured a home lately aims its raids there at what it saw. On (the owner's card of 10 Dec 2026).</summary>
    public bool betterAimedRaids = true;
    /// <summary>
    /// How a data link's speed is worked out (Radio 0.142.0; docs/development/radio-data-links.md, DL1; the owner's answer of 3 Dec 2026: all three
    /// offered, "Shannon's Limit will [be] the default for now, subject to change as I test out the new features").
    /// </summary>
    public Physics.DataSpeedChoice dataSpeed = Physics.DataSpeedChoice.Shannon;
    /// <summary>How much research the huge telescopes give (Radio 0.193.0; docs/development/radio-huge-telescopes.md; the owner's card of 4 Dec 2026: strong, with breakthroughs).</summary>
    public Services.TelescopeResearch telescopeResearch = Services.TelescopeResearch.Strong;
    /// <summary>Whether a telescope's radar holds back what falls until its warning has run (HT10). Low risk, as nothing falls that would not have, so on.</summary>
    public bool radarSeesRocks = true;
    /// <summary>Whether somebody may come once the signal that is not natural is answered (HT14; the owner's answer of 4 Dec 2026: "Danger may follow, on by default", with a warning first).</summary>
    public bool oddSignalDanger = true;
    /// <summary>Whether a telescope's radar makes a gravship easier to find (Radio 0.195.0). Only with a mod that keeps count of that; the radar starts off, and its button says so, so on.</summary>
    public bool radarShowsGravship = true;
    /// <summary>
    /// Whether rain weakens microwave links (Radio 0.151.0; docs/development/radio-data-links.md, DL25; the owner's card of 3 Dec 2026, "Three bands, real
    /// rain", with a switch). Low risk (a link slows or drops for a few hours, and the window says so beforehand), so on.
    /// </summary>
    public bool rainFadesMicrowave = true;
    /// <summary>
    /// Whether thunderstorms crackle on HF (Radio 0.564.0; docs/development/radio-machine-noise.md, the owner's card of 27 Dec 2026: "A setting, on by default"). Low
    /// risk: the low bands drop out for some hours, and come back by themselves.
    /// </summary>
    public bool thunderstormsCrackleOnHf = true;
    /// <summary>Whether strangers write to the colony (Radio 0.196.0): offers, newsletters and chain letters, most of them nonsense. Silver is lost only if the player sends it.</summary>
    public bool strangersWrite = true;
    /// <summary>Enemies who hear a report of the colony's in plain writing may act on it (Radio 0.197.0, ML27). Off at first, the owner's card.</summary>
    public bool enemiesReadMail;
    /// <summary>Some of the letters that ask the colony to meet somebody are an enemy's (Radio 0.197.0, ML34).</summary>
    public bool falseLetters;
    /// <summary>The most a counsellor sends back (Radio 0.222.0; docs/development/radio-care-mail.md, CL24; the owner's card: the best the link carries in time, with a cap of the player's).</summary>
    public Physics.TherapyForm mostTherapy = Physics.TherapyForm.Video;
    // Radio 0.225.0 (docs/development/radio-care-mail.md): how many friends by letter there are, the owner's three buttons.
    public Physics.MailBusy mailBusy = Physics.MailBusy.Normal;
    /// <summary>
    /// The lowest goodwill the colony's people may spend down to when they write for help by themselves (Radio 0.224.0; docs/development/radio-care-mail.md, CL32; the owner's card). Whether
    /// they do at all is the switch of <c>PhobosRadio_Counselling</c>, which the Framework keeps with every other kind's.
    /// </summary>
    public int careGoodwillFloor = Physics.CareMailRule.DefaultFloor;
    /// <summary>Whether the colony's microwave links are drawn on the world map (Radio 0.151.0): a few lines a frame, only while it is shown, so on.</summary>
    public bool showMicrowaveBeams = true;
    /// <summary>
    /// Whether the colony can research together with friendly towns by mail (Radio 0.160.0; docs/development/radio-data-links.md, "Joint research with friendly
    /// towns"). Nothing but time on the air can be lost, so on.
    /// </summary>
    public bool jointResearch = true;
    /// <summary>Whether a town kept waiting for long closes the file on joint research (Radio 0.171.0, DL73): small, and asked about first, so on.</summary>
    public bool jointGoingQuiet = true;
    /// <summary>
    /// Whether researchers read printed copies of schematics as research work, while one of a copy's projects is in hand (Radio 0.471.0; the owner's cards of 14 Dec
    /// 2026: "for those who really want it, but disabled by default", and limited to the research in hand). Off: the game reads its own schematics for recreation only.
    /// </summary>
    public bool studyCopiedSchematics;
    /// <summary>DX expeditions a year (Radio 0.118.0; the owner's card of 1 Dec 2026: rates as settings, the agent's defaults); 0 for none.</summary>
    public int expeditionsPerYear = 1;
    /// <summary>Contest weekends a year (Radio 0.119.0; the owner's card of 1 Dec 2026), 0 for none.</summary>
    public int contestsPerYear = 4;
    /// <summary>A running contest crowds its HF bands, raising their noise (Radio 0.119.0; the owner's card: on, with a setting).</summary>
    public bool contestCrowding = true;
    /// <summary>The colony's over-the-horizon radar is heard on HF (Radio 0.202.0; the owner's card of 28 Nov 2026): worse calls while it runs, and nothing lost, so on.</summary>
    public bool radarNoiseOnHf = true;
    /// <summary>An over-the-horizon receiver beside a settlement hears its man-made noise (slice 35 of the 6 Dec 2026 round, GAT12): on.</summary>
    public bool overHorizonTownNoise = true;

    /// <summary>
    /// Whether other factions hear the player's carried radars (slice 11 of the 6 Dec 2026 round; RMV9 in docs/development/radar-on-the-move.md):
    /// an enemy site that hears one warns its faction's missile sites of that vehicle for a few hours, and a message says so. Moderate risk,
    /// told when it happens and avoided on standby, so on by default (the record's lean). It acts only with D'thorga Framework's enemy skies on.
    /// </summary>
    public bool carriedRadarHeard = true;

    /// <summary>
    /// Whether a hostile settlement that hears a trader caravan asked for by radio may ambush it on its way (Radio 0.53.0; the owner's card of
    /// 27 Nov 2026, "Ambush the trader"). A moderate risk (goodwill spent, a trade lost, no colonist at stake): on by default.
    /// </summary>
    public bool listenersAmbushTraders = true;

    /// <summary>
    /// Whether a jammer's noise reaches radios (Radio 0.45.0; docs/development/electronic-warfare.md, EW1): links fail by physics near a
    /// jammer, ours included. A moderate risk (the agent's grade: a link lost at a bad moment, shown on the link sheet beforehand), so on
    /// by default. Off, jammers still blind radar as before.
    /// </summary>
    public bool jammingReachesRadios = true;
    /// <summary>
    /// Whether allied and neutral towns resent our jamming (slice 14 of the 6 Dec 2026 round; docs/development/radio-jammers.md, "Risk and
    /// settings"): a town whose radios our jammers drown is warned of after some hours, then its faction loses goodwill a point at a time, never
    /// below the rules' floor. Gradual and warned, so moderate (the record's lean): on by default.
    /// </summary>
    public bool alliesResentJamming = true;
    /// <summary>
    /// Whether other factions find our jammers by direction finding (Radio 0.327.0, slice 21; docs/development/radio-jammers.md, "Risk and settings"):
    /// a hostile town in reach takes bearings on a sending jammer, the player is warned, and a raid the storyteller sends by the faction that fixed it
    /// says it came for the jammer. Seen coming, so moderate (the record's lean): on by default.
    /// </summary>
    public bool jammersCanBeFound = true;
    /// <summary>
    /// Whether other factions find our running radars and radio stations too (Radio 0.336.0; RD17 in docs/development/radar-and-air-defence.md, EW15 in
    /// electronic-warfare.md): as jammers are found, and a raid the storyteller sends by the faction that fixed one makes for it first. A building lost
    /// to a raid that came for it is a high risk, so off by default, as both records say.
    /// </summary>
    public bool emittersCanBeFound;
    /// <summary>
    /// How far the radio guesses which machines make noise (Radio 0.115.0; docs/development/radio-machine-noise.md, row MN8; the owner's
    /// card of 30 Nov 2026: everything, strays included). A machine tagged for the radio always counts.
    /// </summary>
    public Physics.NoiseGuessDepth machineNoiseDepth = Physics.NoiseGuessDepth.Everything;
    /// <summary>
    /// Machine noise falls with frequency by half its measured slope, so HF beside machinery is easier (Radio 0.117.0, row MN5; the owner's
    /// card of 1 Dec 2026: "As P.372 says, gentler as a setting"). Off: as ITU-R P.372 measures it.
    /// </summary>
    public bool gentlerMachineNoiseOnHf;

    /// <summary>
    /// The colony's own callsign on its QSL cards (Radio 0.62.0; the owner's leftover from the QSL record, 28 Nov 2026): empty works one out
    /// from the colony's place, as before. Letters, digits and a stroke, at most ten (QslRule.CleanCallsign).
    /// </summary>
    public string ownCallsign = "";

    /// <summary>
    /// S3 (Radio 0.64.0; the owner's choice of 28 Nov 2026: with HF, off by default, as RT6 graded it a high risk): the game's comms console
    /// calls only the factions the colony's radio reaches.
    /// </summary>
    public bool consoleNeedsReach;

    /// <summary>HF's world-map pictures (Radio 0.71.0; the owner's card: off until picked): the grey line, and the skip-zone rings.</summary>
    public bool hfGreyLine;
    public bool hfSkipRings;
    /// <summary>The flare's wash on the world map (Radio 0.72.0, RV13): off until picked.</summary>
    public bool hfFlareWash;
    /// <summary>The beacons the colony's beacon monitors hear, marked on the world map (Radio 0.112.0); a picture, so off by default.</summary>
    public bool hfBeaconMarks;

    /// <summary>
    /// Whether colonists talk on the radio by themselves (Radio 0.63.0; docs/development/radio-life-on-the-air.md, slice 1): chats across the
    /// map, calls in the evening to someone away, company through the night; and a colonist's hand-held lights the lamp only while they talk.
    /// No risk (the agent's grade: mood and the social log only), so on by default. Off, the radio is quiet as before.
    /// </summary>
    public bool talkOnAir = true;

    /// <summary>
    /// Whether the colonist listening sends the nearest colonist who can doctor to a colonist's call for help (Radio 0.76.0;
    /// docs/development/radio-life-on-the-air.md, RN16). Moderate risk (the agent's grade: the rescuer may walk into the danger that downed
    /// the first), so on by default; each station's standing order must allow it too.
    /// </summary>
    public bool helpCallsSendHelp = true;

    /// <summary>
    /// Whether colonists who do not fight take cover indoors when a sighting is reported on the radio (Radio 0.76.0, RN17). Low risk (lost
    /// work time), so on by default; each station's standing order must allow it too.
    /// </summary>
    public bool sightingsTakeCover = true;

    /// <summary>
    /// Whether a prisoner from a hostile faction who gets hold of a hand-held may call their people through a repeater of ours (Radio 0.123.0;
    /// docs/development/radio-life-on-the-air.md, RN31). High risk (a raid, unseen unless someone listens), so off by default.
    /// </summary>
    public bool prisonerCalls;

    /// <summary>
    /// Whether Radio watch and Radar watch are ticked, once, at the lowest priority for every free colonist able to do them (Radio 0.126.0;
    /// docs/development/radio-everyday-and-radar.md, RE7 and RR1). Low risk (some time at a desk), so on.
    /// </summary>
    public bool watchForEveryone = true;

    /// <summary>
    /// Whether foreign factions' pirate and propaganda stations reach the colony's people (Radio 0.134.0; Ideology only;
    /// docs/development/radio-eme-sstv-propaganda.md, PP1 to PP5). Moderate risk (certainty slowly lost, seen in the Log): on, the owner's card.
    /// </summary>
    public bool propagandaOnAir = true;
    /// <summary>
    /// How far towns' radios differ from one another (Radio 0.199.0; docs/development/living-region.md, LR1; the owner, 4 Dec 2026: "other towns could have a totally different mix"). Towns the
    /// colony has worked keep what they had, whatever is chosen.
    /// </summary>
    public Physics.TownMixing townRadioMix = Physics.TownMixing.Mixed;
    /// <summary>Whether what every town has on the air is known from the start (LR2). Off: it is found out by listening.</summary>
    public bool townRadiosKnown;
    /// <summary>How often things happen to towns' radios by themselves (Radio 0.208.0; LR3): storms, burnt-out sets, raiders, a good year. Low risk (a friend is silent for a week at most, and you are told), so
    /// sometimes. Trade and gifts change towns whatever is chosen.</summary>
    public Physics.TownChanging townChanges = Physics.TownChanging.Sometimes;
    /// <summary>Whether a town that another mod hands to a new owner is followed on the air (Radio 0.208.0; LR30): its voice, its set, the news of it. Moderate risk (a friend may be lost): on, the owner's word.</summary>
    public bool followTownOwners = true;
    /// <summary>How much of other factions' flies over the region, for a radar to see and an air band radio to hear (Radio 0.213.0; docs/development/living-region.md, LR6). No risk: it lands nowhere and attacks nobody.</summary>
    public Physics.SkyTraffic skyTraffic = Physics.SkyTraffic.Some;
    /// <summary>How many trading parties travel between the towns near the colony, as real world objects (Radio 0.350.0; docs/development/living-region.md,
    /// LR32). No risk: they attack nobody. Few, the agent's default for the radio's first rule (performance), until measured.</summary>
    public Physics.GroundTrafficAmount groundTraffic = Physics.GroundTrafficAmount.Few;
    /// <summary>Whether every trading party on the ground is shown, not only those the colony has heard, seen by radar or seen pass (LR34). Off.</summary>
    public bool groundTrafficAllKnown;
    /// <summary>Whether trading parties take the game's own world pathfinder instead of keeping to the roads (LR35, the owner's card). Off: roads.</summary>
    public bool groundTrafficPathfinder;
    /// <summary>Whether a caravan of the player's may attack a trading party it meets (Radio 0.354.0; LR37, the owner's card of 9 Dec 2026: on by default).
    /// Moderate risk, by the player's choice only: the party's faction turns hostile and its allies lose goodwill with the colony.</summary>
    public bool groundTrafficAttack = true;
    /// <summary>How many coasters sail between the ports near the colony, as real ships on the world map (Radio 0.397.0; docs/development/living-region.md,
    /// LR39; the owner's card st4-count: their own setting, few by default). No risk: they attack nobody.</summary>
    public Physics.GroundTrafficAmount seaTraffic = Physics.GroundTrafficAmount.Few;
    /// <summary>Whether factions at war with each other exchange missiles and air strikes now and then (LR11). Low risk (a town's radio is down for a while, and never the colony's loss): on, the record's choice.</summary>
    public bool skyCrossfire = true;

    /// <summary>
    /// Whether, with Anomaly, a colonist listening at night may hear a signal that should not be there (Radio 0.124.0;
    /// docs/development/radio-life-on-the-air.md, RN43): a numbers station, a voice on a dead band, a call from one who died. Mood only, but
    /// off by default, as the record chose.
    /// </summary>
    public bool strangeSignals;

    /// <summary>
    /// Whether the colonist on watch calls the roll of the colony's caravans at 08:00 and 20:00, allies checking in at the same time (Radio
    /// 0.82.0; docs/development/radio-life-on-the-air.md, RN3). Low risk (an ally's missed check-in costs 1 goodwill, seen coming), so on.
    /// </summary>
    public bool rollCall = true;

    /// <summary>
    /// Whether neighbours in reach warn of the weather and a solar flare, and strangers call before they arrive, holding the game's event a
    /// few hours (Radio 0.82.0, RN28 and RN29). No risk: on, so a player who wants the game's own timing can turn it off.
    /// </summary>
    public bool forewarnings = true;

    /// <summary>
    /// Whether a colonist on watch can overhear an approaching raid's radios, holding the raid a while (Radio 0.82.0, RN30 with the least of
    /// EW17). No risk for the player: on.
    /// </summary>
    public bool overhearRaiders = true;

    /// <summary>
    /// Whether a land trader caravan from a town that keeps radios calls ahead, held a few hours, and asks where to come in (Radio 0.339.0, NR9
    /// slice 1a). Low risk: nothing of the player's is at stake. On.
    /// </summary>
    public bool traderCallsAhead = true;

    /// <summary>
    /// Whether a trader's call now and then says someone is hurt on the road, so a colonist with medicine can meet them (Radio 0.340.0, NR9 1c).
    /// Moderate risk: a colonist walks to where they come in. On.
    /// </summary>
    public bool traderHelpOnRoad = true;

    /// <summary>
    /// Whether friendly towns write with production orders: goods by a day at a quoted price, a promise once accepted (Radio 0.340.0, MD3). Moderate
    /// risk: an accepted order missed costs goodwill. On.
    /// </summary>
    public bool townOrders = true;

    /// <summary>
    /// Whether goods can be ordered from towns, by radio or from a town's page: their caravan brings them, or the town holds them for collection
    /// (Radio 0.341.0, MD17). Low risk: the colony pays only for what it buys; a missed collection costs 2 goodwill. On.
    /// </summary>
    public bool townGoods = true;

    /// <summary>
    /// Whether a lost order's couriers call for help instead (Radio 0.349.0, MD17 #3): the town radios that they are under attack on the road, and a
    /// caravan of the colony's that gets there within the window can save them and the goods. High risk (colonists sent can die); on by the owner's
    /// word (9 Dec 2026), for the first-load setup wizard to put before every player.
    /// </summary>
    public bool saveAmbushedCouriers = true;

    /// <summary>
    /// Whether the colony can join towns' credit unions and keep silver there, with its Ledger page on the bottom bar (Radio 0.342.0, MD18).
    /// Moderate risk: when a town falls, part of the account is lost. On.
    /// </summary>
    public bool creditUnions = true;
    /// <summary>MD18 slice D (Radio 0.356.0): loans from credit unions. Moderate risk (a missed loan costs goodwill and a town's trust); on, the owner's card.</summary>
    public bool creditUnionLoans = true;
    /// <summary>MD18 (Radio 0.359.0): a long-overdue heavy loan brings the lender's collectors on a visit; the owner's exception to the storyteller rule.</summary>
    public bool debtCollectors = true;
    /// <summary>MD17 #4 (Radio 0.345.0): towns remember what the colony orders. Low risk: on.</summary>
    public bool marketsRemember = true;
    /// <summary>The living economy (Radio 0.367.0; docs/development/living-economy.md, EC1): every town measured, booms and recessions from what
    /// happened, never dice; it sets what loans cost. Low risk (dearer loans in hard times, shown before taking): on.</summary>
    public bool livingEconomy = true;
    /// <summary>The share market (Radio 0.630.0; docs/development/world/stock-market.md, slices sx-s1 to sx-s4): shares in towns and papers of factions, bought and sold
    /// through credit unions, priced by what each town really had left over. Risk moderate (silver lost in a bad year, seen coming): on. Switched off with shares held, they are
    /// bought back at their last price.</summary>
    public bool shares = true;
    /// <summary>Shares in the colony itself (Radio 0.631.0, SX21 to SX24): risk moderate and only for a colony that sells some: on.</summary>
    public bool colonyShares = true;
    /// <summary>Those who hold more than half of the colony can make demands that must be met (SX25). Risk high: off.</summary>
    public bool holdersRule;
    /// <summary>Betting on what happens (Radio 0.631.0, SX26 to SX31, SX33): risk moderate, at most 200 silver a question and a sum each person is allowed: on.</summary>
    public bool betting = true;
    /// <summary>A betting habit (SX34 to SX36): risk moderate, slow and seen coming: on.</summary>
    public bool bettingHabit = true;
    /// <summary>EC6: every town's economy shown on the Ledger, not only those heard on the radio or told of (the owner's card 9). Off.</summary>
    public bool economyAllKnown;
    /// <summary>World industry (Radio 0.518.0; docs/development/world-industry.md, slice 1): each quadrum, every town's goods made and lacked by family,
    /// and deals between towns, worked out as sums and shown on the Ledger's Industry page. Since slice 2's piece 6 (Radio 0.520.0) what a town's deals
    /// bring above or below its usual moves its fortunes; it moves no price, stock or trip yet. On. Runs only with the living economy.</summary>
    public bool worldIndustry = true;
    /// <summary>How far unseen trade reaches (Radio 0.519.0; world industry slice 2, piece 1, IN18): deals between any towns, only those near the colony's
    /// homes, or none, so prices follow each town's own goods alone. The owner made it a setting; the steps are the agent's. Everywhere.</summary>
    public IndustryReach worldIndustryReach = IndustryReach.Everywhere;
    /// <summary>How strongly prices move with towns' goods (Radio 0.519.0; slice 2, piece 1, EC8): none, gentle, ordinary (0.8 to 1.2, the owner's
    /// default, EC8's card 10) or wide. Stock and silver are to follow it (wi2-stock-spread). Piece 1 only shows the prices: nothing in the game reads them yet.</summary>
    public GoodsPriceStrength economyPriceSpan = GoodsPriceStrength.Ordinary;
    /// <summary>How many years the almanac keeps (Radio 0.401.0; the owner's card of 11 Dec 2026: it was a fixed 20); the colony gazette's
    /// archive is to follow it (docs/development/colony-gazette.md, GZ6). Fewer years let the oldest go at the next year's end.</summary>
    public int almanacYears = 20; // AlmanacRule.YearsKept, written out so the settings reference can read it
    /// <summary>GZ19 (Radio 0.406.0; the owner's card of 12 Dec 2026, "Stencil typed at desk, with the option for players who wish to disable said step
    /// as a setting"): the stencil duplicator prints from a stencil typed at the typewriter desk. Off, it prints the newest issue with none, and the
    /// stencil bills are gone. Read at start-up, so a change takes effect after a restart. On.</summary>
    public bool gazetteStencils = true;
    /// <summary>Client states (Radio 0.408.0; docs/development/client-states-wars-diplomacy.md, slice 1): towns the colony founds or takes, under its
    /// protection, with a measured loyalty. The owner's card of 12 Dec 2026: a setting to switch them off. On.</summary>
    public bool clientStates = true;
    /// <summary>World wars may begin (Radio 0.428.0; docs/development/client-states-wars-diplomacy.md, WW12, the owner's card of 12 Dec 2026): a war between
    /// two factions may grow into a World War of ours, with a prelude and the colony's choice to join or stay out. Risk moderate. Never while RimPacts
    /// is active. On.</summary>
    public bool worldWarsMayBegin = true;
    /// <summary>Wars may begin among the world's factions (Radio 0.458.0; client-states-wars-diplomacy.md, WA13): a pair of other factions whose tension
    /// passes the line, the stronger with hope, goes to war. Risk low: it changes the world around the colony, never its homes. Off, none begins between
    /// other factions; wars already begun go on. On.</summary>
    public bool warsMayBegin = true;
    /// <summary>How warlike the world is (Radio 0.458.0; WA13, the owner's words of 13 Dec 2026: "This should most definitely be a setting with
    /// explanations given for each and 0.5 is the default"): the line a pair's tension must pass for a war to begin. Grudges and hard borders (0.5).</summary>
    public Phobos.Framework.Rules.Warlike warlike = Phobos.Framework.Rules.Warlike.Grudges;
    /// <summary>Factions may declare war on the colony (Radio 0.468.0; client-states-wars-diplomacy.md, WA7, WA13, the owner's card 3 of 13 Dec 2026: "Yes,
    /// with a setting, on"): a neighbour past the line with hope against the colony warns by radio, then declares at the next quadrum. Risk moderate: it turns
    /// a faction hostile with a cause, but never adds a raid, which stays the storyteller's. Off, only the colony declares. On.</summary>
    public bool factionsMayDeclareOnColony = true;
    /// <summary>PL2 (Radio 0.386.0): how many people a year may come to the colony's door from towns they left in long hard times, through the game's
    /// own "wanderer joins"; 0 sends none. The owner's answer "yes, a few, behind a setting"; 2, agent default.</summary>
    public float peopleToColony = 2f;
    /// <summary>Crop insurance (Radio 0.391.0, CI1 to CI5): towns insure each other's harvests through their faction's pool, and the colony may insure its
    /// own tile's at a credit union. Low risk (towns pay a little in good times and are paid in bad; the colony's policy is its choice): on.</summary>
    public bool cropInsurance = true;
    /// <summary>Supply contracts (Radio 0.392.0, CC1 to CC5): after a hard quadrum, towns you have heard of ask by letter for medicine, lime, fertiliser or
    /// fuel. Low risk (each ask is the player's to take or leave; a war good's goodwill cost is said first): on.</summary>
    public bool supplyContracts = true;

    /// <summary>
    /// Whether a colonist on a hand-held with loose stacks around them, far out, calls a loop vehicle to pick up the load (Radio 0.83.0, RN18;
    /// needs Vehicle Framework and the route kit). Low risk (a loop runs late), so on.
    /// </summary>
    public bool callForLoad = true;

    /// <summary>
    /// Whether a crewless vehicle waiting at a friendly town to trade calls the colony's best negotiator to a radio that reaches it (Radio
    /// 0.136.0; docs/development/autonomous-vehicles.md, step 11, the owner's cards of 1 Dec 2026). Low risk (a colonist leaves ordinary
    /// work for a while; nothing is traded without the player), so on.
    /// </summary>
    public bool tradeByRadio = true;

    /// <summary>
    /// Whether the station's Log tab shows the log as a station logbook's columns (date, UTC, call, band, mode, report, power, remarks) rather
    /// than by day (Radio 0.93.0; the owner's card of 30 Nov 2026, "Both, switchable"). Set by the toggle on the tab itself and remembered; off,
    /// by day, as the game's own logbooks read.
    /// </summary>
    public bool logbookColumns;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref displayMode, "displayMode", DisplayMode.Plain);
        Scribe_Values.Look(ref metresPerCell, "metresPerCell", 1f);
        Scribe_Values.Look(ref inTouchThought, "inTouchThought", true);
        Scribe_Values.Look(ref seaLetters, "PhobosRadio_SeaLetters", true);
        Scribe_Values.Look(ref terminalNoise, "terminalNoise", true);
        Scribe_Values.Look(ref deskWaterfall, "deskWaterfall", false);
        Scribe_Values.Look(ref stationBatteriesWear, "stationBatteriesWear", true);
        Scribe_Values.Look(ref stationBatteriesFreeze, "stationBatteriesFreeze", true);
        Scribe_Values.Look(ref strongSignalsSpoilTelevision, "strongSignalsSpoilTelevision", true);
        Scribe_Collections.Look(ref adviceOff, "adviceOff", LookMode.Value);
        adviceOff ??= new List<string>();
        Scribe_Values.Look(ref factionAdvice, "factionAdvice", true);
        Scribe_Values.Look(ref neighbourCalls, "neighbourCalls", true);
        Scribe_Values.Look(ref farCallDays, "farCallDays", 10);
        Scribe_Values.Look(ref callHostiles, "callHostiles", true);
        Scribe_Values.Look(ref dareHostiles, "dareHostiles", false);
        Scribe_Values.Look(ref relayMastLosses, "relayMastLosses", false);
        Scribe_Values.Look(ref alliesWarnOfRaids, "alliesWarnOfRaids", true);
        Scribe_Values.Look(ref wordOfMouthRaidWarnings, "wordOfMouthRaidWarnings", true);
        Scribe_Values.Look(ref radarHoldsRaids, "radarHoldsRaids", true);
        Scribe_Values.Look(ref airDefenceFiresAtUnidentified, "airDefenceFiresAtUnidentified");
        Scribe_Values.Look(ref airZonesFire, "airZonesFire", true);
        Scribe_Values.Look(ref enemiesBluff, "enemiesBluff", true);
        Scribe_Values.Look(ref samCountermeasures, "samCountermeasures", true);
        Scribe_Values.Look(ref airDefenceEngagesInbound, "airDefenceEngagesInbound", true);
        Scribe_Values.Look(ref orbitFoundOnlyByRadar, "orbitFoundOnlyByRadar");
        Scribe_Values.Look(ref orbitShownOnlyWhileCovered, "orbitShownOnlyWhileCovered");
        Scribe_Values.Look(ref radarFindsHiddenPlaces, "radarFindsHiddenPlaces", true);
        Scribe_Values.Look(ref missilesStrikeOrbit, "missilesStrikeOrbit", true);
        Scribe_Values.Look(ref allHearOrbitStrike, "allHearOrbitStrike");
        Scribe_Values.Look(ref satelliteLapMinutes, "satelliteLapMinutes", 360);
        Scribe_Values.Look(ref orbitalHomesCircle, "orbitalHomesCircle", true);
        Scribe_Values.Look(ref satellitesAge, "satellitesAge", true);
        Scribe_Values.Look(ref othersLaunchSatellites, "othersLaunchSatellites", true);
        Scribe_Values.Look(ref reconMemoryFull, "reconMemoryFull", StoreFull.OldestGoes);
        Scribe_Values.Look(ref betterAimedRaids, "betterAimedRaids", true);
        Scribe_Values.Look(ref personaCoresGoRogue, "personaCoresGoRogue");
        Scribe_Values.Look(ref dataSpeed, "dataSpeed", Physics.DataSpeedChoice.Shannon);
        Scribe_Values.Look(ref rainFadesMicrowave, "rainFadesMicrowave", true);
        Scribe_Values.Look(ref thunderstormsCrackleOnHf, "thunderstormsCrackleOnHf", true);
        Scribe_Values.Look(ref strangersWrite, "strangersWrite", true);
        Scribe_Values.Look(ref enemiesReadMail, "enemiesReadMail");
        Scribe_Values.Look(ref falseLetters, "falseLetters");
        Scribe_Values.Look(ref mostTherapy, "mostTherapy", Physics.TherapyForm.Video);
        Scribe_Values.Look(ref mailBusy, "mailBusy", Physics.MailBusy.Normal);
        Scribe_Values.Look(ref careGoodwillFloor, "careGoodwillFloor", Physics.CareMailRule.DefaultFloor);
        Scribe_Values.Look(ref telescopeResearch, "telescopeResearch", Services.TelescopeResearch.Strong);
        Scribe_Values.Look(ref radarSeesRocks, "radarSeesRocks", true);
        Scribe_Values.Look(ref oddSignalDanger, "oddSignalDanger", true);
        Scribe_Values.Look(ref radarShowsGravship, "radarShowsGravship", true);
        Scribe_Values.Look(ref showMicrowaveBeams, "showMicrowaveBeams", true);
        Scribe_Values.Look(ref jointResearch, "jointResearch", true);
        Scribe_Values.Look(ref jointGoingQuiet, "jointGoingQuiet", true);
        Scribe_Values.Look(ref studyCopiedSchematics, "studyCopiedSchematics");
        Scribe_Values.Look(ref expeditionsPerYear, "expeditionsPerYear", 1);
        Scribe_Values.Look(ref contestsPerYear, "contestsPerYear", 4);
        Scribe_Values.Look(ref contestCrowding, "contestCrowding", true);
        Scribe_Values.Look(ref radarNoiseOnHf, "radarNoiseOnHf", true);
        Scribe_Values.Look(ref overHorizonTownNoise, "overHorizonTownNoise", true);
        Scribe_Values.Look(ref carriedRadarHeard, "carriedRadarHeard", true);
        Scribe_Values.Look(ref listenersAmbushTraders, "listenersAmbushTraders", true);
        Scribe_Values.Look(ref jammingReachesRadios, "jammingReachesRadios", true);
        Scribe_Values.Look(ref alliesResentJamming, "alliesResentJamming", true);
        Scribe_Values.Look(ref jammersCanBeFound, "jammersCanBeFound", true);
        Scribe_Values.Look(ref emittersCanBeFound, "emittersCanBeFound");
        Scribe_Values.Look(ref machineNoiseDepth, "machineNoiseDepth", Physics.NoiseGuessDepth.Everything);
        Scribe_Values.Look(ref gentlerMachineNoiseOnHf, "gentlerMachineNoiseOnHf", false);
        Scribe_Values.Look(ref ownCallsign, "ownCallsign", "");
        Scribe_Values.Look(ref consoleNeedsReach, "consoleNeedsReach", false);
        Scribe_Values.Look(ref hfGreyLine, "hfGreyLine", false);
        Scribe_Values.Look(ref hfSkipRings, "hfSkipRings", false);
        Scribe_Values.Look(ref hfFlareWash, "hfFlareWash", false);
        Scribe_Values.Look(ref hfBeaconMarks, "hfBeaconMarks", false);
        ownCallsign ??= "";
        Scribe_Values.Look(ref talkOnAir, "talkOnAir", true);
        Scribe_Values.Look(ref helpCallsSendHelp, "helpCallsSendHelp", true);
        Scribe_Values.Look(ref sightingsTakeCover, "sightingsTakeCover", true);
        Scribe_Values.Look(ref prisonerCalls, "prisonerCalls", false);
        Scribe_Values.Look(ref watchForEveryone, "watchForEveryone", true);
        Scribe_Values.Look(ref propagandaOnAir, "propagandaOnAir", true);
        Scribe_Values.Look(ref townRadioMix, "townRadioMix", Physics.TownMixing.Mixed);
        Scribe_Values.Look(ref townRadiosKnown, "townRadiosKnown", false);
        Scribe_Values.Look(ref townChanges, "townChanges", Physics.TownChanging.Sometimes);
        Scribe_Values.Look(ref followTownOwners, "followTownOwners", true);
        Scribe_Values.Look(ref skyTraffic, "skyTraffic", Physics.SkyTraffic.Some);
        Scribe_Values.Look(ref maydayCalls, "maydayCalls", MaydayCalling.Always);
        Scribe_Values.Look(ref groundTraffic, "groundTraffic", Physics.GroundTrafficAmount.Few);
        Scribe_Values.Look(ref groundTrafficAllKnown, "groundTrafficAllKnown");
        Scribe_Values.Look(ref groundTrafficPathfinder, "groundTrafficPathfinder");
        Scribe_Values.Look(ref groundTrafficAttack, "groundTrafficAttack", true);
        Scribe_Values.Look(ref seaTraffic, "seaTraffic", Physics.GroundTrafficAmount.Few);
        Scribe_Values.Look(ref skyCrossfire, "skyCrossfire", true);
        Scribe_Values.Look(ref strangeSignals, "strangeSignals", false);
        Scribe_Values.Look(ref rollCall, "rollCall", true);
        Scribe_Values.Look(ref forewarnings, "forewarnings", true);
        Scribe_Values.Look(ref overhearRaiders, "overhearRaiders", true);
        Scribe_Values.Look(ref traderCallsAhead, "traderCallsAhead", true);
        Scribe_Values.Look(ref traderHelpOnRoad, "traderHelpOnRoad", true);
        Scribe_Values.Look(ref townOrders, "townOrders", true);
        Scribe_Values.Look(ref townGoods, "townGoods", true);
        Scribe_Values.Look(ref saveAmbushedCouriers, "saveAmbushedCouriers", true);
        Scribe_Values.Look(ref creditUnions, "creditUnions", true);
        Scribe_Values.Look(ref creditUnionLoans, "creditUnionLoans", true);
        Scribe_Values.Look(ref debtCollectors, "debtCollectors", true);
        Scribe_Values.Look(ref marketsRemember, "marketsRemember", true);
        Scribe_Values.Look(ref livingEconomy, "livingEconomy", true);
        Scribe_Values.Look(ref shares, "shares", true);
        Scribe_Values.Look(ref colonyShares, "colonyShares", true);
        Scribe_Values.Look(ref holdersRule, "holdersRule", false);
        Scribe_Values.Look(ref betting, "betting", true);
        Scribe_Values.Look(ref bettingHabit, "bettingHabit", true);
        Scribe_Values.Look(ref economyAllKnown, "economyAllKnown");
        Scribe_Values.Look(ref worldIndustry, "worldIndustry", true);
        Scribe_Values.Look(ref worldIndustryReach, "worldIndustryReach", IndustryReach.Everywhere);
        Scribe_Values.Look(ref economyPriceSpan, "economyPriceSpan", GoodsPriceStrength.Ordinary);
        Scribe_Values.Look(ref almanacYears, "almanacYears", 20);
        Scribe_Values.Look(ref gazetteStencils, "gazetteStencils", true);
        Scribe_Values.Look(ref clientStates, "clientStates", true);
        Scribe_Values.Look(ref worldWarsMayBegin, "worldWarsMayBegin", true);
        Scribe_Values.Look(ref warsMayBegin, "warsMayBegin", true);
        Scribe_Values.Look(ref warlike, "warlike", Phobos.Framework.Rules.Warlike.Grudges);
        Scribe_Values.Look(ref factionsMayDeclareOnColony, "factionsMayDeclareOnColony", true);
        Scribe_Values.Look(ref peopleToColony, "peopleToColony", 2f);
        Scribe_Values.Look(ref cropInsurance, "cropInsurance", true);
        Scribe_Values.Look(ref supplyContracts, "supplyContracts", true);
        Scribe_Values.Look(ref callForLoad, "callForLoad", true);
        Scribe_Values.Look(ref tradeByRadio, "tradeByRadio", true);
        Scribe_Values.Look(ref logbookColumns, "logbookColumns", false);
    }
}

public class RadioMod : SettingsBookMod
{
    public static RadioSettings Settings { get; private set; } = new();

    /// <summary>Every setting's default, read by the settings pages and the setup wizard.</summary>
    static readonly RadioSettings Defaults = new();

    /// <summary>The radio's log, through D'thorga Framework's shared logger (adopted in Radio 0.45.0).</summary>
    public static readonly Phobos.Logging.PhobosLog Logger = Phobos.Framework.Logging.Logs.For("D'thorga Radio Framework");

    /// <summary>The mod's folder (Radio 0.62.0: HF's tables ship in it).</summary>
    public static ModContentPack? ContentPack { get; private set; }

    public RadioMod(ModContentPack content) : base(content)
    {
        ContentPack = content;
        AddSettingsPages();
        Settings = GetSettings<RadioSettings>();
        // Radio 0.427.0 (computers kit, CK13): recon pictures at home are files of the home's store.
        Phobos.Framework.Computing.DataFiles.Register(Recon.ReconFiles.Instance);
        // Radio 0.429.0: copies, lessons and drawings waiting to be printed, too.
        Phobos.Framework.Computing.DataFiles.Register(Services.PrintFiles.Instance);
        // Radio 0.609.0: and the logs of what it overheard.
        Phobos.Framework.Computing.DataFiles.Register(Traffic.InterceptFiles.Instance);
        // Radio 0.623.0: somebody whose mind is in another body now is followed there.
        Services.PeopleFollow.Listen();
        // Radio 0.609.0 (NR6, NR10): one of a raid carries its radio, and calls home if it goes badly.
        Phobos.Framework.WorldMap.ColonyHarms.AttackersCame += Services.RaidOperators.Came;
        // Radio 0.597.0: goods another mod of ours hands to a town, as a boat's price paid partly in goods is, count as brought there (YD27).
        Phobos.Framework.WorldMap.ColonyDeliveries.Listen(static (town, goods) => Services.ColonyTrade.Record(town, System.Array.Empty<(ThingDef Thing, int Count, float Worth)>(), goods));
        // Radio 0.446.0: a persona core's restraint falls, and keepers are wanted, only while its rogue setting is on.
        Phobos.Framework.Computing.ComputerMinds.Unrest = static () => Settings.personaCoresGoRogue;
        // Radio 0.53.0: the radio's own patches (the raid warning), each switched off by itself if its target is gone.
        HarmonyPatchApplier.ApplyEach(new Harmony(content.PackageId), typeof(RadioMod).Assembly, "[D'thorga Radio Framework]");
        RegisterSetup();
        // Slice 14 of the 6 Dec 2026 round: the jammer buildings join D'thorga Framework's one list of emitters, which the noise snapshot reads.
        Phobos.Framework.Emitters.EmitterList.Register(Services.Jammers.OnMap);
        // Radio 0.443.0: a radar-guided missile in flight, of any side, as its guidance link.
        Phobos.Framework.Emitters.EmitterList.Register(MissilesInFlight.OnMap);
        // Radio 0.442.0: a launched rocket's telemetry is listened for every few seconds of its flight; nothing runs while none flies.
        Phobos.Framework.Persistence.GameComponent_PhobosPartStore.Every(Physics.TelemetryRule.LookEveryTicks, "D'thorga Radio Framework (launch telemetry)",
            Services.LaunchTelemetry.Look);
        // Radio 0.455.0 (MS3): the evening before a meteor shower's peak, a letter; asked once a game hour.
        Phobos.Framework.Persistence.GameComponent_PhobosPartStore.Every(RimWorld.GenDate.TicksPerHour, "D'thorga Radio Framework (meteor showers)", Services.RadioMeteorScatter.Look);
        // Radio 0.331.0: direction finding, a mast's array and the vehicles' sets alike, takes its bearings on the net's tick.
        Services.RadioNet.Ticked += Services.DirectionFinding.Tick;

        // Radio 0.276.0 (docs/development/nuclear-pulse-and-radio.md, PU8): a large nuclear burst darkens the sky for HF.
        Services.NuclearSky.Listen();
        // Radio 0.300.0 (PU1, PU12, PU17): a nuclear burst's pulse on the map and in the region.
        Services.RadioPulse.Listen();
    }

    /// <summary>Remembers how the Log tab shows the log (Radio 0.93.0): the logbook's columns, or by day; written to the settings file at once.</summary>
    public static void RememberLogbookColumns(bool columns)
    {
        if (Settings.logbookColumns == columns) return;
        Settings.logbookColumns = columns;
        LoadedModManager.GetMod<RadioMod>()?.WriteSettings();
    }

    static readonly StoreFull[] ReconMemoryChoices = { StoreFull.OldestGoes, StoreFull.Waits };
    /// <summary>Round values for the setup wizard's metres per cell (Radio 0.55.0); the settings window's slider still takes any half metre.</summary>
    /// <summary>The round figures offered as buttons in the settings window: the furniture's, walking speed's (about 26 m) and between.</summary>
    static readonly float[] MetresFigures = { 1f, 2f, 5f, 10f, 20f, 26f };
    static readonly float[] PeopleFigures = { 0f, 1f, 2f, 5f, 10f };
    static readonly float[] SetupMetres = { 0.5f, 1f, 2f, 3f, 5f, 10f, 20f, 30f };

    /// <summary>The settings D'thorga Framework's setup wizard offers (Radio 0.55.0), with the labels this mod's settings window shows.</summary>
    void RegisterSetup()
    {
        RadioSettings defaults = Defaults;
        Phobos.Framework.Setup.SetupSettings.Choice("radio.metresPerCell", this,
            () => "PhobosRadio_SetupMetresLabel".Translate(),
            () => "PhobosRadio_SettingMetresPerCellDesc".Translate(), () => Settings.metresPerCell, x => Settings.metresPerCell = x,
            defaults.metresPerCell, SetupMetres, x => "PhobosRadio_SetupMetres".Translate(x.ToString("0.#").Named("METRES")));
        Phobos.Framework.Setup.SetupSettings.Choice("radio.displayMode", this, () => "PhobosRadio_SettingDisplayMode".Translate(), null,
            () => Settings.displayMode, x => Settings.displayMode = x, defaults.displayMode,
            (DisplayMode[])System.Enum.GetValues(typeof(DisplayMode)), x => ("PhobosRadio_DisplayMode" + x).Translate());
        Phobos.Framework.Setup.SetupSettings.Choice("radio.townRadioMix", this, () => "PhobosRadio_SettingTownRadioMix".Translate(), () => "PhobosRadio_SettingTownRadioMixDesc".Translate(),
            () => Settings.townRadioMix, x => Settings.townRadioMix = x, defaults.townRadioMix,
            (Physics.TownMixing[])System.Enum.GetValues(typeof(Physics.TownMixing)), x => ("PhobosRadio_TownMixing" + x).Translate());
        Tick("radio.townRadiosKnown", "PhobosRadio_SettingTownRadiosKnown", () => Settings.townRadiosKnown, x => Settings.townRadiosKnown = x, defaults.townRadiosKnown);
        Phobos.Framework.Setup.SetupSettings.Choice("radio.townChanges", this, () => "PhobosRadio_SettingTownChanges".Translate(), () => "PhobosRadio_SettingTownChangesDesc".Translate(),
            () => Settings.townChanges, x => Settings.townChanges = x, defaults.townChanges,
            (Physics.TownChanging[])System.Enum.GetValues(typeof(Physics.TownChanging)), x => ("PhobosRadio_TownChanging" + x).Translate());
        Tick("radio.followTownOwners", "PhobosRadio_SettingFollowTownOwners", () => Settings.followTownOwners, x => Settings.followTownOwners = x, defaults.followTownOwners);
        Phobos.Framework.Setup.SetupSettings.Choice("radio.skyTraffic", this, () => "PhobosRadio_SettingSkyTraffic".Translate(), () => "PhobosRadio_SettingSkyTrafficDesc".Translate(),
            () => Settings.skyTraffic, x => Settings.skyTraffic = x, defaults.skyTraffic,
            (Physics.SkyTraffic[])System.Enum.GetValues(typeof(Physics.SkyTraffic)), x => ("PhobosRadio_SkyTraffic" + x).Translate());
        // Radio 0.595.0 (AM10): registered, and kept to the settings window (config/setup-coverage.json says why).
        Phobos.Framework.Setup.SetupSettings.Choice("radio.maydayCalls", this, () => "PhobosRadio_SettingMaydayCalls".Translate(), () => "PhobosRadio_SettingMaydayCallsDesc".Translate(),
            () => Settings.maydayCalls, x => Settings.maydayCalls = x, defaults.maydayCalls,
            (MaydayCalling[])System.Enum.GetValues(typeof(MaydayCalling)), x => ("PhobosRadio_MaydayCalling" + x).Translate());
        Tick("radio.skyCrossfire", "PhobosRadio_SettingSkyCrossfire", () => Settings.skyCrossfire, x => Settings.skyCrossfire = x, defaults.skyCrossfire);
        Phobos.Framework.Setup.SetupSettings.Choice("radio.groundTraffic", this, () => "PhobosRadio_SettingGroundTraffic".Translate(), () => "PhobosRadio_SettingGroundTrafficDesc".Translate(),
            () => Settings.groundTraffic, x => Settings.groundTraffic = x, defaults.groundTraffic,
            (Physics.GroundTrafficAmount[])System.Enum.GetValues(typeof(Physics.GroundTrafficAmount)), x => ("PhobosRadio_GroundTraffic" + x).Translate());
        Phobos.Framework.Setup.SetupSettings.Choice("radio.seaTraffic", this, () => "PhobosRadio_SettingSeaTraffic".Translate(), () => "PhobosRadio_SettingSeaTrafficDesc".Translate(),
            () => Settings.seaTraffic, x => Settings.seaTraffic = x, defaults.seaTraffic,
            (Physics.GroundTrafficAmount[])System.Enum.GetValues(typeof(Physics.GroundTrafficAmount)), x => ("PhobosRadio_SeaTraffic" + x).Translate());
        Tick("radio.terminalNoise", "PhobosRadio_SettingTerminalNoise", () => Settings.terminalNoise, x => Settings.terminalNoise = x, defaults.terminalNoise);
        // Slice wz-s1: the wizard asks which machines are noisy, computers among them, and whether things in orbit stay hidden until found.
        Phobos.Framework.Setup.SetupSettings.Choice("radio.machineNoiseDepth", this, () => "PhobosRadio_SettingMachineNoiseDepth".Translate(), null,
            () => Settings.machineNoiseDepth, x => Settings.machineNoiseDepth = x, defaults.machineNoiseDepth,
            (Physics.NoiseGuessDepth[])System.Enum.GetValues(typeof(Physics.NoiseGuessDepth)), x => ("PhobosRadio_MachineNoiseDepth" + x).Translate());
        Tick("radio.orbitFoundOnlyByRadar", "PhobosRadio_SettingOrbitFoundOnlyByRadar", () => Settings.orbitFoundOnlyByRadar, x => Settings.orbitFoundOnlyByRadar = x,
            defaults.orbitFoundOnlyByRadar);
        Tick("radio.strongSignalsSpoilTelevision", "PhobosRadio_SettingStrongSignalsSpoilTelevision", () => Settings.strongSignalsSpoilTelevision,
            x => Settings.strongSignalsSpoilTelevision = x, defaults.strongSignalsSpoilTelevision);
        Tick("radio.stationBatteriesWear", "PhobosRadio_SettingStationBatteriesWear", () => Settings.stationBatteriesWear,
            x => Settings.stationBatteriesWear = x, defaults.stationBatteriesWear);
        Tick("radio.stationBatteriesFreeze", "PhobosRadio_SettingStationBatteriesFreeze", () => Settings.stationBatteriesFreeze,
            x => Settings.stationBatteriesFreeze = x, defaults.stationBatteriesFreeze);
        Tick("radio.alliesWarnOfRaids", "PhobosRadio_SettingAlliesWarnOfRaids", () => Settings.alliesWarnOfRaids, x => Settings.alliesWarnOfRaids = x,
            defaults.alliesWarnOfRaids);
        Tick("radio.wordOfMouthRaidWarnings", "PhobosRadio_SettingWordOfMouthRaidWarnings", () => Settings.wordOfMouthRaidWarnings,
            x => Settings.wordOfMouthRaidWarnings = x, defaults.wordOfMouthRaidWarnings);
        Tick("radio.radarHoldsRaids", "PhobosRadio_SettingRadarHoldsRaids", () => Settings.radarHoldsRaids, x => Settings.radarHoldsRaids = x,
            defaults.radarHoldsRaids);
        Tick("radio.airDefenceEngagesInbound", "PhobosRadio_SettingAirDefenceEngagesInbound", () => Settings.airDefenceEngagesInbound,
            x => Settings.airDefenceEngagesInbound = x, defaults.airDefenceEngagesInbound);
        Tick("radio.airDefenceFiresAtUnidentified", "PhobosRadio_SettingAirDefenceFiresAtUnidentified", () => Settings.airDefenceFiresAtUnidentified,
            x => Settings.airDefenceFiresAtUnidentified = x, defaults.airDefenceFiresAtUnidentified);
        Tick("radio.airZonesFire", "PhobosRadio_SettingAirZonesFire", () => Settings.airZonesFire, x => Settings.airZonesFire = x, defaults.airZonesFire);
        Tick("radio.enemiesBluff", "PhobosRadio_SettingEnemiesBluff", () => Settings.enemiesBluff, x => Settings.enemiesBluff = x, defaults.enemiesBluff);
        Tick("radio.strangersWrite", "PhobosRadio_SettingStrangersWrite", () => Settings.strangersWrite, x => Settings.strangersWrite = x, defaults.strangersWrite);
        Tick("radio.enemiesReadMail", "PhobosRadio_SettingEnemiesReadMail", () => Settings.enemiesReadMail, x => Settings.enemiesReadMail = x, defaults.enemiesReadMail);
        Tick("radio.falseLetters", "PhobosRadio_SettingFalseLetters", () => Settings.falseLetters, x => Settings.falseLetters = x, defaults.falseLetters);
        Phobos.Framework.Setup.SetupSettings.Choice("radio.mostTherapy", this, () => "PhobosRadio_SettingMostTherapy".Translate(), () => "PhobosRadio_SettingMostTherapyDesc".Translate(),
            () => Settings.mostTherapy, x => Settings.mostTherapy = x, defaults.mostTherapy, (Physics.TherapyForm[])System.Enum.GetValues(typeof(Physics.TherapyForm)), x => ("PhobosRadio_MostTherapy" + x).Translate());
        Phobos.Framework.Setup.SetupSettings.Choice("radio.mailBusy", this, () => "PhobosRadio_SettingMailBusy".Translate(), () => "PhobosRadio_SettingMailBusyDesc".Translate(),
            () => Settings.mailBusy, x => Settings.mailBusy = x, defaults.mailBusy, (Physics.MailBusy[])System.Enum.GetValues(typeof(Physics.MailBusy)), x => ("PhobosRadio_MailBusy" + x).Translate());
        Tick("radio.rainFadesMicrowave", "PhobosRadio_SettingRainFadesMicrowave", () => Settings.rainFadesMicrowave, x => Settings.rainFadesMicrowave = x,
            defaults.rainFadesMicrowave);
        Tick("radio.thunderstormsCrackleOnHf", "PhobosRadio_SettingThunderstormsCrackleOnHf", () => Settings.thunderstormsCrackleOnHf,
            x => Settings.thunderstormsCrackleOnHf = x, defaults.thunderstormsCrackleOnHf);
        Tick("radio.jointResearch", "PhobosRadio_SettingJointResearch", () => Settings.jointResearch, x => Settings.jointResearch = x, defaults.jointResearch);
        Tick("radio.jointGoingQuiet", "PhobosRadio_SettingJointGoingQuiet", () => Settings.jointGoingQuiet, x => Settings.jointGoingQuiet = x, defaults.jointGoingQuiet);
        Tick("radio.studyCopiedSchematics", "PhobosRadio_SettingStudyCopiedSchematics", () => Settings.studyCopiedSchematics, x => Settings.studyCopiedSchematics = x,
            defaults.studyCopiedSchematics);
        Tick("radio.listenersAmbushTraders", "PhobosRadio_SettingListenersAmbushTraders", () => Settings.listenersAmbushTraders,
            x => Settings.listenersAmbushTraders = x, defaults.listenersAmbushTraders);
        Tick("radio.jammingReachesRadios", "PhobosRadio_SettingJammingReachesRadios", () => Settings.jammingReachesRadios,
            x => Settings.jammingReachesRadios = x, defaults.jammingReachesRadios);
        Tick("radio.alliesResentJamming", "PhobosRadio_SettingAlliesResentJamming", () => Settings.alliesResentJamming,
            x => Settings.alliesResentJamming = x, defaults.alliesResentJamming);
        Tick("radio.jammersCanBeFound", "PhobosRadio_SettingJammersCanBeFound", () => Settings.jammersCanBeFound,
            x => Settings.jammersCanBeFound = x, defaults.jammersCanBeFound);
        Tick("radio.emittersCanBeFound", "PhobosRadio_SettingEmittersCanBeFound", () => Settings.emittersCanBeFound,
            x => Settings.emittersCanBeFound = x, defaults.emittersCanBeFound);
        Tick("radio.consoleNeedsReach", "PhobosRadio_SettingConsoleNeedsReach", () => Settings.consoleNeedsReach, x => Settings.consoleNeedsReach = x,
            defaults.consoleNeedsReach);
        Tick("radio.relayMastLosses", "PhobosRadio_SettingRelayMastLosses", () => Settings.relayMastLosses, x => Settings.relayMastLosses = x,
            defaults.relayMastLosses);
        Tick("radio.talkOnAir", "PhobosRadio_SettingTalkOnAir", () => Settings.talkOnAir, x => Settings.talkOnAir = x, defaults.talkOnAir);
        Tick("radio.helpCallsSendHelp", "PhobosRadio_SettingHelpCallsSendHelp", () => Settings.helpCallsSendHelp, x => Settings.helpCallsSendHelp = x,
            defaults.helpCallsSendHelp);
        Tick("radio.sightingsTakeCover", "PhobosRadio_SettingSightingsTakeCover", () => Settings.sightingsTakeCover, x => Settings.sightingsTakeCover = x,
            defaults.sightingsTakeCover);
        Tick("radio.rollCall", "PhobosRadio_SettingRollCall", () => Settings.rollCall, x => Settings.rollCall = x, defaults.rollCall);
        Tick("radio.forewarnings", "PhobosRadio_SettingForewarnings", () => Settings.forewarnings, x => Settings.forewarnings = x, defaults.forewarnings);
        Tick("radio.overhearRaiders", "PhobosRadio_SettingOverhearRaiders", () => Settings.overhearRaiders, x => Settings.overhearRaiders = x,
            defaults.overhearRaiders);
        Tick("radio.traderCallsAhead", "PhobosRadio_SettingTraderCallsAhead", () => Settings.traderCallsAhead, x => Settings.traderCallsAhead = x,
            defaults.traderCallsAhead);
        Tick("radio.traderHelpOnRoad", "PhobosRadio_SettingTraderHelpOnRoad", () => Settings.traderHelpOnRoad, x => Settings.traderHelpOnRoad = x,
            defaults.traderHelpOnRoad);
        Tick("radio.townOrders", "PhobosRadio_SettingTownOrders", () => Settings.townOrders, x => Settings.townOrders = x, defaults.townOrders);
        Tick("radio.townGoods", "PhobosRadio_SettingTownGoods", () => Settings.townGoods, x => Settings.townGoods = x, defaults.townGoods);
        Tick("radio.saveAmbushedCouriers", "PhobosRadio_SettingSaveCouriers", () => Settings.saveAmbushedCouriers, x => Settings.saveAmbushedCouriers = x,
            defaults.saveAmbushedCouriers);
        Tick("radio.creditUnions", "PhobosRadio_SettingCreditUnions", () => Settings.creditUnions, x => Settings.creditUnions = x, defaults.creditUnions);
        Tick("radio.creditUnionLoans", "PhobosRadio_SettingCreditUnionLoans", () => Settings.creditUnionLoans, x => Settings.creditUnionLoans = x, defaults.creditUnionLoans);
        Tick("radio.debtCollectors", "PhobosRadio_SettingDebtCollectors", () => Settings.debtCollectors, x => Settings.debtCollectors = x, defaults.debtCollectors);
        Tick("radio.marketsRemember", "PhobosRadio_SettingMarketsRemember", () => Settings.marketsRemember, x => Settings.marketsRemember = x, defaults.marketsRemember);
        Tick("radio.livingEconomy", "PhobosRadio_SettingLivingEconomy", () => Settings.livingEconomy, x => Settings.livingEconomy = x, defaults.livingEconomy);
        Tick("radio.shares", "PhobosRadio_SettingShares", () => Settings.shares, x => Settings.shares = x, defaults.shares);
        Tick("radio.colonyShares", "PhobosRadio_SettingColonyShares", () => Settings.colonyShares, x => Settings.colonyShares = x, defaults.colonyShares);
        Tick("radio.holdersRule", "PhobosRadio_SettingHoldersRule", () => Settings.holdersRule, x => Settings.holdersRule = x, defaults.holdersRule);
        Tick("radio.betting", "PhobosRadio_SettingBetting", () => Settings.betting, x => Settings.betting = x, defaults.betting);
        Tick("radio.bettingHabit", "PhobosRadio_SettingBettingHabit", () => Settings.bettingHabit, x => Settings.bettingHabit = x, defaults.bettingHabit);
        Tick("radio.worldIndustry", "PhobosRadio_SettingWorldIndustry", () => Settings.worldIndustry, x => Settings.worldIndustry = x, defaults.worldIndustry);
        Phobos.Framework.Setup.SetupSettings.Choice("radio.worldIndustryReach", this, () => "PhobosRadio_SettingWorldIndustryReach".Translate(),
            () => "PhobosRadio_SettingWorldIndustryReachDesc".Translate(), () => Settings.worldIndustryReach, x => Settings.worldIndustryReach = x,
            defaults.worldIndustryReach, (IndustryReach[])System.Enum.GetValues(typeof(IndustryReach)), x => ("PhobosRadio_IndustryReach" + x).Translate());
        Tick("radio.clientStates", "PhobosRadio_SettingClientStates", () => Settings.clientStates, x => Settings.clientStates = x, defaults.clientStates);
        Tick("radio.worldWarsMayBegin", "PhobosRadio_SettingWorldWarsMayBegin", () => Settings.worldWarsMayBegin, x => Settings.worldWarsMayBegin = x, defaults.worldWarsMayBegin);
        Tick("radio.warsMayBegin", "PhobosRadio_SettingWarsMayBegin", () => Settings.warsMayBegin, x => Settings.warsMayBegin = x, defaults.warsMayBegin);
        Phobos.Framework.Setup.SetupSettings.Choice("radio.warlike", this, () => "PhobosRadio_SettingWarlike".Translate(), WarlikeTip,
            () => Settings.warlike, x => Settings.warlike = x, defaults.warlike, (Phobos.Framework.Rules.Warlike[])System.Enum.GetValues(typeof(Phobos.Framework.Rules.Warlike)),
            x => ("PhobosRadio_Warlike" + x).Translate());
        Tick("radio.factionsMayDeclareOnColony", "PhobosRadio_SettingFactionsMayDeclare", () => Settings.factionsMayDeclareOnColony,
            x => Settings.factionsMayDeclareOnColony = x, defaults.factionsMayDeclareOnColony);
        Tick("radio.cropInsurance", "PhobosRadio_SettingCropInsurance", () => Settings.cropInsurance, x => Settings.cropInsurance = x, defaults.cropInsurance);
        Tick("radio.supplyContracts", "PhobosRadio_SettingSupplyContracts", () => Settings.supplyContracts, x => Settings.supplyContracts = x, defaults.supplyContracts);
        Tick("radio.callForLoad", "PhobosRadio_SettingCallForLoad", () => Settings.callForLoad, x => Settings.callForLoad = x, defaults.callForLoad);
        Tick("radio.tradeByRadio", "PhobosRadio_SettingTradeByRadio", () => Settings.tradeByRadio, x => Settings.tradeByRadio = x, defaults.tradeByRadio);
        Tick("radio.watchForEveryone", "PhobosRadio_SettingWatchForEveryone", () => Settings.watchForEveryone, x => Settings.watchForEveryone = x,
            defaults.watchForEveryone);
        Tick("radio.propagandaOnAir", "PhobosRadio_SettingPropaganda", () => Settings.propagandaOnAir, x => Settings.propagandaOnAir = x,
            defaults.propagandaOnAir);
        Tick("radio.prisonerCalls", "PhobosRadio_SettingPrisonerCalls", () => Settings.prisonerCalls, x => Settings.prisonerCalls = x, defaults.prisonerCalls);
        Phobos.Framework.Setup.SetupSettings.Choice("radio.telescopeResearch", this, () => "PhobosRadio_SettingTelescopeResearch".Translate(),
            () => "PhobosRadio_SettingTelescopeResearchDesc".Translate(), () => Settings.telescopeResearch, x => Settings.telescopeResearch = x, defaults.telescopeResearch,
            (Services.TelescopeResearch[])System.Enum.GetValues(typeof(Services.TelescopeResearch)), x => ("PhobosRadio_TelescopeResearch" + x).Translate());
        Tick("radio.radarSeesRocks", "PhobosRadio_SettingRadarSeesRocks", () => Settings.radarSeesRocks, x => Settings.radarSeesRocks = x, defaults.radarSeesRocks);
        Tick("radio.oddSignalDanger", "PhobosRadio_SettingOddSignalDanger", () => Settings.oddSignalDanger, x => Settings.oddSignalDanger = x, defaults.oddSignalDanger);
        if (Services.TelescopeGravships.RadarCouldBeSeen)
            Tick("radio.radarShowsGravship", "PhobosRadio_SettingRadarShowsGravship", () => Settings.radarShowsGravship, x => Settings.radarShowsGravship = x, defaults.radarShowsGravship);
        Tick("radio.strangeSignals", "PhobosRadio_SettingStrangeSignals", () => Settings.strangeSignals, x => Settings.strangeSignals = x, defaults.strangeSignals);
        Tick("radio.orbitalHomesCircle", "PhobosRadio_SettingOrbitalHomesCircle", () => Settings.orbitalHomesCircle, x => Settings.orbitalHomesCircle = x,
            defaults.orbitalHomesCircle);
    }

    /// <summary>How warlike the world is (WA13): the setting's explanation, its three lines from the rules Def.</summary>
    static string WarlikeTip()
    {
        Phobos.Framework.Rules.WarFigures f = RadioRulesDef.Current.wars;
        return "PhobosRadio_SettingWarlikeDesc".Translate(f.quietLine.ToString("0.##").Named("QUIET"), f.grudgesLine.ToString("0.##").Named("GRUDGES"),
            f.restlessLine.ToString("0.##").Named("RESTLESS")).Resolve();
    }

    /// <summary>One choice of how warlike the world is, explained, with its line from the rules Def.</summary>
    static string WarlikeChoiceTip(Phobos.Framework.Rules.Warlike warlike)
    {
        string line = Phobos.Framework.Rules.WarTensionRule.Line(warlike, RadioRulesDef.Current.wars).ToString("0.##");
        return warlike switch
        {
            Phobos.Framework.Rules.Warlike.Quiet => "PhobosRadio_WarlikeQuietDesc".Translate(line.Named("LINE")).Resolve(),
            Phobos.Framework.Rules.Warlike.Restless => "PhobosRadio_WarlikeRestlessDesc".Translate(line.Named("LINE")).Resolve(),
            _ => "PhobosRadio_WarlikeGrudgesDesc".Translate(line.Named("LINE")).Resolve(),
        };
    }

    void Tick(string id, string key, System.Func<bool> get, System.Action<bool> set, bool byDefault) =>
        Phobos.Framework.Setup.SetupSettings.Tick(id, this, () => key.Translate(), () => (key + "Desc").Translate(), get, set, byDefault);

    static readonly SettingsBook SettingsPages = SettingsBook.For("PhobosDthorga.RadioFramework", () => "PhobosRadio_SettingsCategory".Translate());
    protected override SettingsBook Book => SettingsPages;

    /// <summary>
    /// The settings window as every other D'thorga mod lays it out (Radio 0.72.1; the owner's choice of 20 Nov 2026 for every mod, which the
    /// radio, then on the back burner, had waited for): pages down the left, search over every page, Changed only, and a reset per page.
    /// The single list it replaced had no scroll, so the settings below the window's edge could be found by search but never reached.
    /// </summary>
    void AddSettingsPages()
    {
        // The switches for what people write by themselves are the Framework's, and stand beside the other mail settings here (Radio 0.224.0).
        Phobos.Framework.Correspondence.CorrespondenceSwitches.ShownElsewhere = true;
        SettingsPages.Join(this).AlsoWrites(static () => Phobos.Framework.FrameworkMod.Instance)
            .Add(new SettingsPage("general", 0f, () => "PhobosRadio_PageGeneral".Translate(), DrawGeneral))
            .Add(new SettingsPage("colonists", 10f, () => "PhobosRadio_PageColonists".Translate(), DrawColonists))
            .Add(new SettingsPage("stations", 20f, () => "PhobosRadio_PageStations".Translate(), DrawStations))
            .Add(new SettingsPage("calling", 30f, () => "PhobosRadio_PageCalling".Translate(), DrawCalling))
            .Add(new SettingsPage("warnings", 32f, () => "PhobosRadio_PageWarnings".Translate(), DrawWarnings))
            .Add(new SettingsPage("trade", 34f, () => "PhobosRadio_PageTrade".Translate(), DrawTrade))
            .Add(new SettingsPage("wars", 36f, () => "PhobosRadio_PageWars".Translate(), DrawWars))
            .Add(new SettingsPage("mail", 38f, () => "PhobosRadio_PageMail".Translate(), DrawMail))
            .Add(new SettingsPage("radar", 50f, () => "PhobosRadio_PageRadar".Translate(), DrawRadar))
            .Add(new SettingsPage("space", 60f, () => "PhobosRadio_PageSpace".Translate(), DrawSpace))
            .Add(new SettingsPage("worldmap", 70f, () => "PhobosRadio_PageWorldMap".Translate(), DrawWorldMap));
    }

    static void DrawGeneral(SettingsList list)
    {
        RadioSettings s = Settings;
        list.Section("PhobosRadio_SectionDisplay".Translate());
        list.Radio("PhobosRadio_SettingDisplayMode".Translate(), ref s.displayMode, Defaults.displayMode,
            (DisplayMode[])System.Enum.GetValues(typeof(DisplayMode)), m => ("PhobosRadio_DisplayMode" + m).Translate(),
            m => ("PhobosRadio_DisplayMode" + m + "Desc").Translate());
        list.Section("PhobosRadio_SectionMapScale".Translate());
        list.Slider("PhobosRadio_SettingMetresPerCell".Translate(s.metresPerCell.ToString("0.0").Named("METRES")), ref s.metresPerCell,
            Defaults.metresPerCell, 0.5f, 30f, "PhobosRadio_SettingMetresPerCellDesc".Translate(), x => Mathf.Round(x * 2f) / 2f);
        list.Figures(ref s.metresPerCell, MetresFigures, x => "PhobosRadio_SetupMetres".Translate(x.ToString("0.#").Named("METRES")));
        // Radio 0.62.0: the colony's own callsign on its QSL cards; empty works one out.
        list.Section("PhobosRadio_SectionQsl".Translate());
        CallsignRow(list, s);
    }

    /// <summary>The callsign's text box: a row the page draws itself, so it resets itself too.</summary>
    static void CallsignRow(SettingsList list, RadioSettings s)
    {
        if (list.Resetting) s.ownCallsign = Defaults.ownCallsign;
        string label = "PhobosRadio_SettingOwnCallsign".Translate();
        string tip = "PhobosRadio_SettingOwnCallsignDesc".Translate();
        if (list.CustomRow(label, tip, s.ownCallsign != Defaults.ownCallsign, CallsignRowHeight) is not { } row) return;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(row.LeftHalf(), label);
        Text.Anchor = TextAnchor.UpperLeft;
        s.ownCallsign = Phobos.Radio.Physics.QslRule.CleanCallsign(Widgets.TextField(row.RightHalf().ContractedBy(0f, 3f), s.ownCallsign));
        list.Note(tip);
    }

    const float CallsignRowHeight = 30f;

    static void DrawColonists(SettingsList list)
    {
        RadioSettings s = Settings;
        list.Section("PhobosRadio_SectionMood".Translate());
        list.Check("PhobosRadio_SettingInTouchThought".Translate(), ref s.inTouchThought, Defaults.inTouchThought,
            "PhobosRadio_SettingInTouchThoughtDesc".Translate());
        list.Check("PhobosRadio_SettingSeaLetters".Translate(), ref s.seaLetters, Defaults.seaLetters, "PhobosRadio_SettingSeaLettersDesc".Translate());
        // Radio 0.63.0: colonists talk on the air by themselves, on until turned off.
        list.Section("PhobosRadio_SectionTalk".Translate());
        list.Check("PhobosRadio_SettingTalkOnAir".Translate(), ref s.talkOnAir, Defaults.talkOnAir, "PhobosRadio_SettingTalkOnAirDesc".Translate());
        // Radio 0.134.0 (PP1 to PP5): with Ideology, foreign stations' broadcasts, on until turned off.
        if (ModsConfig.IdeologyActive)
            list.Check("PhobosRadio_SettingPropaganda".Translate(), ref s.propagandaOnAir, Defaults.propagandaOnAir, "PhobosRadio_SettingPropagandaDesc".Translate());
        // Radio 0.124.0 (RN43): with Anomaly, signals that should not be there, off until turned on.
        if (ModsConfig.AnomalyActive)
            list.Check("PhobosRadio_SettingStrangeSignals".Translate(), ref s.strangeSignals, Defaults.strangeSignals, "PhobosRadio_SettingStrangeSignalsDesc".Translate());
        // Radio 0.76.0 (RN16, RN17): acting on what is heard, each on until turned off.
        list.Section("PhobosRadio_SectionActing".Translate());
        // Radio 0.126.0 (RE7, RR1): radio and radar watch for everyone, ticked once at the lowest priority.
        list.Check("PhobosRadio_SettingWatchForEveryone".Translate(), ref s.watchForEveryone, Defaults.watchForEveryone,
            "PhobosRadio_SettingWatchForEveryoneDesc".Translate());
        list.Check("PhobosRadio_SettingHelpCallsSendHelp".Translate(), ref s.helpCallsSendHelp, Defaults.helpCallsSendHelp,
            "PhobosRadio_SettingHelpCallsSendHelpDesc".Translate());
        list.Check("PhobosRadio_SettingSightingsTakeCover".Translate(), ref s.sightingsTakeCover, Defaults.sightingsTakeCover,
            "PhobosRadio_SettingSightingsTakeCoverDesc".Translate());
        // Radio 0.82.0 (RN3): the network's roll call, on until turned off.
        list.Section("PhobosRadio_SectionNetwork".Translate());
        list.Check("PhobosRadio_SettingRollCall".Translate(), ref s.rollCall, Defaults.rollCall, "PhobosRadio_SettingRollCallDesc".Translate());
        // Radio 0.83.0 (RN18): a call for a loop vehicle to pick up a load, on until turned off.
        list.Check("PhobosRadio_SettingCallForLoad".Translate(), ref s.callForLoad, Defaults.callForLoad, "PhobosRadio_SettingCallForLoadDesc".Translate());
        // Radio 0.136.0 (autonomous vehicles, step 11): the best negotiator called to the radio for a crewless vehicle at a town, on until turned off.
        list.Check("PhobosRadio_SettingTradeByRadio".Translate(), ref s.tradeByRadio, Defaults.tradeByRadio, "PhobosRadio_SettingTradeByRadioDesc".Translate());
        // Radio 0.123.0 (RN31): prisoners who get hold of a radio, high risk, off until turned on.
        list.Check("PhobosRadio_SettingPrisonerCalls".Translate(), ref s.prisonerCalls, Defaults.prisonerCalls, "PhobosRadio_SettingPrisonerCallsDesc".Translate());
        // Radio 0.118.0: DX expeditions, by preset (docs/development/radio-contests-and-expeditions.md).
        list.Section("PhobosRadio_SectionOnTheAir".Translate());
        list.Radio("PhobosRadio_SettingExpeditions".Translate(), ref s.expeditionsPerYear, Defaults.expeditionsPerYear,
            Services.RadioExpeditions.PerYearPresets, n => ("PhobosRadio_SettingExpeditions" + n).Translate(), tip: "PhobosRadio_SettingExpeditionsDesc".Translate());
        // Radio 0.119.0: contests, by preset, and their crowding.
        list.Radio("PhobosRadio_SettingContests".Translate(), ref s.contestsPerYear, Defaults.contestsPerYear,
            Services.RadioContests.PerYearPresets, n => ("PhobosRadio_SettingContests" + n).Translate(), tip: "PhobosRadio_SettingContestsDesc".Translate());
        using (list.Needs(s.contestsPerYear > 0, "PhobosRadio_SettingContests".Translate()))
        {
            list.Check("PhobosRadio_SettingContestCrowding".Translate(), ref s.contestCrowding, Defaults.contestCrowding,
                "PhobosRadio_SettingContestCrowdingDesc".Translate());
        }
    }

    static void DrawStations(SettingsList list)
    {
        RadioSettings s = Settings;
        list.Section("PhobosRadio_SectionNoise".Translate());
        // Radio 0.115.0 (row MN8): how far the radio guesses machine noise; everything, strays included, until changed.
        list.Radio("PhobosRadio_SettingMachineNoiseDepth".Translate(), ref s.machineNoiseDepth, Defaults.machineNoiseDepth,
            (Physics.NoiseGuessDepth[])System.Enum.GetValues(typeof(Physics.NoiseGuessDepth)),
            d => ("PhobosRadio_MachineNoiseDepth" + d).Translate(), d => ("PhobosRadio_MachineNoiseDepth" + d + "Desc").Translate());
        // Radio 0.117.0 (row MN5): machine noise by band, as measured until turned gentler.
        list.Check("PhobosRadio_SettingGentlerMachineNoiseOnHf".Translate(), ref s.gentlerMachineNoiseOnHf, Defaults.gentlerMachineNoiseOnHf,
            "PhobosRadio_SettingGentlerMachineNoiseOnHfDesc".Translate());
        list.Check("PhobosRadio_SettingTerminalNoise".Translate(), ref s.terminalNoise, Defaults.terminalNoise,
            "PhobosRadio_SettingTerminalNoiseDesc".Translate());
        // Radio 0.110.0: TVI, a station's strong signal spoiling a nearby television; on until turned off.
        list.Check("PhobosRadio_SettingStrongSignalsSpoilTelevision".Translate(), ref s.strongSignalsSpoilTelevision,
            Defaults.strongSignalsSpoilTelevision, "PhobosRadio_SettingStrongSignalsSpoilTelevisionDesc".Translate());
        // Radio 0.202.0: the colony's own over-the-horizon radar, heard on HF until turned off.
        list.Check("PhobosRadio_SettingRadarNoiseOnHf".Translate(), ref s.radarNoiseOnHf, Defaults.radarNoiseOnHf, "PhobosRadio_SettingRadarNoiseOnHfDesc".Translate());
        // Slice 35 of the 6 Dec 2026 round (GAT12): a receiver beside a town hears its noise, on until turned off.
        list.Check("PhobosRadio_SettingOverHorizonTownNoise".Translate(), ref s.overHorizonTownNoise, Defaults.overHorizonTownNoise,
            "PhobosRadio_SettingOverHorizonTownNoiseDesc".Translate());
        // Radio 0.564.0: and thunderstorms on HF.
        list.Check("PhobosRadio_SettingThunderstormsCrackleOnHf".Translate(), ref s.thunderstormsCrackleOnHf, Defaults.thunderstormsCrackleOnHf,
            "PhobosRadio_SettingThunderstormsCrackleOnHfDesc".Translate());
        list.Section("PhobosRadio_SectionJamming".Translate());
        // Radio 0.45.0: a jammer's noise drowns radios nearby, on until turned off.
        list.Check("PhobosRadio_SettingJammingReachesRadios".Translate(), ref s.jammingReachesRadios, Defaults.jammingReachesRadios,
            "PhobosRadio_SettingJammingReachesRadiosDesc".Translate());
        using (list.Needs(s.jammingReachesRadios, "PhobosRadio_SettingJammingReachesRadios".Translate()))
        {
            // Slice 14 of the 6 Dec 2026 round: allies take offence at jamming that drowns their towns' radios, on until turned off.
            list.Check("PhobosRadio_SettingAlliesResentJamming".Translate(), ref s.alliesResentJamming, Defaults.alliesResentJamming,
                "PhobosRadio_SettingAlliesResentJammingDesc".Translate(RadioRulesDef.Current.jammerAlliesWarnHours.Named("WARN"),
                    RadioRulesDef.Current.jammerAlliesHoursPerGoodwill.Named("EVERY")));
        }
        // Radio 0.327.0 (slice 21): other factions find our jammers, on until turned off.
        list.Check("PhobosRadio_SettingJammersCanBeFound".Translate(), ref s.jammersCanBeFound, Defaults.jammersCanBeFound,
            "PhobosRadio_SettingJammersCanBeFoundDesc".Translate(RadioRulesDef.Current.jammerFoundBearingHours.Named("BEARING"),
                RadioRulesDef.Current.jammerFoundFixHours.Named("FIX")));
        // Radio 0.336.0 (RD17): our radars and stations found too, off until turned on.
        list.Check("PhobosRadio_SettingEmittersCanBeFound".Translate(), ref s.emittersCanBeFound, Defaults.emittersCanBeFound,
            "PhobosRadio_SettingEmittersCanBeFoundDesc".Translate((CompRadar.BurstShare * 100f).ToString("0").Named("SHARE")));
        list.Section("PhobosRadio_SectionDesk".Translate());
        list.Check("PhobosRadio_SettingDeskWaterfall".Translate(), ref s.deskWaterfall, Defaults.deskWaterfall,
            "PhobosRadio_SettingDeskWaterfallDesc".Translate());
        // Radio 0.87.0: the station battery's lead-acid wear and freezing, as the vehicles' house battery; both on until turned off.
        list.Section("PhobosRadio_SectionBattery".Translate());
        list.Check("PhobosRadio_SettingStationBatteriesWear".Translate(), ref s.stationBatteriesWear, Defaults.stationBatteriesWear,
            "PhobosRadio_SettingStationBatteriesWearDesc".Translate());
        list.Check("PhobosRadio_SettingStationBatteriesFreeze".Translate(), ref s.stationBatteriesFreeze, Defaults.stationBatteriesFreeze,
            "PhobosRadio_SettingStationBatteriesFreezeDesc".Translate());
        // Radio 0.37.0: relay masts wear and can be raided, off until turned on.
        list.Section("PhobosRadio_SectionRelays".Translate());
        list.Check("PhobosRadio_SettingRelayMastLosses".Translate(), ref s.relayMastLosses, Defaults.relayMastLosses,
            "PhobosRadio_SettingRelayMastLossesDesc".Translate());
        // Radio 0.142.0: how a data link's speed is worked out; all three offered (the owner's answer of 3 Dec 2026).
        list.Section("PhobosRadio_SectionData".Translate());
        list.Radio("PhobosRadio_SettingDataSpeed".Translate(), ref s.dataSpeed, Defaults.dataSpeed,
            (Physics.DataSpeedChoice[])System.Enum.GetValues(typeof(Physics.DataSpeedChoice)), c => ("PhobosRadio_DataSpeed" + c).Translate(),
            c => ("PhobosRadio_DataSpeed" + c + "Desc").Translate());
        // Radio 0.151.0: rain on microwave links.
        list.Check("PhobosRadio_SettingRainFadesMicrowave".Translate(), ref s.rainFadesMicrowave, Defaults.rainFadesMicrowave,
            "PhobosRadio_SettingRainFadesMicrowaveDesc".Translate());
    }

    static void DrawCalling(SettingsList list)
    {
        RadioSettings s = Settings;
        list.Section("PhobosRadio_SectionAdvice".Translate());
        // Radio 0.23.0: a riskier kind of advice by radio has its own switch, on until turned off.
        foreach (RadioAdviceDef advice in DefDatabase<RadioAdviceDef>.AllDefsListForReading)
        {
            if (!advice.ownSetting) continue;
            bool on = !s.adviceOff.Contains(advice.defName);
            if (!list.Check(advice.settingLabel ?? advice.LabelCap.ToString(), ref on, true, advice.settingDescription)) continue;
            if (on) s.adviceOff.Remove(advice.defName);
            else if (!s.adviceOff.Contains(advice.defName)) s.adviceOff.Add(advice.defName);
        }
        // Radio 0.26.0: another faction's doctor by radio, on until turned off.
        list.Check("PhobosRadio_SettingFactionAdvice".Translate(), ref s.factionAdvice, Defaults.factionAdvice,
            "PhobosRadio_SettingFactionAdviceDesc".Translate());
        list.Section("PhobosRadio_SectionFactions".Translate());
        // Radio 0.36.0: neighbours asking for help by radio, on until turned off.
        list.Check("PhobosRadio_SettingNeighbourCalls".Translate(), ref s.neighbourCalls, Defaults.neighbourCalls,
            "PhobosRadio_SettingNeighbourCallsDesc".Translate());
        // Radio 0.595.0 (AM10): who decides whether an aircraft with every engine out calls Mayday.
        list.Radio("PhobosRadio_SettingMaydayCalls".Translate(), ref s.maydayCalls, Defaults.maydayCalls, (MaydayCalling[])System.Enum.GetValues(typeof(MaydayCalling)),
            x => ("PhobosRadio_MaydayCalling" + x).Translate(),
            x => ("PhobosRadio_MaydayCalling" + x + "Desc").Translate(MaydayRule.SalvageTiles.Named("TILES")), "PhobosRadio_SettingMaydayCallsDesc".Translate());
        // Radio 0.138.0 (HP3): far factions calling by HF, by preset.
        list.Radio("PhobosRadio_SettingFarCalls".Translate(), ref s.farCallDays, Defaults.farCallDays,
            Services.RadioFarCalls.DaysPresets, days => ("PhobosRadio_SettingFarCalls" + days).Translate(), tip: "PhobosRadio_SettingFarCallsDesc".Translate());
        // Radio 0.138.0 (HP4): hostile factions called, on until turned off; dared, off until turned on.
        list.Check("PhobosRadio_SettingCallHostiles".Translate(), ref s.callHostiles, Defaults.callHostiles, "PhobosRadio_SettingCallHostilesDesc".Translate());
        using (list.Needs(s.callHostiles, "PhobosRadio_SettingCallHostiles".Translate()))
        {
            list.Check("PhobosRadio_SettingDareHostiles".Translate(), ref s.dareHostiles, Defaults.dareHostiles, "PhobosRadio_SettingDareHostilesDesc".Translate());
        }
        // Radio 0.64.0: the comms console needs the radio's reach (S3), off until turned on.
        list.Check("PhobosRadio_SettingConsoleNeedsReach".Translate(), ref s.consoleNeedsReach, Defaults.consoleNeedsReach,
            "PhobosRadio_SettingConsoleNeedsReachDesc".Translate());
        list.Section("PhobosRadio_SectionTownRadios".Translate());
        // Radio 0.199.0: each town's own mix of radios, and whether it is known from the start.
        list.Radio("PhobosRadio_SettingTownRadioMix".Translate(), ref s.townRadioMix, Defaults.townRadioMix, (Physics.TownMixing[])System.Enum.GetValues(typeof(Physics.TownMixing)),
            x => ("PhobosRadio_TownMixing" + x).Translate(), x => ("PhobosRadio_TownMixing" + x + "Desc").Translate(), "PhobosRadio_SettingTownRadioMixDesc".Translate());
        using (list.Needs(s.townRadioMix != Physics.TownMixing.Alike, "PhobosRadio_SettingTownRadioMix".Translate()))
        {
            list.Check("PhobosRadio_SettingTownRadiosKnown".Translate(), ref s.townRadiosKnown, Defaults.townRadiosKnown, "PhobosRadio_SettingTownRadiosKnownDesc".Translate());
        }
        // Radio 0.208.0: what happens to towns' radios by itself, and towns that change hands.
        list.Radio("PhobosRadio_SettingTownChanges".Translate(), ref s.townChanges, Defaults.townChanges, (Physics.TownChanging[])System.Enum.GetValues(typeof(Physics.TownChanging)),
            x => ("PhobosRadio_TownChanging" + x).Translate(), x => ("PhobosRadio_TownChanging" + x + "Desc").Translate(), "PhobosRadio_SettingTownChangesDesc".Translate());
        list.Check("PhobosRadio_SettingFollowTownOwners".Translate(), ref s.followTownOwners, Defaults.followTownOwners, "PhobosRadio_SettingFollowTownOwnersDesc".Translate());
    }

    /// <summary>What tells the colony of a raid before it comes (Radio 0.627.0: the settings had stood on two pages).</summary>
    static void DrawWarnings(SettingsList list)
    {
        RadioSettings s = Settings;
        list.Section("PhobosRadio_SectionWarnedByOthers".Translate());
        // Radio 0.53.0: calling other factions by radio.
        list.Check("PhobosRadio_SettingAlliesWarnOfRaids".Translate(), ref s.alliesWarnOfRaids, Defaults.alliesWarnOfRaids,
            "PhobosRadio_SettingAlliesWarnOfRaidsDesc".Translate());
        // Radio 0.81.0 (RN45): word of mouth from travellers and towns the radio does not reach, on until turned off.
        list.Check("PhobosRadio_SettingWordOfMouthRaidWarnings".Translate(), ref s.wordOfMouthRaidWarnings, Defaults.wordOfMouthRaidWarnings,
            "PhobosRadio_SettingWordOfMouthRaidWarningsDesc".Translate());
        // Radio 0.82.0 (RN30, RN28, RN29): raiders overheard, and neighbours and strangers calling ahead, each on until turned off.
        list.Check("PhobosRadio_SettingOverhearRaiders".Translate(), ref s.overhearRaiders, Defaults.overhearRaiders,
            "PhobosRadio_SettingOverhearRaidersDesc".Translate());
        list.Check("PhobosRadio_SettingForewarnings".Translate(), ref s.forewarnings, Defaults.forewarnings,
            "PhobosRadio_SettingForewarningsDesc".Translate());
        // Radio 0.74.0: a radar's early warning holds a drop or air raid back, on until turned off.
        list.Section("PhobosRadio_SectionRadarWarning".Translate());
        list.Check("PhobosRadio_SettingRadarHoldsRaids".Translate(), ref s.radarHoldsRaids, Defaults.radarHoldsRaids,
            "PhobosRadio_SettingRadarHoldsRaidsDesc".Translate());
    }

    static void DrawTrade(SettingsList list)
    {
        RadioSettings s = Settings;
        list.Section("PhobosRadio_SectionTraders".Translate());
        // Radio 0.339.0 (NR9): traders call ahead by radio, on until turned off.
        list.Check("PhobosRadio_SettingTraderCallsAhead".Translate(), ref s.traderCallsAhead, Defaults.traderCallsAhead,
            "PhobosRadio_SettingTraderCallsAheadDesc".Translate());
        using (list.Needs(s.traderCallsAhead, "PhobosRadio_SettingTraderCallsAhead".Translate()))
        {
            list.Check("PhobosRadio_SettingTraderHelpOnRoad".Translate(), ref s.traderHelpOnRoad, Defaults.traderHelpOnRoad,
                "PhobosRadio_SettingTraderHelpOnRoadDesc".Translate());
        }
        list.Check("PhobosRadio_SettingListenersAmbushTraders".Translate(), ref s.listenersAmbushTraders, Defaults.listenersAmbushTraders,
            "PhobosRadio_SettingListenersAmbushTradersDesc".Translate());
        list.Check("PhobosRadio_SettingTownOrders".Translate(), ref s.townOrders, Defaults.townOrders, "PhobosRadio_SettingTownOrdersDesc".Translate());
        list.Check("PhobosRadio_SettingTownGoods".Translate(), ref s.townGoods, Defaults.townGoods, "PhobosRadio_SettingTownGoodsDesc".Translate());
        using (list.Needs(s.townGoods, "PhobosRadio_SettingTownGoods".Translate()))
        {
            list.Check("PhobosRadio_SettingSaveCouriers".Translate(), ref s.saveAmbushedCouriers, Defaults.saveAmbushedCouriers, "PhobosRadio_SettingSaveCouriersDesc".Translate());
        }
        list.Check("PhobosRadio_SettingMarketsRemember".Translate(), ref s.marketsRemember, Defaults.marketsRemember, "PhobosRadio_SettingMarketsRememberDesc".Translate());
        list.Section("PhobosRadio_SectionCredit".Translate());
        list.Check("PhobosRadio_SettingCreditUnions".Translate(), ref s.creditUnions, Defaults.creditUnions, "PhobosRadio_SettingCreditUnionsDesc".Translate());
        using (list.Needs(s.creditUnions, "PhobosRadio_SettingCreditUnions".Translate()))
        {
            list.Check("PhobosRadio_SettingCreditUnionLoans".Translate(), ref s.creditUnionLoans, Defaults.creditUnionLoans, "PhobosRadio_SettingCreditUnionLoansDesc".Translate());
            list.Check("PhobosRadio_SettingDebtCollectors".Translate(), ref s.debtCollectors, Defaults.debtCollectors, "PhobosRadio_SettingDebtCollectorsDesc".Translate());
        }
        list.Section("PhobosRadio_SectionEconomy".Translate());
        // Radio 0.367.0: the living economy (slice 1), on; every town's figures shown, off.
        list.Check("PhobosRadio_SettingLivingEconomy".Translate(), ref s.livingEconomy, Defaults.livingEconomy, "PhobosRadio_SettingLivingEconomyDesc".Translate());
        using (list.Needs(s.livingEconomy, "PhobosRadio_SettingLivingEconomy".Translate()))
        {
            list.Check("PhobosRadio_SettingEconomyAllKnown".Translate(), ref s.economyAllKnown, Defaults.economyAllKnown, "PhobosRadio_SettingEconomyAllKnownDesc".Translate());
            // Radio 0.630.0: the share market (sx-s1 to s4), on.
            list.Check("PhobosRadio_SettingShares".Translate(), ref s.shares, Defaults.shares, "PhobosRadio_SettingSharesDesc".Translate());
            // Radio 0.631.0: shares in the colony itself (sx-s7), on; its holders' power over it, off.
            using (list.Needs(s.shares, "PhobosRadio_SettingShares".Translate()))
            {
                list.Check("PhobosRadio_SettingColonyShares".Translate(), ref s.colonyShares, Defaults.colonyShares, "PhobosRadio_SettingColonySharesDesc".Translate());
                using (list.Needs(s.colonyShares, "PhobosRadio_SettingColonyShares".Translate()))
                    list.Check("PhobosRadio_SettingHoldersRule".Translate(), ref s.holdersRule, Defaults.holdersRule, "PhobosRadio_SettingHoldersRuleDesc".Translate());
            }
            // Radio 0.631.0: betting (sx-s8) and its habit (sx-s9), both on.
            list.Check("PhobosRadio_SettingBetting".Translate(), ref s.betting, Defaults.betting, "PhobosRadio_SettingBettingDesc".Translate());
            using (list.Needs(s.betting, "PhobosRadio_SettingBetting".Translate()))
                list.Check("PhobosRadio_SettingBettingHabit".Translate(), ref s.bettingHabit, Defaults.bettingHabit, "PhobosRadio_SettingBettingHabitDesc".Translate());
            // Radio 0.518.0: world industry (slice 1), on; since 0.520.0 it moves towns' fortunes (slice 2, piece 6), no longer "watch only".
            list.Check("PhobosRadio_SettingWorldIndustry".Translate(), ref s.worldIndustry, Defaults.worldIndustry, "PhobosRadio_SettingWorldIndustryDesc".Translate());
            using (list.Needs(s.worldIndustry, "PhobosRadio_SettingWorldIndustry".Translate()))
            {
                // Radio 0.519.0: world industry slice 2, piece 1: how far unseen trade reaches, and how strongly prices move.
                list.Radio("PhobosRadio_SettingWorldIndustryReach".Translate(), ref s.worldIndustryReach, Defaults.worldIndustryReach,
                    (IndustryReach[])System.Enum.GetValues(typeof(IndustryReach)),
                    x => ("PhobosRadio_IndustryReach" + x).Translate(), x => ("PhobosRadio_IndustryReach" + x + "Desc").Translate(), "PhobosRadio_SettingWorldIndustryReachDesc".Translate());
                list.Radio("PhobosRadio_SettingEconomyPriceSpan".Translate(), ref s.economyPriceSpan, Defaults.economyPriceSpan,
                    (GoodsPriceStrength[])System.Enum.GetValues(typeof(GoodsPriceStrength)),
                    x => ("PhobosRadio_PriceSpan" + x).Translate(), x => ("PhobosRadio_PriceSpan" + x + "Desc").Translate(), "PhobosRadio_SettingEconomyPriceSpanDesc".Translate());
            }
            // Radio 0.392.0: supply contracts (CC1 to CC5), on.
            list.Check("PhobosRadio_SettingSupplyContracts".Translate(), ref s.supplyContracts, Defaults.supplyContracts, "PhobosRadio_SettingSupplyContractsDesc".Translate());
            // Radio 0.391.0: crop insurance (CI1 to CI5), on.
            list.Check("PhobosRadio_SettingCropInsurance".Translate(), ref s.cropInsurance, Defaults.cropInsurance, "PhobosRadio_SettingCropInsuranceDesc".Translate());
            list.Slider("PhobosRadio_SettingPeopleToColony".Translate(((int)Mathf.Round(s.peopleToColony)).Named("COUNT")), ref s.peopleToColony, Defaults.peopleToColony, 0f, 10f,
                "PhobosRadio_SettingPeopleToColonyDesc".Translate(), x => Mathf.Round(x));
            list.Figures(ref s.peopleToColony, PeopleFigures, static x => x.ToString("0"));
        }
    }

    static void DrawWars(SettingsList list)
    {
        RadioSettings s = Settings;
        list.Section("PhobosRadio_SectionClientStates".Translate());
        // Radio 0.408.0: client states (slice 1), on (the owner's card of 12 Dec 2026: a setting, for temporary games while they are tried).
        list.Check("PhobosRadio_SettingClientStates".Translate(), ref s.clientStates, Defaults.clientStates, "PhobosRadio_SettingClientStatesDesc".Translate());
        list.Section("PhobosRadio_SectionWars".Translate());
        // Radio 0.458.0: wars of ours between two factions, from their tension (WA3, WA13), on; and how warlike the world is, each choice explained.
        list.Check("PhobosRadio_SettingWarsMayBegin".Translate(), ref s.warsMayBegin, Defaults.warsMayBegin, "PhobosRadio_SettingWarsMayBeginDesc".Translate());
        list.Radio("PhobosRadio_SettingWarlike".Translate(), ref s.warlike, Defaults.warlike,
            (Phobos.Framework.Rules.Warlike[])System.Enum.GetValues(typeof(Phobos.Framework.Rules.Warlike)), w => ("PhobosRadio_Warlike" + w).Translate(),
            WarlikeChoiceTip, tip: WarlikeTip());
        // Radio 0.468.0: other factions may declare war on the colony (WA7, WA13, the owner's card 3), on.
        list.Check("PhobosRadio_SettingFactionsMayDeclare".Translate(), ref s.factionsMayDeclareOnColony, Defaults.factionsMayDeclareOnColony,
            "PhobosRadio_SettingFactionsMayDeclareDesc".Translate());
        // Radio 0.428.0: a war may grow into a World War of ours (WW12), on (the owner's card of 12 Dec 2026: "Grow from a war, setting on").
        list.Check("PhobosRadio_SettingWorldWarsMayBegin".Translate(), ref s.worldWarsMayBegin, Defaults.worldWarsMayBegin, "PhobosRadio_SettingWorldWarsMayBeginDesc".Translate());
    }

    static void DrawMail(SettingsList list)
    {
        RadioSettings s = Settings;
        // Radio 0.196.0 (docs/development/radio-mail.md, slice 5): who writes.
        list.Section("PhobosRadio_SectionMail".Translate());
        list.Check("PhobosRadio_SettingStrangersWrite".Translate(), ref s.strangersWrite, Defaults.strangersWrite, "PhobosRadio_SettingStrangersWriteDesc".Translate());
        list.Check("PhobosRadio_SettingEnemiesReadMail".Translate(), ref s.enemiesReadMail, Defaults.enemiesReadMail, "PhobosRadio_SettingEnemiesReadMailDesc".Translate());
        list.Check("PhobosRadio_SettingFalseLetters".Translate(), ref s.falseLetters, Defaults.falseLetters, "PhobosRadio_SettingFalseLettersDesc".Translate());
        // Radio 0.224.0: what people take up by themselves, a switch for each kind there is, made from its Def; and what it may cost.
        Phobos.Framework.Correspondence.CorrespondenceSwitches.Draw(list);
        // Radio 0.225.0: how much of it there is.
        list.Radio("PhobosRadio_SettingMailBusy".Translate(), ref s.mailBusy, Defaults.mailBusy, (Physics.MailBusy[])System.Enum.GetValues(typeof(Physics.MailBusy)),
            x => ("PhobosRadio_MailBusy" + x).Translate(), x => ("PhobosRadio_MailBusy" + x + "Desc").Translate(), "PhobosRadio_SettingMailBusyDesc".Translate());
        list.Radio("PhobosRadio_SettingCareGoodwillFloor".Translate(), ref s.careGoodwillFloor, Defaults.careGoodwillFloor, Physics.CareMailRule.Floors,
            floor => (floor >= Physics.CareMailRule.NeverSpend ? "PhobosRadio_CareGoodwillNone".Translate() : "PhobosRadio_CareGoodwillDownTo".Translate(floor.Named("GOODWILL"))).Resolve(),
            tip: "PhobosRadio_SettingCareGoodwillFloorDesc".Translate(RadioRulesDef.Current.factionNeutralGoodwillCost.Named("COST")));
        // Radio 0.222.0: what a counsellor sends back.
        list.Radio("PhobosRadio_SettingMostTherapy".Translate(), ref s.mostTherapy, Defaults.mostTherapy, (Physics.TherapyForm[])System.Enum.GetValues(typeof(Physics.TherapyForm)),
            x => ("PhobosRadio_MostTherapy" + x).Translate(), x => ("PhobosRadio_MostTherapy" + x + "Desc").Translate(), "PhobosRadio_SettingMostTherapyDesc".Translate());
        list.Section("PhobosRadio_SectionNewspaper".Translate());
        // Radio 0.401.0: the almanac's years, by preset (the owner's card of 11 Dec 2026).
        list.Radio("PhobosRadio_SettingAlmanacYears".Translate(), ref s.almanacYears, Defaults.almanacYears,
            Phobos.Framework.Rules.AlmanacRule.YearsKeptPresets, n => "PhobosRadio_SettingAlmanacYearsN".Translate(n.Named("YEARS")), tip: "PhobosRadio_SettingAlmanacYearsDesc".Translate());
        // Radio 0.406.0: the duplicator prints from a typed stencil (GZ19), on; read at start-up.
        list.Check("PhobosRadio_SettingGazetteStencils".Translate(), ref s.gazetteStencils, Defaults.gazetteStencils, "PhobosRadio_SettingGazetteStencilsDesc".Translate());
        list.Section("PhobosRadio_SectionResearch".Translate());
        // Radio 0.160.0: research together with a town by mail, on until turned off.
        list.Check("PhobosRadio_SettingJointResearch".Translate(), ref s.jointResearch, Defaults.jointResearch, "PhobosRadio_SettingJointResearchDesc".Translate());
        using (list.Needs(s.jointResearch, "PhobosRadio_SettingJointResearch".Translate()))
        {
            // Radio 0.171.0 (DL73): the one thing a town does that can cost the colony something, on until turned off.
            list.Check("PhobosRadio_SettingJointGoingQuiet".Translate(), ref s.jointGoingQuiet, Defaults.jointGoingQuiet, "PhobosRadio_SettingJointGoingQuietDesc".Translate());
        }
        // Radio 0.471.0: copied schematics read as research work, while one of their projects is in hand; off.
        list.Check("PhobosRadio_SettingStudyCopiedSchematics".Translate(), ref s.studyCopiedSchematics, Defaults.studyCopiedSchematics,
            "PhobosRadio_SettingStudyCopiedSchematicsDesc".Translate());
        list.Radio("PhobosRadio_SettingTelescopeResearch".Translate(), ref s.telescopeResearch, Defaults.telescopeResearch,
            (Services.TelescopeResearch[])System.Enum.GetValues(typeof(Services.TelescopeResearch)), r => ("PhobosRadio_TelescopeResearch" + r).Translate(),
            tip: "PhobosRadio_SettingTelescopeResearchDesc".Translate());
        list.Section("PhobosRadio_SectionComputers".Translate());
        // Radio 0.446.0: a persona core can go rogue, off (graded high, the owner's card of 13 Dec 2026).
        list.Check("PhobosRadio_SettingPersonaCoresGoRogue".Translate(), ref s.personaCoresGoRogue, Defaults.personaCoresGoRogue,
            "PhobosRadio_SettingPersonaCoresGoRogueDesc".Translate());
    }

    static void DrawRadar(SettingsList list)
    {
        RadioSettings s = Settings;
        // Radio 0.213.0: what flies over the region, and what its enemies send at each other.
        list.Section("PhobosRadio_SectionSky".Translate());
        list.Radio("PhobosRadio_SettingSkyTraffic".Translate(), ref s.skyTraffic, Defaults.skyTraffic, (Physics.SkyTraffic[])System.Enum.GetValues(typeof(Physics.SkyTraffic)),
            x => ("PhobosRadio_SkyTraffic" + x).Translate(), x => ("PhobosRadio_SkyTraffic" + x + "Desc").Translate(), "PhobosRadio_SettingSkyTrafficDesc".Translate());
        list.Check("PhobosRadio_SettingSkyCrossfire".Translate(), ref s.skyCrossfire, Defaults.skyCrossfire, "PhobosRadio_SettingSkyCrossfireDesc".Translate());
        // Radio 0.350.0: traffic on the ground (living region slice 11).
        list.Radio("PhobosRadio_SettingGroundTraffic".Translate(), ref s.groundTraffic, Defaults.groundTraffic, (Physics.GroundTrafficAmount[])System.Enum.GetValues(typeof(Physics.GroundTrafficAmount)),
            x => ("PhobosRadio_GroundTraffic" + x).Translate(), x => ("PhobosRadio_GroundTraffic" + x + "Desc").Translate(), "PhobosRadio_SettingGroundTrafficDesc".Translate());
        list.Check("PhobosRadio_SettingGroundTrafficAllKnown".Translate(), ref s.groundTrafficAllKnown, Defaults.groundTrafficAllKnown, "PhobosRadio_SettingGroundTrafficAllKnownDesc".Translate());
        list.Check("PhobosRadio_SettingGroundTrafficPathfinder".Translate(), ref s.groundTrafficPathfinder, Defaults.groundTrafficPathfinder, "PhobosRadio_SettingGroundTrafficPathfinderDesc".Translate());
        list.Check("PhobosRadio_SettingGroundTrafficAttack".Translate(), ref s.groundTrafficAttack, Defaults.groundTrafficAttack, "PhobosRadio_SettingGroundTrafficAttackDesc".Translate());
        // Radio 0.397.0: traffic at sea (living region section H), its own setting.
        list.Radio("PhobosRadio_SettingSeaTraffic".Translate(), ref s.seaTraffic, Defaults.seaTraffic, (Physics.GroundTrafficAmount[])System.Enum.GetValues(typeof(Physics.GroundTrafficAmount)),
            x => ("PhobosRadio_SeaTraffic" + x).Translate(), x => ("PhobosRadio_SeaTraffic" + x + "Desc").Translate(), "PhobosRadio_SettingSeaTrafficDesc".Translate());
        // Slice 11 of the 6 Dec 2026 round (RMV9): carried radars are heard, on until turned off.
        list.Check("PhobosRadio_SettingCarriedRadarHeard".Translate(), ref s.carriedRadarHeard, Defaults.carriedRadarHeard,
            "PhobosRadio_SettingCarriedRadarHeardDesc".Translate());
        // Radio 0.85.0: missile batteries (slice 4). Firing at raids on their way in is on; firing before a contact is identified is off.
        list.Section("PhobosRadio_SectionAirDefence".Translate());
        list.Check("PhobosRadio_SettingAirDefenceEngagesInbound".Translate(), ref s.airDefenceEngagesInbound, Defaults.airDefenceEngagesInbound,
            "PhobosRadio_SettingAirDefenceEngagesInboundDesc".Translate());
        list.Check("PhobosRadio_SettingAirDefenceFiresAtUnidentified".Translate(), ref s.airDefenceFiresAtUnidentified,
            Defaults.airDefenceFiresAtUnidentified, "PhobosRadio_SettingAirDefenceFiresAtUnidentifiedDesc".Translate());
        // Radio 0.483.0 (AZ6): a declared zone's batteries fire at silent flights that look hostile, on until turned off.
        list.Check("PhobosRadio_SettingAirZonesFire".Translate(), ref s.airZonesFire, Defaults.airZonesFire, "PhobosRadio_SettingAirZonesFireDesc".Translate());
        // Radio 0.484.0 (EB1 to EB6): enemies may call your station as another faction's flight, on until turned off.
        list.Check("PhobosRadio_SettingEnemiesBluff".Translate(), ref s.enemiesBluff, Defaults.enemiesBluff, "PhobosRadio_SettingEnemiesBluffDesc".Translate());
        // Radio 0.237.0 (ACM14): chaff and flares draw our missiles off, on until turned off.
        list.Check("PhobosRadio_SettingSamCountermeasures".Translate(), ref s.samCountermeasures, Defaults.samCountermeasures,
            "PhobosRadio_SettingSamCountermeasuresDesc".Translate());
    }

    static void DrawSpace(SettingsList list)
    {
        RadioSettings s = Settings;
        // Radio 0.96.0: orbital surveillance (RD33). Both off: the owner's word, "because of how much of the game it changes".
        list.Section("PhobosRadio_SectionOrbit".Translate());
        list.Check("PhobosRadio_SettingOrbitFoundOnlyByRadar".Translate(), ref s.orbitFoundOnlyByRadar, Defaults.orbitFoundOnlyByRadar,
            "PhobosRadio_SettingOrbitFoundOnlyByRadarDesc".Translate());
        list.Check("PhobosRadio_SettingOrbitShownOnlyWhileCovered".Translate(), ref s.orbitShownOnlyWhileCovered,
            Defaults.orbitShownOnlyWhileCovered, "PhobosRadio_SettingOrbitShownOnlyWhileCoveredDesc".Translate());
        // Radio 0.604.0 (TO5): on, the owner's word. Greyed where no mod in the game hides places up there, since it would change nothing.
        list.Check("PhobosRadio_SettingRadarFindsHiddenPlaces".Translate(), ref s.radarFindsHiddenPlaces, Defaults.radarFindsHiddenPlaces,
            "PhobosRadio_SettingRadarFindsHiddenPlacesDesc".Translate(), enabled: Services.OrbitThings.AnyHides);
        // Radio 0.605.0 (TO17): strikes on places in orbit, on; and the owner's harsher answer to one, off, greyed while the first is off.
        list.Check("PhobosRadio_SettingMissilesStrikeOrbit".Translate(), ref s.missilesStrikeOrbit, Defaults.missilesStrikeOrbit,
            "PhobosRadio_SettingMissilesStrikeOrbitDesc".Translate(), enabled: Services.OrbitThings.AnySource);
        list.Check("PhobosRadio_SettingAllHearOrbitStrike".Translate(), ref s.allHearOrbitStrike, Defaults.allHearOrbitStrike,
            "PhobosRadio_SettingAllHearOrbitStrikeDesc".Translate(), enabled: Services.OrbitThings.AnySource && s.missilesStrikeOrbit);
        if (!Services.OrbitThings.AnySource) list.Note("PhobosRadio_NoPlacesHiddenInOrbit".Translate());
        else if (!Services.OrbitThings.AnyHides) list.Note("PhobosRadio_NoneHiddenInOrbit".Translate());
        // Radio 0.261.0 (OH6): a home in orbit circles, on by default (the owner's word).
        // Radio 0.598.0 (HB3): greyed out with the reason while Hard Burn holds it.
        list.Check("PhobosRadio_SettingOrbitalHomesCircle".Translate(), ref s.orbitalHomesCircle, Defaults.orbitalHomesCircle,
            "PhobosRadio_SettingOrbitalHomesCircleDesc".Translate(), enabled: !HeldSettings.OrbitalHomesCircle.Held);
        if (HeldSettings.OrbitalHomesCircle.Reason is { } circlingHeld) list.Note(circlingHeld);
        // Radio 0.102.0: the satellites' lap, by preset (the owner's answer of 30 Nov 2026; presets, not a slider).
        list.Section("PhobosRadio_SectionSatellites".Translate());
        list.Radio("PhobosRadio_SettingSatelliteLap".Translate(), ref s.satelliteLapMinutes, Defaults.satelliteLapMinutes,
            Services.Satellites.LapPresetMinutes, m => ("PhobosRadio_SettingSatelliteLap" + m).Translate(), tip: "PhobosRadio_SettingSatelliteLapDesc".Translate());
        list.Check("PhobosRadio_SettingSatellitesAge".Translate(), ref s.satellitesAge, Defaults.satellitesAge,
            "PhobosRadio_SettingSatellitesAgeDesc".Translate());
        // Radio 0.413.0 (RS19): others' recon satellites, on by default (agent's default; the design's "the whole behaviour has a setting").
        list.Check("PhobosRadio_SettingOthersLaunchSatellites".Translate(), ref s.othersLaunchSatellites, Defaults.othersLaunchSatellites,
            "PhobosRadio_SettingOthersLaunchSatellitesDesc".Translate());
        // Radio 0.414.0 (RS20): better-aimed raids, on (the owner's card of 10 Dec 2026: "Better-aimed raids, a setting, on").
        list.Check("PhobosRadio_SettingBetterAimedRaids".Translate(), ref s.betterAimedRaids, Defaults.betterAimedRaids,
            "PhobosRadio_SettingBetterAimedRaidsDesc".Translate());
        // Radio 0.427.0 (computers kit, CK14): a recon satellite's full memory, the same choice as a home's store (the owner's card of 13 Dec 2026).
        list.Radio("PhobosRadio_SettingReconMemoryFull".Translate(), ref s.reconMemoryFull, Defaults.reconMemoryFull, ReconMemoryChoices,
            x => ("PhobosRadio_ReconMemoryFull" + x).Translate(), x => ("PhobosRadio_ReconMemoryFull" + x + "Desc").Translate(),
            "PhobosRadio_SettingReconMemoryFullDesc".Translate());
        // Radio 0.193.0: the huge radio telescopes.
        list.Section("PhobosRadio_SectionTelescopes".Translate());
        list.Check("PhobosRadio_SettingRadarSeesRocks".Translate(), ref s.radarSeesRocks, Defaults.radarSeesRocks, "PhobosRadio_SettingRadarSeesRocksDesc".Translate());
        list.Check("PhobosRadio_SettingOddSignalDanger".Translate(), ref s.oddSignalDanger, Defaults.oddSignalDanger, "PhobosRadio_SettingOddSignalDangerDesc".Translate());
        // Of use only with Vanilla Gravship Expanded - Chapter 2, which counts how easily a gravship is found.
        if (Services.TelescopeGravships.RadarCouldBeSeen)
            list.Check("PhobosRadio_SettingRadarShowsGravship".Translate(), ref s.radarShowsGravship, Defaults.radarShowsGravship, "PhobosRadio_SettingRadarShowsGravshipDesc".Translate());
    }

    static void DrawWorldMap(SettingsList list)
    {
        RadioSettings s = Settings;
        // Radio 0.71.0 and 0.72.0: HF's world-map pictures, each off until picked.
        list.Section("PhobosRadio_SectionPictures".Translate());
        list.Check("PhobosRadio_SettingShowMicrowaveBeams".Translate(), ref s.showMicrowaveBeams, Defaults.showMicrowaveBeams,
            "PhobosRadio_SettingShowMicrowaveBeamsDesc".Translate());
        list.Check("PhobosRadio_SettingHfGreyLine".Translate(), ref s.hfGreyLine, Defaults.hfGreyLine, "PhobosRadio_SettingHfGreyLineDesc".Translate());
        list.Check("PhobosRadio_SettingHfSkipRings".Translate(), ref s.hfSkipRings, Defaults.hfSkipRings, "PhobosRadio_SettingHfSkipRingsDesc".Translate());
        list.Check("PhobosRadio_SettingHfFlareWash".Translate(), ref s.hfFlareWash, Defaults.hfFlareWash, "PhobosRadio_SettingHfFlareWashDesc".Translate());
        list.Check("PhobosRadio_SettingHfBeaconMarks".Translate(), ref s.hfBeaconMarks, Defaults.hfBeaconMarks, "PhobosRadio_SettingHfBeaconMarksDesc".Translate());
    }
}
