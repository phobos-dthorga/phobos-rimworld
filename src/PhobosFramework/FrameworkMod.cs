using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Gases;
using Phobos.Framework.Health;
using Phobos.Framework.Rules;
using Phobos.Shared;
using UnityEngine;
using Verse;

namespace Phobos.Framework;

/// <summary>Player preferences for the framework itself. Physics and balance live in the rules Defs, not here.</summary>
public class FrameworkSettings : ModSettings
{
    /// <summary>The owner's gas rule and its manual override: see <see cref="SourceRule"/>.</summary>
    /// <summary>Whether a fire under a roof fills its room with carbon monoxide (Gases/MapComponent_PhobosFireSmoke). In place of "Where gases come
    /// from" since Framework 0.1038.0 (slice wz-s2, the owner's card of 31 Dec 2026). Changes at once.</summary>
    public bool firesGiveCarbonMonoxide = true;
    /// <summary>Dev mode only: a tooltip at the mouse cell naming every gas the framework can see there.</summary>
    public bool showGasOverlay;
    /// <summary>Dev mode only, one-shot: write every Def with all patches applied at the next start (Debug/PatchedDefsDump).</summary>
    public bool writePatchedDefsOnce;
    /// <summary>Turn the game's log back on when it stops itself at 10,000 messages (Logging/GameLogKeeper; owner, 8 Nov 2026: on by default).</summary>
    public bool keepGameLogAlive = true;
    /// <summary>After an error whose trace shows D'thorga code, say so in the log (Logging/ErrorNotes; owner, 19 Nov 2026; on by default).</summary>
    public bool noteOurPartInErrors = true;
    /// <summary>Write every colonist's thoughts beside each save, for the mood report (Mood/ColonyMoodFile; owner, 10 Nov 2026). Off by default since
    /// Framework 0.889.0 (the owner's card fwc-mood-file, 24 Dec 2026: "Off by default, kept on for you"); settings from before keep it on.</summary>
    public bool writeColonyMoodFile;
    /// <summary>Which defaults these settings were made under (Framework 0.889.0): raise <see cref="CurrentDefaults"/> when a default changes and settings from
    /// before are to keep the old one. Written with every save of the settings; a file with no number is from before 0.889.0 and reads as 0.</summary>
    public int defaultsRound;
    /// <summary>1: the colony mood file is off for new players.</summary>
    public const int CurrentDefaults = 1;
    /// <summary>Tell the player when a colonist keeps fetching and putting away the same thing (Work/LoopWatch; the owner's choice of 21 Nov
    /// 2026, "notice and tell"; on by default, agent default).</summary>
    public bool noticePickUpLoops = true;
    /// <summary>Anomaly's duplicates have moods about who they are, and their pen pals a letter (Framework 0.473.0; docs/development/identity-keepsakes-and-duplicates.md,
    /// DU4 to DU7, DU5 with the Radio Framework). On by default, agent default under the risk rule: each is one person's mood, seen as it comes.</summary>
    public bool duplicatesNotice = true;
    /// <summary>When somebody's effects are kept, where Altered Carbon can keep their mind after their body is gone (Framework 0.1065.0; the owner's card
    /// sv2-keepsake-when, 31 Dec 2026: "Make this a main menu setting, please."). Once they are really gone by default, as it was.</summary>
    public Identity.KeepsakesWhen keepsakesWhen = Identity.KeepsakesWhen.ReallyGone;
    /// <summary>Every D'thorga sound's volume, from none to twice as loud (Sounds/PhobosSoundVolume; AGENTS.md's volume setting; agent default 1).</summary>
    public float soundVolume = 1f;
    /// <summary>Whether the vehicle systems' sounds (a tyre bursting, a knock, the warning chime) also play on other mods' vehicles running them
    /// (owner, 10 Nov 2026: yes, with a setting to turn it off). Their engines and doors are always their authors' own.</summary>
    public bool systemSoundsOnOtherVehicles = true;
    /// <summary>Whose parts a build of ours asks for (Bills/Bills; owner, 11 Nov 2026: other mods' where installed, with a setting; applied at the next start).</summary>
    public Bills.BillPartsSource billPartsSource = Bills.BillPartsSource.OthersWhereInstalled;
    /// <summary>Haulers keep machines that hold a material topped up by themselves, and mechanitors the mechanoids that carry one (TopUp/TopUps;
    /// owner, 18 Nov 2026; on by default, agent default).</summary>
    public bool topUpMachines = true;
    /// <summary>How full topping up fills a store (Framework 0.136.0; owner, 18 Nov 2026: a setting; agent default: the machine's own level).</summary>
    public TopUpLevel topUpLevel = TopUpLevel.OwnLevel;
    /// <summary>The most messages kept in the colony's mail (Mail/PhobosMail, Framework 0.439.0; the owner's card of 4 Dec 2026: a limit, "quite reasonably high"; the
    /// figure is an agent default).</summary>
    public int mostMailKept = MailboxRule.DefaultMost;
    /// <summary>A promise by mail whose day passes unkept lets people down and costs trust (Mail/MailPromises, Framework 0.507.0; the owner's card of 7 Dec 2026, MA13:
    /// on by default, with a setting to turn it off).</summary>
    public bool mailPromisesBreak = true;
    /// <summary>Drones named by a PhobosRecallDef are called home while their power still covers the walk (Recall/Recalls; the owner's go-ahead of
    /// 23 Nov 2026; on by default: it only makes losses rarer, graded low, agent default).</summary>
    public bool recallInTime = true;
    /// <summary>Haulers carry drone wrecks home, where the home takes back their salvage (Recall/Recalls; the owner's go-ahead of 23 Nov 2026; on by
    /// default: graded low, agent default).</summary>
    public bool reclaimWrecks = true;
    /// <summary>Standby power (Power/; the owner's choices of 22 Nov 2026, docs/development/standby-power.md): idle buildings draw a share
    /// of their power and lights in empty rooms go dark. On by default: it puts nothing at risk (graded low).</summary>
    public bool standbyPower = true;
    /// <summary>Indoor lights dark while no one awake is in the room (on by default).</summary>
    public bool standbyLights = true;
    /// <summary>Workbenches, research benches and televisions on standby while no one uses them (on by default).</summary>
    public bool standbyMachines = true;
    /// <summary>Turrets with no target, empty hydroponics and facilities serving nothing, on standby (on by default).</summary>
    public bool standbyOthers = true;
    /// <summary>Powered doors on standby while closed (on by default).</summary>
    public bool standbyDoors = true;
    /// <summary>The standby draw, percent of the listed power (the owner's choice: 10%).</summary>
    public int standbyPercent = Rules.StandbyPowerRule.DefaultStandbyPercent;
    /// <summary>Animals light the rooms they walk into (agent default: off, as LightsOut's own default).</summary>
    public bool standbyAnimalsLight;
    /// <summary>Rain soaks open fields (Environment/RainSoakedFields; the owner's cards of 23 Nov 2026, farming record SL10). On by default
    /// since the owner's card of 31 Dec 2026 (slice wz-s1); off until then, as such things had cost noticeable performance before. Changes at once: its
    /// patches go in and come out with it.</summary>
    public bool rainSoaksFields = true;
    /// <summary>A prompt radiation dose from nuclear blasts that carry a PhobosRadiationBurst (Health/RadiationBursts; owner, 27 Nov 2026,
    /// docs/development/radiation-bursts.md). On by default: graded moderate, agent default for the owner to confirm.</summary>
    public bool radiationFromNuclear = true;
    /// <summary>The same for antimatter blasts (owner, 27 Nov 2026: a prompt dose, no fallout). On by default, as above.</summary>
    public bool radiationFromAntimatter = true;
    /// <summary>What happens when a radioisotope generator's capsule is broken (Power/CompPhobosRadioisotope; the owner's card of 4 Dec 2026:
    /// Realistic, docs/development/rtg.md).</summary>
    public Rules.CapsuleGrade capsuleGrade = Rules.CapsuleGrade.Realistic;
    /// <summary>People keep out of smoke and carbon monoxide by themselves (Gases/BadAir; the owner's report of 2 Dec 2026). On by default: it
    /// only keeps people from harm, agent default.</summary>
    public bool keepOutOfBadAir = true;
    /// <summary>Fires in closed rooms run out of air (Gases/FireAir; the owner's question of 2 Dec 2026). On by default, agent default.</summary>
    public bool firesNeedAir = true;
    /// <summary>Opening the door on a starved, hot room can make it flare up (Gases/MapComponent_PhobosFlareUps). On by default: the owner's
    /// answer of 3 Dec 2026, over the same thing off by default, though it can badly burn whoever opens the door.</summary>
    public bool flareUps = true;
    /// <summary>Other factions can be asked to help with a breakdown (Dispatches/; the owner's wish of 4 Dec 2026, docs/development/faction-dispatches.md). On by default: graded
    /// low, as it costs goodwill only by the player's own choice with the price shown.</summary>
    public bool rescues = true;
    /// <summary>Whether a faction asked to help with a breakdown may send somebody who lands and works beside it (0.454.0).</summary>
    public bool rescueMechanics = true;
    /// <summary>A raid beaten back weakens the town it came from for a while: its pane says so, it has fewer defenders, and its radio savings take a share
    /// (WorldMap/TownLosses; docs/development/location-matters-lessons.md, LM3). On by default, the owner's go of 6 Dec 2026. Changes at once.</summary>
    public bool beatenRaidsWeaken = true;
    /// <summary>Hostile factions plan their attacks on the colony's homes, and a ripe plan becomes the storyteller's raid by them (Operations/AttackPlans;
    /// docs/development/faction-attacks.md, slice 3, Framework 0.710.0). On by default: graded low by the record, as no raid is added, moved or
    /// resized. Off, no plan is made or moved on, and raids are as before; plans already saved wait.</summary>
    public bool factionsPlanAttacks = true;
    /// <summary>Our merchants are introduced once in a game: a letter names them, who sends them and the towns that keep a shop of ours, and the
    /// first of each to come is that merchant (Trade/Merchants.cs; Framework 0.736.0, the owner's cards of 16 Dec 2026, "Add a switch, on"). On by
    /// default: it puts nothing of the player's at risk. Off, no letter comes and every caravan and ship is drawn as the game draws it.</summary>
    public bool merchantIntroductions = true;
    /// <summary>Good land grows bigger towns and poor land smaller, in worlds made with it on (WorldMap/LandQuality; location-matters-lessons.md, LM7). On
    /// by default: graded low, as in a new world nothing changes under the player. The owner's answer of 6 Dec 2026: new worlds only.</summary>
    public bool landShapesTowns = true;
    /// <summary>The same in a world already under way, where towns the player knows may grow or shrink (LM7). Off by default: the owner's answer of
    /// 6 Dec 2026, "unless the player chooses otherwise in a setting", with a plain caution.</summary>
    public bool landShapesRunningWorlds;
    /// <summary>Factions hold land round their towns, worked out from the towns and who holds them (WorldMap/Territory; docs/development/territories.md,
    /// Framework 0.695.0). On by default; off, nothing is worked out or drawn and every tile is nobody's. Nothing is saved, so either way is safe.</summary>
    public bool factionsHoldLand = true;
    /// <summary>Territory shaded on the world map (TE8): on from the start, the owner's card T4. The same switch as the world map's button.</summary>
    public bool showTerritory = true;
    /// <summary>The colony's caravans, convoys and boats cross another faction's land more slowly, and wait at its border, without a passage treaty
    /// (WorldMap/Crossing; docs/development/territories.md, PA9). On by default: graded low by the record, as only hours are lost and the arrival time
    /// shows them. Off, crossing land costs nothing and a passage treaty grants nothing more. Nothing is saved, so either way is safe.</summary>
    public bool crossingSlowed = true;
    /// <summary>A faction may take in a boat of the colony's it caught under in its own water, when she cannot leave or her people wait for it, and hold her and
    /// her crew for days (the vehicle part's WaterCases; docs/development/strategic-submarine-world.md, WM23, "Settings with their risk": moderate). On by default, the
    /// owner's card wm-held; off, she is only told to leave. A boat held already is let go at the next hour once it is off.</summary>
    public bool boatsHeld = true;
    /// <summary>Caravans lose pace in the dark with nothing to steer by (WorldMap/WayFinding; docs/development/way-finding.md, Framework 0.715.0). On by
    /// default: graded low by the record, as only hours are lost and the arrival time shows them; the owner's card wf-go. Off, nobody loses their way and
    /// known ground is not marked; what is marked stays saved.</summary>
    public bool travellersLoseWay = true;
    /// <summary>How opaque the territory picture's shading is (TE8), from a tenth to six tenths: a choice of presets.</summary>
    public float territoryShading = 0.3f;
    /// <summary>What other factions send when asked can be shot down on the way (Skies/; the owner, 4 and 5 Dec 2026; docs/development/faction-dispatches.md, FD20). Off by default: graded
    /// high, as the help paid for and the lives of those who bring it can be lost.</summary>
    public bool helpersShotDown;
    /// <summary>Air defences fire now and then at somebody who is no enemy of theirs (Skies/; FD22, the owner's "a small chance"). Off by default: graded high, as it takes lives by nobody's choice.</summary>
    public bool friendlyFire;
    /// <summary>Whoever shoots a helper down may send people to where it fell (Skies/CrashSite; FD21; the owner's card of 5 Dec 2026: "Sometimes, own setting"). Off by default: graded high, as a
    /// small party far from home can be caught.</summary>
    public bool crashEnemies;
    /// <summary>The same air defences fire at the player's own aircraft in flight on the world map (Vehicle Framework's part, Flight/EnemySkies; RD14; the owner's card of 5 Dec 2026: "Yes, own setting,
    /// off"). Graded high: an aircraft and its crew can be lost at once.</summary>
    public bool aircraftShotAt;
    /// <summary>The most chance of a hit a crewless aircraft takes on a leg past known air defences, in whole percent (UA5; the owner's answer of
    /// 8 Dec 2026: "It depends on the risk as chosen in the main-menu settings"). 5 by default: the agent's choice, for the owner to revise.</summary>
    public int crewlessRiskPercent = 5;
    /// <summary>The risks offered, as preset buttons (authored).</summary>
    public static readonly int[] CrewlessRiskChoices = { 1, 5, 10, 25, 50 };
    /// <summary>Crewless aircraft fly whatever known air defences lie on the way (the same answer: "another setting ... to ignore completely,
    /// which is off by default").</summary>
    public bool crewlessIgnoreDefences;
    /// <summary>A small dot on rows that changed since the player last looked (UI/WhatIsNew.cs; the owner's card of 5 Dec 2026: "Yes, a small mark", with a setting to turn it off).</summary>
    public bool markWhatIsNew = true;
    /// <summary>A mod's major news opens by itself on the main menu, once (News/ModNews; Framework 0.610.0, the owner's request of 11 Dec 2026, "to give major
    /// news updates to our players"). On by default, agent default: it puts nothing at risk, and news read later waits in the archive.</summary>
    public bool showNews = true;
    /// <summary>A page of D'thorga's settings among a new colony's steps, after the storyteller (Setup/Page_PhobosColonySetup; Framework 0.682.0,
    /// the owner's card of 14 Dec 2026: "a wizard ... that, given a new game and its start, should guide the player through setting up their
    /// individual settings"). On by default, agent default: it changes nothing unless the player picks an answer, and Next passes it by.</summary>
    public bool offerColonySetup = true;
    /// <summary>One letter in a new colony, a while after landing, with the loaded mods' first steps (Setup/PhobosFirstStepsDef; Framework 0.683.0,
    /// the owner's card of 14 Dec 2026, "Add a first-steps letter"). On by default, agent default: one letter, once, in a new colony only.</summary>
    public bool firstStepsLetter = true;
    /// <summary>Parts of a works' machines wear, and their adjustment drifts (Plants/; the owner's words of 4 Dec 2026: "put that behind a gated setting ... By default,
    /// parts should wear though"). Off, nothing wears and blows to a machine spare its parts; what is already worn stays so until it is mended.</summary>
    public bool plantPartsWear = true;
    /// <summary>Whether a computer on a works' data network starts and stops its machines (Framework 0.1036.0; running-a-works.md, HM342). Off, it only watches them.
    /// On by default, as the design proposed it and the owner took it: nothing is stopped but by the player's own order.</summary>
    public bool desksRunWorks = true;

    /// <summary>Whether a rotary kiln that stands still while it is hot bends (Framework 0.1050.0; HM289, kiln-and-cement.md; the owner's card: moderate risk, on at
    /// first). Off, it only cools.</summary>
    public bool hotKilnBends = true;

    /// <summary>Whether a neutron source gives a dose to those near it (Framework 0.1069.0; FC58, chemistry-fine-chemicals.md; proposed on, as a moderate risk). It needs a mod that
    /// takes a dose, such as D'thorga Medical. Off, the sources work and harm nobody.</summary>
    public bool neutronDose = true;

    /// <summary>Whether a batch that stops part-way spoils (Framework 0.1069.0; FC64, chemistry-fine-chemicals.md; proposed on, as a moderate risk). Off, it waits and loses nothing.</summary>
    public bool batchesSpoil = true;

    /// <summary>Whether a blast furnace that goes cold with iron in its hearth loses its lining (Framework 0.1053.0; HM213, blast-furnace.md; the owner's card: moderate
    /// risk, on at first). Off, it only loses its charge.</summary>
    public bool coldFurnaceLosesLining = true;

    /// <summary>Whether a hall of mercury cells is on the build menu (Framework 0.1056.0; HM175, cell-hall.md; the owner's card of 1 Jan 2027: on at first).</summary>
    public bool mercuryCellsMayBeBuilt = true;

    /// <summary>Whether a bone works may take the human dead at all (Framework 0.1047.0; HM481, works-grim-side.md). On: the tick on a bill is still off until the player sets it.</summary>
    public bool boneWorksTakesHumanDead = true;

    /// <summary>Whether breathing a works' smoke at home for long makes people ill (Framework 0.1048.0; HM500, tall-things.md). Off by default: the owner's word of 31 Dec 2026,
    /// "Add the harsher version behind a setting".</summary>
    public bool worksSmokeMakesIll;
    /// <summary>
    /// Whether a hard hit trips a running works or generator hall aboard a ship, and a ramming hurts a full tank (Framework 0.994.0;
    /// docs/development/secured-aboard.md, SA11, SA13 and SA16). A high risk that starts on: the owner's card sa-machines-start of 29 Dec 2026.
    /// </summary>
    public bool hitsTripMachines = true;
    /// <summary>Our own buildings break down by how long they have run, not by the game's dice (Framework 0.901.0, MS17 to MS20); off by default, the owner's card.</summary>
    public bool breakdownsByUse;
    /// <summary>How fast, against what is written for each part (agent default: as written).</summary>
    public float plantWearPace = 1f;
    /// <summary>
    /// How many times its rating a heated store's heater is (Framework 0.748.0; the owner's card tf-asphalt-heater of 17 Dec 2026, "A setting": 2 kW by default,
    /// up to 10 kW). As built to start; the steps are the plants part's (HeatedStoreRule.HeaterSteps), asked through <see cref="Plants.IPhobosPlantsPart.HeaterSteps"/>.
    /// </summary>
    public float storeHeaterTimes = 1f;
    /// <summary>A machine with a heat system slows from its slowing point and shuts itself down at its stopping point (Framework 0.631.0;
    /// docs/development/computers-kit.md, MH8: on by default [A]). Off, it still warms its room, and never slows or stops for heat.</summary>
    public bool machinesSlowWhenHot = true;
    /// <summary>How a building's visual effects are drawn (Framework 0.806.0, slice fx-s6 of docs/development/more-effects.md, the owner's card fx-setting:
    /// "A Building effects setting of its own"): Full, Light or Off, Full by default as the vehicles' is. It takes over from 0.785.0's "Fault signs on
    /// buildings" (on or off; card wm-effects-setting-buildings), whose off becomes Off. Light thins signs of work and keeps every warning
    /// (FxRule.Density); Off draws none, and a fault still shows on its tabs and in its messages.</summary>
    public FxLevel buildingEffects = FxLevel.Full;
    /// <summary>How hard hydraulics run: the working heat, the filter's dirt and the hoses' ageing at half, as built or twice (Framework 0.785.0, the
    /// owner's card wm-hydraulic-figures of 18 Dec 2026: "A setting to be decided by the player, with keep them as built, to be the default").
    /// Dirt and hoses follow "How fast they wear" as well, multiplied together.</summary>
    public Rules.HydraulicFigures hydraulicFigures = Rules.HydraulicFigures.AsBuilt;
    /// <summary>How fast tracks wear: the pins' wear and the tracks' stretch at half, as built or twice (Framework 0.790.0, the owner's card
    /// wm-track-figures of 18 Dec 2026: "As built, as a setting for the player"). Both follow "How fast they wear" as well, multiplied together.</summary>
    public Rules.TrackFigures trackFigures = Rules.TrackFigures.AsBuilt;
    /// <summary>What a burst hose's oil leaves on the ground (Framework 0.785.0, the owner's card wm-burst-oil-burns of 18 Dec 2026: "Leave this as a
    /// setting to be decided by the player; a puddle of oil that burns, as spilt chemfuel does, is the default"). Machines/MachineSchema.cs, Effect_Spill.</summary>
    public Phobos.VehicleSystems.SpiltOil spiltOil = Phobos.VehicleSystems.SpiltOil.Burns;
    /// <summary>
    /// What a home's store does when a new file will not fit (Framework 0.640.0; docs/development/computers-kit.md, CK14; the owner's card of 13 Dec 2026,
    /// "Offer all three as settings, in the appropriate areas"). The file waits at the radio station by default [A, the card's lean], so nothing is lost.
    /// </summary>
    public Computing.StoreFull storeFull = Computing.StoreFull.Waits;
    /// <summary>Power lines across the world map wear, and storms bring them down (PowerLines/; the owner's card of 4 Dec 2026: on by default).</summary>
    public bool powerLinesWear = true;
    /// <summary>A fallen line may set dry country alight, at a home too (PowerLines/PowerLineDangers; the owner's card of 4 Dec 2026: off by default).</summary>
    public bool powerLinesBurn;
    /// <summary>Hostile towns cut lines near them and pull down power places nobody guards (the same card: off by default).</summary>
    public bool powerLinesCut;
    /// <summary>Hostile towns take power from lines near them on the quiet (the same card: off by default).</summary>
    public bool powerLinesTapped;
    /// <summary>Where the weather card stands, or that it does not (Forecasts/ForecastCard; docs/development/weather-station.md, WX9). Top right, agent default.</summary>
    public Forecasts.WeatherCardPlace weatherCard = Forecasts.WeatherCardPlace.TopRight;
    /// <summary>A letter the evening before a frost that would cost crops (Forecasts/FrostWarning, WX12). On by default, agent default: it only tells.</summary>
    public bool frostWarnings = true;
    /// <summary>A letter once a spring when it is safe to sow (Forecasts/MapComponent_PhobosFrostCalendar, PC3). On by default, agent default: once a year, and it only tells.</summary>
    public bool sowingLetters = true;
    /// <summary>The game's lookup of a thing's comps without its lock (Patching/CompLookupLock; Framework 0.442.2). On by default: it changes
    /// nothing but the time taken, agent default. Changes at once: its patch goes in and comes out with it.</summary>
    public bool quickCompLookups = true;
    /// <summary>Whether a place with none of the player's people for a day rests by itself (Places/GameComponent_PhobosPlaces; Framework 0.726.0,
    /// PS3 in docs/development/places-that-sleep.md; the owner's card of 16 Dec 2026: "by order and by itself"). On by default.</summary>
    public bool placesRestByThemselves = true;
    /// <summary>Whether people and animals in a resting place live on by sums when it wakes: eat from its storage, heal, age, fill with milk,
    /// wool and eggs (Settling/SettleUp; Framework 0.728.0, PS7 and PS8 in docs/development/places-that-sleep.md; the owner's card ps-people of
    /// 16 Dec 2026: "They live on by sums from the place's stores"). On by default; off, they stand still while it rests.</summary>
    public bool placesPeopleLiveBySums = true;
    /// <summary>How much smoke a launch lays (Framework 0.634.0; docs/development/launch-kit.md, LK3; the owner's card of 12 Dec 2026: "Normal").</summary>
    public Rules.LaunchSmoke launchSmoke = Rules.LaunchSmoke.Normal;
    /// <summary>Whether a hot launch's backblast burns and stuns people nearby and lights plants (Framework 0.634.0, LK6). On by default: a moderate
    /// risk the player sees (its reach is drawn) and controls (they order each launch), agent's grade.</summary>
    public bool backblastHurts = true;
    /// <summary>Framework 0.753.0 (docs/development/strategic-submarine-tubes.md, TB16; the owner's card tb-two-keys: "A setting"): a strike
    /// launch needs two able people at the panel, on a land silo and aboard a boat alike.</summary>
    public bool missilesNeedTwoKeys = true;
    /// <summary>Framework 0.765.0 (docs/development/strategic-submarine-tubes.md, TB9d; the owner's card tb-nuclear-town: "Provide each of the three as
    /// a setting"): what a nuclear warhead of ours does to a town with no map open. Heavy losses by default, as built.</summary>
    public Strikes.NuclearTownEnd nuclearTown = Strikes.NuclearTownEnd.HeavyLosses;
    /// <summary>"Seen in play" notes for testing (Framework 0.118.0; owner, 17 Nov 2026: off by default): Debug/SeenInPlay.cs.</summary>
    public bool noteSeenInPlay;
    /// <summary>With dev mode on, a message when a note stands for a test row still waiting (Framework 0.138.0; owner, 18 Nov 2026; off by
    /// default, agent default): Debug/SeenInPlay.cs.</summary>
    public bool sayWhenTestHappens;
    /// <summary>Verbose logging (owner, 16 Nov 2026: a master switch and a tick per part; both off by default): every log of ours writes
    /// its detail lines.</summary>
    public bool verboseAll;
    /// <summary>The setup wizard's cards, questions and tie-ins seen, by Def name, at the version seen (Setup/SetupWizard; Framework 0.362.0,
    /// the owner's cards of 28 Nov 2026; questions and tie-ins since round two, 10 Dec 2026). Not a setting the window shows: the wizard opens
    /// again only for what is new or changed, or brought by a mod added since.</summary>
    public Dictionary<string, int> setupSeen = new();
    /// <summary>The setup wizard's answers, by question: so an answer that only leads on is remembered, and a pathway shows as it was left.</summary>
    public Dictionary<string, string> setupAnswers = new();
    /// <summary>The news read, by Def name, at the revision read (News/ModNews; Framework 0.610.0). Not a setting the window shows.</summary>
    public Dictionary<string, int> newsSeen = new();
    /// <summary>The guide's pages read, by page, at the revision read (Guide/ModGuide; Framework 0.718.0), so a page changed since shows its mark.
    /// Not a setting the window shows.</summary>
    public Dictionary<string, string> guideRead = new();
    /// <summary>Whether the player has been told once that the guide is there (Guide/ModGuide; Framework 0.870.0). Not a setting the window shows.</summary>
    public bool guideSaid;
    /// <summary>The play style chosen first in the setup wizard (gentle, standard or harsh; the owner's card of 10 Dec 2026).</summary>
    public string setupStyle = Rules.SetupRule.Standard;
    /// <summary>
    /// The switches of the kinds of writing people take up by themselves (Framework 0.469.0; docs/development/radio-care-mail.md, CL10), by the kind's defName: only those that are not as
    /// their Def starts them. Shown by <see cref="Correspondence.CorrespondenceSwitches"/>.
    /// </summary>
    public Dictionary<string, bool> correspondenceSwitches = new();
    /// <summary>The logs whose detail is asked for one by one, by their keys (Logging/LogTopic.Key).</summary>
    public List<string> verboseTopics = new();
    /// <summary>The same keys for a quick look-up; replaced whole when a tick changes, so a log read on another thread never sees it half made.</summary>
    HashSet<string> verboseSet = new();

    /// <summary>Whether the log of this key writes its detail lines now.</summary>
    public bool Verbose(string key) => verboseAll || verboseSet.Contains(key);

    /// <summary>Ticks or unticks one log's detail.</summary>
    public void SetVerbose(string key, bool on)
    {
        var next = new HashSet<string>(verboseSet);
        if (on) next.Add(key);
        else next.Remove(key);
        verboseSet = next;
        verboseTopics = new List<string>(next);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref verboseAll, "PhobosFramework_VerboseAll", false);
        Scribe_Collections.Look(ref verboseTopics, "PhobosFramework_VerboseTopics", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit || Scribe.mode == LoadSaveMode.LoadingVars)
        {
            verboseTopics ??= new List<string>();
            verboseSet = new HashSet<string>(verboseTopics);
        }
        Scribe_Values.Look(ref soundVolume, "PhobosFramework_SoundVolume", 1f);
        Scribe_Values.Look(ref systemSoundsOnOtherVehicles, "PhobosFramework_SystemSoundsOnOtherVehicles", true);
        Scribe_Values.Look(ref billPartsSource, "PhobosFramework_BillPartsSource", Bills.BillPartsSource.OthersWhereInstalled);
        // Read before the settings whose default it decides, and always written, as 0 is never what is saved.
        if (Scribe.mode == LoadSaveMode.Saving) defaultsRound = CurrentDefaults;
        Scribe_Values.Look(ref defaultsRound, "PhobosFramework_DefaultsRound", 0);
        // A value is written only where it differs from the default, so an older file with no word on this one means it was on.
        Scribe_Values.Look(ref writeColonyMoodFile, "PhobosFramework_WriteColonyMoodFile", false);
        if (Scribe.mode == LoadSaveMode.LoadingVars && defaultsRound < 1 && Scribe.loader.curXmlParent?["PhobosFramework_WriteColonyMoodFile"] == null) writeColonyMoodFile = true;
        Scribe_Values.Look(ref noticePickUpLoops, "PhobosFramework_NoticePickUpLoops", true);
        Scribe_Values.Look(ref duplicatesNotice, "PhobosFramework_DuplicatesNotice", true);
        Scribe_Values.Look(ref keepsakesWhen, "PhobosFramework_KeepsakesWhen", Identity.KeepsakesWhen.ReallyGone);
        Scribe_Values.Look(ref firesGiveCarbonMonoxide, "PhobosFramework_FiresGiveCarbonMonoxide", true);
        // Whoever had chosen "Never the framework's own gases" gets it off (Framework 0.1038.0, the owner's card of 31 Dec 2026).
        if (Scribe.mode == LoadSaveMode.LoadingVars && Scribe.loader.curXmlParent?["PhobosFramework_GasSourceMode"]?.InnerText == "ExistingOnly"
            && Scribe.loader.curXmlParent["PhobosFramework_FiresGiveCarbonMonoxide"] == null) firesGiveCarbonMonoxide = false;
        Scribe_Values.Look(ref showGasOverlay, "PhobosFramework_ShowGasOverlay", false);
        Scribe_Values.Look(ref writePatchedDefsOnce, "PhobosFramework_WritePatchedDefsOnce", false);
        Scribe_Values.Look(ref keepGameLogAlive, "PhobosFramework_KeepGameLogAlive", true);
        Scribe_Values.Look(ref noteOurPartInErrors, "PhobosFramework_NoteOurPartInErrors", true);
        Scribe_Values.Look(ref noteSeenInPlay, "PhobosFramework_NoteSeenInPlay", false);
        Scribe_Values.Look(ref sayWhenTestHappens, "PhobosFramework_SayWhenTestHappens", false);
        Scribe_Values.Look(ref topUpMachines, "PhobosFramework_TopUpMachines", true);
        Scribe_Values.Look(ref topUpLevel, "PhobosFramework_TopUpLevel", TopUpLevel.OwnLevel);
        Scribe_Values.Look(ref mostMailKept, "PhobosFramework_MostMailKept", MailboxRule.DefaultMost);
        Scribe_Values.Look(ref mailPromisesBreak, "PhobosFramework_MailPromisesBreak", true);
        Scribe_Values.Look(ref recallInTime, "PhobosFramework_RecallInTime", true);
        Scribe_Values.Look(ref reclaimWrecks, "PhobosFramework_ReclaimWrecks", true);
        Scribe_Values.Look(ref standbyPower, "PhobosFramework_StandbyPower", true);
        Scribe_Values.Look(ref standbyLights, "PhobosFramework_StandbyLights", true);
        Scribe_Values.Look(ref standbyMachines, "PhobosFramework_StandbyMachines", true);
        Scribe_Values.Look(ref standbyOthers, "PhobosFramework_StandbyOthers", true);
        Scribe_Values.Look(ref standbyDoors, "PhobosFramework_StandbyDoors", true);
        Scribe_Values.Look(ref standbyPercent, "PhobosFramework_StandbyPercent", Rules.StandbyPowerRule.DefaultStandbyPercent);
        Scribe_Values.Look(ref standbyAnimalsLight, "PhobosFramework_StandbyAnimalsLight", false);
        Scribe_Values.Look(ref rainSoaksFields, "PhobosFramework_RainSoaksFields", true);
        Scribe_Values.Look(ref radiationFromNuclear, "PhobosFramework_RadiationFromNuclear", true);
        Scribe_Values.Look(ref radiationFromAntimatter, "PhobosFramework_RadiationFromAntimatter", true);
        Scribe_Values.Look(ref capsuleGrade, "PhobosFramework_CapsuleGrade", Rules.CapsuleGrade.Realistic);
        Scribe_Values.Look(ref keepOutOfBadAir, "PhobosFramework_KeepOutOfBadAir", true);
        Scribe_Values.Look(ref firesNeedAir, "PhobosFramework_FiresNeedAir", true);
        Scribe_Values.Look(ref flareUps, "PhobosFramework_FlareUps", true);
        Scribe_Values.Look(ref quickCompLookups, "PhobosFramework_QuickCompLookups", true);
        Scribe_Values.Look(ref placesRestByThemselves, "PhobosFramework_PlacesRestByThemselves", true);
        Scribe_Values.Look(ref placesPeopleLiveBySums, "PhobosFramework_PlacesPeopleLiveBySums", true);
        Scribe_Values.Look(ref launchSmoke, "PhobosFramework_LaunchSmoke", Rules.LaunchSmoke.Normal);
        Scribe_Values.Look(ref backblastHurts, "PhobosFramework_BackblastHurts", true);
        Scribe_Values.Look(ref missilesNeedTwoKeys, "PhobosFramework_MissilesNeedTwoKeys", true);
        Scribe_Values.Look(ref nuclearTown, "PhobosFramework_NuclearTown", Strikes.NuclearTownEnd.HeavyLosses);
        Scribe_Values.Look(ref rescues, "PhobosFramework_Rescues", true);
        Scribe_Values.Look(ref rescueMechanics, "PhobosFramework_RescueMechanics", true);
        Scribe_Values.Look(ref beatenRaidsWeaken, "PhobosFramework_BeatenRaidsWeaken", true);
        Scribe_Values.Look(ref factionsPlanAttacks, "PhobosFramework_FactionsPlanAttacks", true);
        Scribe_Values.Look(ref landShapesTowns, "PhobosFramework_LandShapesTowns", true);
        Scribe_Values.Look(ref landShapesRunningWorlds, "PhobosFramework_LandShapesRunningWorlds", false);
        Scribe_Values.Look(ref factionsHoldLand, "PhobosFramework_FactionsHoldLand", true);
        Scribe_Values.Look(ref showTerritory, "PhobosFramework_ShowTerritory", true);
        Scribe_Values.Look(ref crossingSlowed, "PhobosFramework_CrossingSlowed", true);
        Scribe_Values.Look(ref boatsHeld, "PhobosFramework_BoatsHeld", true);
        Scribe_Values.Look(ref travellersLoseWay, "PhobosFramework_TravellersLoseWay", true);
        Scribe_Values.Look(ref territoryShading, "PhobosFramework_TerritoryShading", 0.3f);
        Scribe_Values.Look(ref helpersShotDown, "PhobosFramework_HelpersShotDown", false);
        Scribe_Values.Look(ref friendlyFire, "PhobosFramework_FriendlyFire", false);
        Scribe_Values.Look(ref crashEnemies, "PhobosFramework_CrashEnemies", false);
        Scribe_Values.Look(ref aircraftShotAt, "PhobosFramework_AircraftShotAt", false);
        Scribe_Values.Look(ref crewlessRiskPercent, "PhobosFramework_CrewlessRiskPercent", 5);
        Scribe_Values.Look(ref crewlessIgnoreDefences, "PhobosFramework_CrewlessIgnoreDefences", false);
        Scribe_Values.Look(ref markWhatIsNew, "PhobosFramework_MarkWhatIsNew", true);
        Scribe_Values.Look(ref showNews, "PhobosFramework_ShowNews", true);
        Scribe_Values.Look(ref offerColonySetup, "PhobosFramework_OfferColonySetup", true);
        Scribe_Values.Look(ref firstStepsLetter, "PhobosFramework_FirstStepsLetter", true);
        Scribe_Values.Look(ref merchantIntroductions, "PhobosFramework_MerchantIntroductions", true);
        Scribe_Collections.Look(ref newsSeen, "PhobosFramework_NewsSeen", LookMode.Value, LookMode.Value);
        newsSeen ??= new Dictionary<string, int>();
        Scribe_Collections.Look(ref guideRead, "PhobosFramework_GuideRead", LookMode.Value, LookMode.Value);
        guideRead ??= new Dictionary<string, string>();
        Scribe_Values.Look(ref guideSaid, "PhobosFramework_GuideSaid", false);
        Scribe_Values.Look(ref plantPartsWear, "PhobosFramework_PlantPartsWear", true);
        Scribe_Values.Look(ref hotKilnBends, "PhobosFramework_HotKilnBends", true);
        Scribe_Values.Look(ref neutronDose, "PhobosFramework_NeutronDose", true);
        Scribe_Values.Look(ref batchesSpoil, "PhobosFramework_BatchesSpoil", true);
        Scribe_Values.Look(ref coldFurnaceLosesLining, "PhobosFramework_ColdFurnaceLosesLining", true);
        Scribe_Values.Look(ref mercuryCellsMayBeBuilt, "PhobosFramework_MercuryCellsMayBeBuilt", true);
        Scribe_Values.Look(ref desksRunWorks, "PhobosFramework_DesksRunWorks", true);
        Scribe_Values.Look(ref boneWorksTakesHumanDead, "PhobosFramework_BoneWorksTakesHumanDead", true);
        Scribe_Values.Look(ref worksSmokeMakesIll, "PhobosFramework_WorksSmokeMakesIll");
        Scribe_Values.Look(ref hitsTripMachines, "PhobosFramework_HitsTripMachines", true);
        Scribe_Values.Look(ref breakdownsByUse, "PhobosFramework_BreakdownsByUse");
        Scribe_Values.Look(ref plantWearPace, "PhobosFramework_PlantWearPace", 1f);
        Scribe_Values.Look(ref storeHeaterTimes, "PhobosFramework_StoreHeaterTimes", 1f);
        Scribe_Values.Look(ref machinesSlowWhenHot, "PhobosFramework_MachinesSlowWhenHot", true);
        // 0.806.0: "Fault signs on buildings" (on or off) became "Building effects". The old key is read only, never written again (a value equal to its
        // default is not saved), so a player who had it off starts at Off and everyone else at Full. Once saved again the old key is gone.
        bool oldBuildingSigns = true;
        Scribe_Values.Look(ref oldBuildingSigns, "PhobosFramework_BuildingSigns", true);
        Scribe_Values.Look(ref buildingEffects, "PhobosFramework_BuildingEffects", FxLevel.Full);
        if (Scribe.mode == LoadSaveMode.LoadingVars && !oldBuildingSigns) buildingEffects = FxLevel.Off;
        Scribe_Values.Look(ref hydraulicFigures, "PhobosFramework_HydraulicFigures", Rules.HydraulicFigures.AsBuilt);
        Scribe_Values.Look(ref trackFigures, "PhobosFramework_TrackFigures", Rules.TrackFigures.AsBuilt);
        Scribe_Values.Look(ref spiltOil, "PhobosFramework_SpiltOil", Phobos.VehicleSystems.SpiltOil.Burns);
        Scribe_Values.Look(ref storeFull, "PhobosFramework_StoreFull", Computing.StoreFull.Waits);
        Scribe_Values.Look(ref powerLinesWear, "PhobosFramework_PowerLinesWear", true);
        Scribe_Values.Look(ref powerLinesBurn, "PhobosFramework_PowerLinesBurn");
        Scribe_Values.Look(ref powerLinesCut, "PhobosFramework_PowerLinesCut");
        Scribe_Values.Look(ref powerLinesTapped, "PhobosFramework_PowerLinesTapped");
        Scribe_Values.Look(ref weatherCard, "PhobosFramework_WeatherCard", Forecasts.WeatherCardPlace.TopRight);
        Scribe_Values.Look(ref frostWarnings, "PhobosFramework_FrostWarnings", true);
        Scribe_Values.Look(ref sowingLetters, "PhobosFramework_SowingLetters", true);
        Scribe_Collections.Look(ref setupSeen, "PhobosFramework_SetupSeen", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.LoadingVars || Scribe.mode == LoadSaveMode.PostLoadInit) setupSeen ??= new Dictionary<string, int>();
        Scribe_Collections.Look(ref setupAnswers, "PhobosFramework_SetupAnswers", LookMode.Value, LookMode.Value);
        setupAnswers ??= new Dictionary<string, string>();
        Scribe_Values.Look(ref setupStyle, "PhobosFramework_SetupStyle", Rules.SetupRule.Standard);
        Scribe_Collections.Look(ref correspondenceSwitches, "PhobosFramework_CorrespondenceSwitches", LookMode.Value, LookMode.Value);
        correspondenceSwitches ??= new Dictionary<string, bool>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) standbyPercent = Rules.StandbyPowerRule.ClampPercent(standbyPercent);
    }
}

/// <summary>
/// What the Framework's world part tells the core's settings window and load line (Framework 0.957.0; docs/development/framework-homes.md, slice
/// fh-s6): the core keeps the settings, since their saved keys are its own, and names nothing of the part's classes.
/// </summary>
public interface IPhobosWorldPart
{
    /// <summary>The land each faction holds must be worked out again: a setting it rests on changed.</summary>
    void TerritoryStale();
    /// <summary>Territory's figures, from its rules Def.</summary>
    TerritoryFigures Territory { get; }
    /// <summary>Territory stands down for another mod that keeps its own.</summary>
    bool TerritoryStandsDown { get; }
    /// <summary>The most of its way a caravan can lose in the dark, as a share.</summary>
    float WayLossMost { get; }
    /// <summary>Whether anything flies the world's skies in this game: air defences have something to mistake.</summary>
    bool SkiesInUse { get; }
    /// <summary>
    /// The lumps of ore for every 10,000 cells a tile's ground holds, and the share of them that is this ore, by the defName of the thing dug (Framework 0.1053.0; a
    /// ground sheet's own figures, IN26; since 0.1062.0 by how rich the ground is, and less what was mined). Null where the tile has no ground.
    /// </summary>
    (double lumps, double share)? OreAt(RimWorld.Planet.PlanetTile tile, string ore);
}

/// <summary>
/// D'thorga Framework: the shared library every Phobos RimWorld mod with C# depends on. It holds the gas layer (what a pawn
/// breathes, the game's and other mods' gases reused first, and the framework's own additive room gases), the health layer the
/// medical mods share (who the doctors look after, how dangerous a condition is, per-pawn care choices) and the small helpers the
/// mods used to repeat, and keeps the game's log going past its message limit. It references no other mod's assembly; it uses
/// Harmony (since 0.205.0) where the game has no other way in: the Architect's sub-tabs, the loop watch, the main menu's News button and the info card's Guide button.
/// </summary>
public class FrameworkMod : SettingsBookMod
{
    public const string PackageId = "PhobosDthorga.Framework";
    public const string ModVersion = "0.1072.0";
    public const string LogPrefix = "[D'thorga Framework]";
    public static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework");

    public static FrameworkSettings Settings { get; private set; } = new();

    /// <summary>
    /// The Framework's world part, while it is loaded (Framework 0.957.0): it sets this as it starts. Null with no mod that uses the world's territory,
    /// towns, travellers, dispatches or skies, and then nothing of them is in the game.
    /// </summary>
    public static IPhobosWorldPart? World { get; set; }

    /// <summary>The mod itself, for its folder (Debug/SeenInPlay reads the installed TestRows.tsv there).</summary>
    public static FrameworkMod? Instance { get; private set; }

    public FrameworkMod(ModContentPack content) : base(content)
    {
        Instance = this;
        AddSettingsPages();
        Settings = GetSettings<FrameworkSettings>();
        // Framework 0.640.0: the computers kit reads no setting of its own; its full store's is given to it here.
        Computing.DataFiles.Full = static () => Settings.storeFull;
        Computing.DataFiles.ShowFiles = static home => Interface.Window_HomeFiles.OpenAt(home);
        // Framework 0.870.0 (IG15): the guide's "?" on a computer's main button, given to the kit here, as it knows nothing of the guide.
        Computing.CompPhobosComputerJobs.MainButton = static def => new Guide.Command_PhobosGuided(def);
        Computing.DataFiles.Register(Mail.MailFiles.Instance);
        // Framework 0.646.0 (docs/development/notices.md, NT2): the mail keeps the colony's notices.
        Notices.PhobosNotices.Keeper = Mail.MailNotices.Instance;
        Patching.PatchFlags.Register("PhobosFramework.rescues", () => Settings.rescues);
        Patching.PatchFlags.Register("PhobosFramework.rescueMechanics", () => Settings.rescueMechanics);
        // Framework 0.205.0: the core's own patches, each standing down by itself where it is not wanted (the Architect's sub-tabs when
        // another mod lists them; the loop watch while its setting is off).
        HarmonyPatchApplier.ApplyEach(new Harmony(PackageId), typeof(FrameworkMod).Assembly, LogPrefix);
        Patching.CompLookupLock.Apply();
        Logging.GameLogKeeper.Listen();
        LongEventHandler.ExecuteWhenFinished(Patching.CompLookupLock.Sort);
        LongEventHandler.ExecuteWhenFinished(LogLoaded);
        // The owner's card of 28 Nov 2026, "Load checks": mistakes inside our Defs' nested objects, as config errors.
        LongEventHandler.ExecuteWhenFinished(Defs.NestedConfigChecks.Run);
        RegisterSetup();
        // Framework 0.362.0: the setup wizard, on the main menu, once per install and again for what is new or changed. Every mod's
        // constructor has run by now, so every setting a question names is registered.
        LongEventHandler.ExecuteWhenFinished(Setup.SetupWizard.CheckPathways);
        // Framework 0.610.0: the mods' news, worked out before the wizard looks (a new install counts it all as read), and shown once the
        // wizard is out of the way: now, or as it closes.
        LongEventHandler.ExecuteWhenFinished(News.ModNews.AtStartup);
        // Framework 0.692.0: the main menu queue opens the wizard, then the news, then any mod's PhobosMainMenuWindowDef, one at a time,
        // once the main menu has settled (0.691.1: opened from here, before the game made the menu, neither ever showed).
        LongEventHandler.ExecuteWhenFinished(MainMenu.MainMenuQueue.Start);
    }

    /// <summary>The Framework's settings the setup wizard offers (Framework 0.362.0), with the labels its settings window shows.</summary>
    void RegisterSetup()
    {
        Setup.SetupSettings.Choice("framework.billParts", this, () => "PhobosFramework_SettingBillParts".Translate(),
            () => "PhobosFramework_SettingBillPartsDesc".Translate(), () => Settings.billPartsSource, v => Settings.billPartsSource = v,
            Defaults.billPartsSource, new[] { Bills.BillPartsSource.OthersWhereInstalled, Bills.BillPartsSource.AlwaysOurs },
            v => v == Bills.BillPartsSource.AlwaysOurs ? "PhobosFramework_BillPartsOurs".Translate() : "PhobosFramework_BillPartsOthers".Translate(),
            restart: true);
        Setup.SetupSettings.Choice("framework.nuclearTown", this, () => "PhobosFramework_SettingNuclearTown".Translate(),
            () => "PhobosFramework_SettingNuclearTownDesc".Translate(), () => Settings.nuclearTown, v => Settings.nuclearTown = v,
            Defaults.nuclearTown, (Strikes.NuclearTownEnd[])System.Enum.GetValues(typeof(Strikes.NuclearTownEnd)), v => ("PhobosFramework_NuclearTown" + v).Translate());
        Setup.SetupSettings.Tick("framework.standbyPower", this, () => "PhobosFramework_SettingStandbyPower".Translate(),
            () => "PhobosFramework_SettingStandbyPowerDesc".Translate(Rules.StandbyPowerRule.DefaultStandbyPercent.Named("PERCENT")),
            () => Settings.standbyPower, v => Settings.standbyPower = v, Defaults.standbyPower);
        Setup.SetupSettings.Tick("framework.rainSoaksFields", this, () => "PhobosFramework_SettingRainSoaksFields".Translate(),
            () => "PhobosFramework_SettingRainSoaksFieldsDesc".Translate(Environment.RainSoakedFields.SoakedFactor.ToString("0.#").Named("FACTOR")),
            () => Settings.rainSoaksFields, v =>
            {
                Settings.rainSoaksFields = v;
                Environment.RainSoakedFields.Apply();
            }, Defaults.rainSoaksFields);
        Setup.SetupSettings.Tick("framework.plantPartsWear", this, () => "PhobosFramework_SettingPlantPartsWear".Translate(),
            () => "PhobosFramework_SettingPlantPartsWearDesc".Translate(), () => Settings.plantPartsWear, v => Settings.plantPartsWear = v, Defaults.plantPartsWear);
        Setup.SetupSettings.Tick("framework.hotKilnBends", this, () => "PhobosFramework_SettingHotKilnBends".Translate(),
            () => "PhobosFramework_SettingHotKilnBendsDesc".Translate(), () => Settings.hotKilnBends, v => Settings.hotKilnBends = v, Defaults.hotKilnBends);
        Setup.SetupSettings.Tick("framework.neutronDose", this, () => "PhobosFramework_SettingNeutronDose".Translate(),
            () => "PhobosFramework_SettingNeutronDoseDesc".Translate(), () => Settings.neutronDose, v => Settings.neutronDose = v, Defaults.neutronDose);
        Setup.SetupSettings.Tick("framework.batchesSpoil", this, () => "PhobosFramework_SettingBatchesSpoil".Translate(),
            () => "PhobosFramework_SettingBatchesSpoilDesc".Translate(), () => Settings.batchesSpoil, v => Settings.batchesSpoil = v, Defaults.batchesSpoil);
        Setup.SetupSettings.Tick("framework.coldFurnaceLosesLining", this, () => "PhobosFramework_SettingColdFurnace".Translate(),
            () => "PhobosFramework_SettingColdFurnaceDesc".Translate(), () => Settings.coldFurnaceLosesLining, v => Settings.coldFurnaceLosesLining = v, Defaults.coldFurnaceLosesLining);
        Setup.SetupSettings.Tick("framework.mercuryCellsMayBeBuilt", this, () => "PhobosFramework_SettingMercuryCells".Translate(),
            () => "PhobosFramework_SettingMercuryCellsDesc".Translate(), () => Settings.mercuryCellsMayBeBuilt, v => Settings.mercuryCellsMayBeBuilt = v, Defaults.mercuryCellsMayBeBuilt);
        Setup.SetupSettings.Tick("framework.boneWorksTakesHumanDead", this, () => "PhobosFramework_SettingBoneWorksHumanDead".Translate(),
            () => "PhobosFramework_SettingBoneWorksHumanDeadDesc".Translate(), () => Settings.boneWorksTakesHumanDead, v => Settings.boneWorksTakesHumanDead = v, Defaults.boneWorksTakesHumanDead);
        Setup.SetupSettings.Tick("framework.worksSmokeMakesIll", this, () => "PhobosFramework_SettingWorksSmokeIll".Translate(),
            () => "PhobosFramework_SettingWorksSmokeIllDesc".Translate(), () => Settings.worksSmokeMakesIll, v => Settings.worksSmokeMakesIll = v, Defaults.worksSmokeMakesIll);
        Setup.SetupSettings.Tick("framework.hitsTripMachines", this, () => "PhobosFramework_SettingHitsTripMachines".Translate(),
            () => "PhobosFramework_SettingHitsTripMachinesDesc".Translate(), () => Settings.hitsTripMachines, v => Settings.hitsTripMachines = v, Defaults.hitsTripMachines);
        Setup.SetupSettings.Tick("framework.breakdownsByUse", this, () => "PhobosFramework_SettingBreakdownsByUse".Translate(),
            () => "PhobosFramework_SettingBreakdownsByUseDesc".Translate(), () => Settings.breakdownsByUse, v => Settings.breakdownsByUse = v, Defaults.breakdownsByUse);
        Setup.SetupSettings.Tick("framework.machinesSlowWhenHot", this, () => "PhobosFramework_SettingMachinesSlowWhenHot".Translate(),
            () => "PhobosFramework_SettingMachinesSlowWhenHotDesc".Translate(), () => Settings.machinesSlowWhenHot, v => Settings.machinesSlowWhenHot = v, Defaults.machinesSlowWhenHot);
        // Framework 0.790.0 (wm-track-figures): its question, PhobosSetupQ_TrackFigures, is asked only with Vehicle Framework.
        Setup.SetupSettings.Choice("framework.trackFigures", this, () => "PhobosFramework_SettingTrackFigures".Translate(),
            () => "PhobosFramework_SettingTrackFiguresDesc".Translate(), () => Settings.trackFigures, v => Settings.trackFigures = v, Defaults.trackFigures,
            (Rules.TrackFigures[])System.Enum.GetValues(typeof(Rules.TrackFigures)), v => ("PhobosFramework_TrackFigures" + v).Translate());
        Setup.SetupSettings.Choice("framework.weatherCard", this, () => "PhobosFramework_SettingWeatherCard".Translate(), () => "PhobosFramework_SettingWeatherCardDesc".Translate(),
            () => Settings.weatherCard, v => Settings.weatherCard = v, Defaults.weatherCard, (Forecasts.WeatherCardPlace[])System.Enum.GetValues(typeof(Forecasts.WeatherCardPlace)),
            place => ("PhobosFramework_WeatherCard" + place).Translate());
        Setup.SetupSettings.Tick("framework.frostWarnings", this, () => "PhobosFramework_SettingFrostWarnings".Translate(), () => "PhobosFramework_SettingFrostWarningsDesc".Translate(),
            () => Settings.frostWarnings, v => Settings.frostWarnings = v, Defaults.frostWarnings);
        Setup.SetupSettings.Tick("framework.markWhatIsNew", this, () => "PhobosFramework_SettingMarkWhatIsNew".Translate(), () => "PhobosFramework_SettingMarkWhatIsNewDesc".Translate(),
            () => Settings.markWhatIsNew, x => Settings.markWhatIsNew = x, Defaults.markWhatIsNew);
        Setup.SetupSettings.Tick("framework.showNews", this, () => "PhobosFramework_SettingShowNews".Translate(), () => "PhobosFramework_SettingShowNewsDesc".Translate(),
            () => Settings.showNews, x => Settings.showNews = x, Defaults.showNews);
        Setup.SetupSettings.Tick("framework.offerColonySetup", this, () => "PhobosFramework_SettingOfferColonySetup".Translate(),
            () => "PhobosFramework_SettingOfferColonySetupDesc".Translate(), () => Settings.offerColonySetup, x => Settings.offerColonySetup = x,
            Defaults.offerColonySetup);
        Setup.SetupSettings.Tick("framework.firstStepsLetter", this, () => "PhobosFramework_SettingFirstStepsLetter".Translate(),
            () => "PhobosFramework_SettingFirstStepsLetterDesc".Translate(), () => Settings.firstStepsLetter, x => Settings.firstStepsLetter = x,
            Defaults.firstStepsLetter);
        Setup.SetupSettings.Tick("framework.keepGameLogAlive", this, () => "PhobosFramework_SettingKeepGameLogAlive".Translate(),
            () => "PhobosFramework_SettingKeepGameLogAliveDesc".Translate(Rules.GameLogRule.MaxRevivals.Named("COUNT")),
            () => Settings.keepGameLogAlive, v => Settings.keepGameLogAlive = v, Defaults.keepGameLogAlive);
        // Framework 0.575.0: the air-defence settings, asked by the Vehicle Framework tie-in's questions (the coverage check).
        Setup.SetupSettings.Tick("framework.aircraftShotAt", this, () => "PhobosFramework_SettingAircraftShotAt".Translate(),
            () => "PhobosFramework_SettingAircraftShotAtDesc".Translate(), () => Settings.aircraftShotAt, v => Settings.aircraftShotAt = v, Defaults.aircraftShotAt);
        Setup.SetupSettings.Tick("framework.crewlessIgnoreDefences", this, () => "PhobosFramework_SettingCrewlessIgnoreDefences".Translate(),
            () => "PhobosFramework_SettingCrewlessIgnoreDefencesDesc".Translate(), () => Settings.crewlessIgnoreDefences, v => Settings.crewlessIgnoreDefences = v,
            Defaults.crewlessIgnoreDefences);
        Setup.SetupSettings.Choice("framework.crewlessRiskPercent", this, () => "PhobosFramework_SettingCrewlessRisk".Translate(),
            () => "PhobosFramework_SettingCrewlessRiskDesc".Translate(), () => Settings.crewlessRiskPercent, v => Settings.crewlessRiskPercent = v,
            Defaults.crewlessRiskPercent, FrameworkSettings.CrewlessRiskChoices, percent => "PhobosFramework_CrewlessRiskOption".Translate(percent.Named("PERCENT")));

        // Framework 0.789.0: the settings that shape how a colony goes, which the wizard never heard of (the owner, 18 Dec 2026: it "doesn't
        // seem to be kept updated nor relevant over time"). Each uses its settings window's own label and text; the rest of the Framework's
        // stay in the settings window, each with its reason in config/setup-coverage.json.
        void Tick(string id, string key, System.Func<bool> get, System.Action<bool> set, bool byDefault, System.Func<string>? tip = null) =>
            Setup.SetupSettings.Tick(id, this, () => ("PhobosFramework_Setting" + key).Translate(), tip ?? (() => ("PhobosFramework_Setting" + key + "Desc").Translate()),
                get, set, byDefault);
        Tick("framework.beatenRaidsWeaken", "BeatenRaidsWeaken", () => Settings.beatenRaidsWeaken, v => Settings.beatenRaidsWeaken = v, Defaults.beatenRaidsWeaken,
            () => "PhobosFramework_SettingBeatenRaidsWeakenDesc".Translate(((int)Rules.TownLossRule.RecoverDays).Named("DAYS"),
                ((int)System.Math.Round(Rules.TownLossRule.LeastDefenderShare * 100)).Named("PERCENT")));
        Tick("framework.factionsPlanAttacks", "FactionsPlanAttacks", () => Settings.factionsPlanAttacks, v => Settings.factionsPlanAttacks = v, Defaults.factionsPlanAttacks);
        Tick("framework.landShapesTowns", "LandShapesTowns", () => Settings.landShapesTowns, v => Settings.landShapesTowns = v, Defaults.landShapesTowns);
        Tick("framework.factionsHoldLand", "FactionsHoldLand", () => Settings.factionsHoldLand, v =>
        {
            Settings.factionsHoldLand = v;
            World?.TerritoryStale();
        }, Defaults.factionsHoldLand);
        Tick("framework.crossingSlowed", "CrossingSlowed", () => Settings.crossingSlowed, v => Settings.crossingSlowed = v, Defaults.crossingSlowed,
            () => "PhobosFramework_SettingCrossingSlowedDesc".Translate((World?.Territory ?? new TerritoryFigures()).crossingSlower.ToStringPercent().Named("SHARE"),
                (World?.Territory ?? new TerritoryFigures()).borderWaitHours.ToString("0.#").Named("HOURS")));
        Tick("framework.boatsHeld", "BoatsHeld", () => Settings.boatsHeld, v => Settings.boatsHeld = v, Defaults.boatsHeld);
        Tick("framework.travellersLoseWay", "TravellersLoseWay", () => Settings.travellersLoseWay, v => Settings.travellersLoseWay = v, Defaults.travellersLoseWay,
            () => "PhobosFramework_SettingTravellersLoseWayDesc".Translate((World?.WayLossMost ?? 0f).ToStringPercent().Named("SHARE")));
        Tick("framework.rescues", "Rescues", () => Settings.rescues, v => Settings.rescues = v, Defaults.rescues);
        Tick("framework.keepOutOfBadAir", "KeepOutOfBadAir", () => Settings.keepOutOfBadAir, v => Settings.keepOutOfBadAir = v, Defaults.keepOutOfBadAir);
        Tick("framework.firesNeedAir", "FiresNeedAir", () => Settings.firesNeedAir, v => Settings.firesNeedAir = v, Defaults.firesNeedAir);
        Tick("framework.flareUps", "FlareUps", () => Settings.flareUps, v => Settings.flareUps = v, Defaults.flareUps);
        Tick("framework.radiationFromNuclear", "RadiationFromNuclear", () => Settings.radiationFromNuclear, v => Settings.radiationFromNuclear = v,
            Defaults.radiationFromNuclear);
        Tick("framework.radiationFromAntimatter", "RadiationFromAntimatter", () => Settings.radiationFromAntimatter, v => Settings.radiationFromAntimatter = v,
            Defaults.radiationFromAntimatter);
        Tick("framework.powerLinesWear", "PowerLinesWear", () => Settings.powerLinesWear, v => Settings.powerLinesWear = v, Defaults.powerLinesWear);
        Tick("framework.powerLinesBurn", "PowerLinesBurn", () => Settings.powerLinesBurn, v => Settings.powerLinesBurn = v, Defaults.powerLinesBurn);
        Tick("framework.powerLinesCut", "PowerLinesCut", () => Settings.powerLinesCut, v => Settings.powerLinesCut = v, Defaults.powerLinesCut);
        Tick("framework.powerLinesTapped", "PowerLinesTapped", () => Settings.powerLinesTapped, v => Settings.powerLinesTapped = v, Defaults.powerLinesTapped);
        Tick("framework.helpersShotDown", "HelpersShotDown", () => Settings.helpersShotDown, v => Settings.helpersShotDown = v, Defaults.helpersShotDown);
        Tick("framework.crashEnemies", "CrashEnemies", () => Settings.crashEnemies, v => Settings.crashEnemies = v, Defaults.crashEnemies);
        Tick("framework.backblastHurts", "BackblastHurts", () => Settings.backblastHurts, v => Settings.backblastHurts = v, Defaults.backblastHurts);
        Tick("framework.missilesNeedTwoKeys", "MissilesNeedTwoKeys", () => Settings.missilesNeedTwoKeys, v => Settings.missilesNeedTwoKeys = v,
            Defaults.missilesNeedTwoKeys);
        Tick("framework.mailPromisesBreak", "MailPromisesBreak", () => Settings.mailPromisesBreak, v => Settings.mailPromisesBreak = v, Defaults.mailPromisesBreak);
    }

    /// <summary>Test row 789: how many pawn races carry the part, counted in the loaded Defs, and how many of them are not humanlike (none before 0.381.1).</summary>
    static void NotePatientRaces()
    {
        int races = 0, humanlike = 0;
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.race == null || !def.HasComp(typeof(CompPhobosPatient))) continue;
            races++;
            if (def.race.Humanlike) humanlike++;
        }
        Seen.Note("framework.patient-races", null, null, null, new[]
        {
            new KeyValuePair<string, double>("races", races), new KeyValuePair<string, double>("added", PatientCompInjector.Added),
            new KeyValuePair<string, double>("notHumanlike", races - humanlike),
        });
    }

    static void LogLoaded()
    {
        var report = new LoadReport(LogPrefix, ModVersion);
        report.On("gas layer: " + GasCarriers.Describe());
        report.On(Interface.ArchitectSubTabs.Describe());
        report.On(CombatExtendedSmoke.InUse
            ? "Combat Extended smoke inhalation: in use as the smoke signal"
            : CombatExtendedSmoke.Active
                ? "Combat Extended smoke inhalation: not in use (its smoke effects setting is off), the game's smoke carries fire smoke"
                : "Combat Extended: not active, the game's smoke carries fire smoke");
        const string badAir = "people keep out of smoke and carbon monoxide";
        if (Settings.keepOutOfBadAir) report.On(badAir);
        else report.Off(badAir, "setting");
        const string fireAir = "fires in closed rooms run out of air";
        if (Settings.firesNeedAir) report.On(fireAir);
        else report.Off(fireAir, "setting");
        const string flareUps = "opening a starved fire's door can make it flare up";
        if (MapComponent_PhobosFlareUps.On) report.On(flareUps);
        else report.Off(flareUps, "setting");
        int ownGases = DefDatabase<PhobosGasDef>.AllDefsListForReading.Count;
        report.On("own room gases: " + ownGases + " Def" + (ownGases == 1 ? "" : "s") + (Settings.firesGiveCarbonMonoxide ? "" : ", none from fires (setting)"));
        // Mods register their care choices after this line is written, so it names only the comp; each mod's own line names its choice.
        report.On("patient comp on " + PatientCompInjector.Added + " pawn race" + (PatientCompInjector.Added == 1 ? "" : "s"));
        if (Seen.Wants("framework.patient-races")) NotePatientRaces();
        string keeper = "the game's log turned back on after its 10,000-message limit (at most " + Rules.GameLogRule.MaxRevivals + " times a session)";
        if (!Settings.keepGameLogAlive) report.Off(keeper, "setting");
        else if (Logging.GameLogKeeper.NotListening != null) report.On(keeper + ", without naming the loudest message: " + Logging.GameLogKeeper.NotListening);
        else report.On(keeper);
        (string lookups, string? lookupsWhy) = Patching.CompLookupLock.Describe();
        if (lookupsWhy == null) report.On(lookups);
        else report.Off(lookups, lookupsWhy);
        const string notes = "a note after an error whose trace shows D'thorga code";
        if (!Settings.noteOurPartInErrors) report.Off(notes, "setting");
        else if (Logging.GameLogKeeper.NotListening != null) report.Off(notes, Logging.GameLogKeeper.NotListening);
        else report.On(notes);
        const string loops = "a message when a colonist keeps fetching and putting away the same thing";
        if (Settings.noticePickUpLoops) report.On(loops);
        else report.Off(loops, "setting");
        const string moodFile = "colony mood file at each save, for the mood report";
        if (Settings.writeColonyMoodFile) report.On(moodFile);
        else report.Off(moodFile, "setting");
        Sounds.PhobosSoundVolume.Apply(Settings.soundVolume);
        report.On("sound volume " + SoundVolumeRule.Percent(Settings.soundVolume) + "% on " + Sounds.PhobosSoundVolume.Marked + " sound" +
                  (Sounds.PhobosSoundVolume.Marked == 1 ? "" : "s"));
        report.On(Buildings.LinksLike.Describe());
        // Our own patch goes in here unless a tie-in has registered its mod's already (at its own start-up, either side of this line).
        Environment.RainSoakedFields.Apply();
        (string fields, bool fieldsOn, string? fieldsWhy) = Environment.RainSoakedFields.Describe();
        if (fieldsOn) report.On(fields);
        else report.Off(fields, fieldsWhy ?? "setting");
        report.On("parts bills: " + Bills.PartsBills.Applied + " applied" + (Bills.PartsBills.Failed > 0 ? ", " + Bills.PartsBills.Failed + " failed" : "")
                  + (Bills.PartsBills.OthersAllowed ? ", other mods' parts where installed" : ", always our own parts"));
        string topUps = "topping up: " + TopUp.TopUps.BuildingKindCount + " kind(s) of building by haulers, " + TopUp.TopUps.MechanoidKindCount
            + " kind(s) of mechanoid by mechanitors, " + TopUp.TopUps.VehicleKindCount + " kind(s) of vehicle by haulers";
        foreach (TopUp.PhobosTopUpDef broken in TopUp.TopUps.Problems) topUps += "; " + broken.defName + " stands down (" + broken.problem + ")";
        topUps += ", filling to " + Settings.topUpLevel;
        if (!Settings.topUpMachines) report.Off(topUps, "setting");
        else report.On(topUps);
        string drones = Recall.Recalls.KindCount + " kind(s) of drone";
        foreach (Recall.PhobosRecallDef broken in Recall.Recalls.Problems) drones += "; " + broken.defName + " stands down (" + broken.problem + ")";
        // Framework 0.958.3: what only the world part does is said to be off where no mod that uses that part is active. Before, this line called
        // each of them on by its setting alone, in a game where none of their code was loaded.
        void WorldOnly(string what, bool on)
        {
            if (World == null) report.Off(what, "no mod that uses the world part");
            else if (on) report.On(what);
            else report.Off(what, "setting");
        }
        const string rescues = "other factions can be asked to help with a breakdown";
        WorldOnly(rescues, Settings.rescues);
        const string mechanics = "a mechanic may land and work beside a breakdown";
        WorldOnly(mechanics, Settings.rescues && Settings.rescueMechanics);
        const string weakened = "a raid beaten back weakens the town it came from";
        WorldOnly(weakened, Settings.beatenRaidsWeaken);
        const string plans = "hostile factions plan their attacks, and a ripe plan becomes their next raid";
        WorldOnly(plans, Settings.factionsPlanAttacks);
        const string land = "good land grows bigger towns in new worlds", landRunning = "and in worlds already under way";
        WorldOnly(land, Settings.landShapesTowns);
        WorldOnly(landRunning, Settings.landShapesTowns && Settings.landShapesRunningWorlds);
        const string territory = "factions hold land round their towns, shaded on the world map";
        if (!Settings.factionsHoldLand) report.Off(territory, "setting");
        else if (World == null) report.Off(territory, "no mod that uses the world part");
        else if (World.TerritoryStandsDown) report.Off(territory, "RimPacts keeps its own");
        else report.On(territory + (Settings.showTerritory ? "" : " (the picture hidden)"));
        const string crossing = "crossing another faction's land is slower without a passage treaty";
        if (Settings.factionsHoldLand && Settings.crossingSlowed && World is { TerritoryStandsDown: false }) report.On(crossing);
        else report.Off(crossing, Settings.crossingSlowed ? "no land of ours" : "setting");
        const string way = "caravans can lose their way in the dark";
        WorldOnly(way, Settings.travellersLoseWay);
        const string shotDown = "what other factions send can be shot down on the way", mistakes = "air defences sometimes fire at friends";
        WorldOnly(shotDown, Settings.helpersShotDown);
        if (Settings.friendlyFire && World is { SkiesInUse: true }) report.On(mistakes);
        else report.Off(mistakes, "setting");
        if (OptionalMods.IsActive(OptionalMods.VehicleFramework))
        {
            const string shotAt = "other factions' air defences fire at the player's aircraft";
            if (Settings.aircraftShotAt) report.On(shotAt);
            else report.Off(shotAt, "setting");
        }
        const string hunted = "enemies may go to where a helper came down";
        WorldOnly(hunted, Settings.crashEnemies && Settings.helpersShotDown);
        const string callHome = "drones called home while their power covers the walk";
        if (Settings.recallInTime) report.On(callHome + ": " + drones);
        else report.Off(callHome, "setting");
        const string wrecks = "drone wrecks carried home and taken back into their platform's store";
        if (Settings.reclaimWrecks) report.On(wrecks);
        else report.Off(wrecks, "setting");
        const string lines = "power lines on the world map wear and fall";
        if (Settings.powerLinesWear) report.On(lines);
        else report.Off(lines, "setting");
        foreach ((bool on, string what) in new[]
                 {
                     (Settings.powerLinesBurn, "fallen power lines start fires"), (Settings.powerLinesCut, "enemies cut power lines"), (Settings.powerLinesTapped, "enemies tap power lines"),
                 })
            if (on) report.On(what);
            else report.Off(what, "setting");
        string standby = Power.StandbyKinds.Describe() + ", standby draw " + Settings.standbyPercent + "%";
        if (Power.StandbyKinds.OtherModActive != null) report.Off(standby, Power.StandbyKinds.OtherModActive + " does the same job");
        else if (!Settings.standbyPower) report.Off(standby, "setting");
        else report.On(standby);
        report.Log();
    }

    static readonly SettingsBook SettingsPages = SettingsBook.For("PhobosDthorga.Framework", () => "PhobosFramework_SettingsCategory".Translate());
    /// <summary>Every setting at its default, for the settings pages' changed marks and their reset.</summary>
    static readonly FrameworkSettings Defaults = new();

    /// <summary>Territory shading's presets (TE8): a tenth to six tenths, the default three.</summary>
    static readonly float[] TerritoryShadings = { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f };
    static readonly float[] PlantWearPaces = System.Array.ConvertAll(WearRule.Paces, pace => (float)pace);

    protected override SettingsBook Book => SettingsPages;

    /// <summary>The settings window's pages (owner's choice of 20 Nov 2026: pages with search, docs/development/settings-pages.md).</summary>
    void AddSettingsPages()
    {
        SettingsPages.Join(this)
            .Add(new SettingsPage("general", 0f, () => "PhobosFramework_PageGeneral".Translate(), DrawGeneral))
            .Add(new SettingsPage("machines", 2f, () => "PhobosFramework_PageMachines".Translate(), DrawMachines))
            .Add(new SettingsPage("world", 4f, () => "PhobosFramework_PageWorld".Translate(), DrawWorldMap))
            .Add(new SettingsPage("dangers", 6f, () => "PhobosFramework_PageDangers".Translate(), DrawDangers))
            .Add(new SettingsPage("fields", 8f, () => "PhobosFramework_PageFields".Translate(), DrawFields))
            .Add(new SettingsPage("logs", 10f, () => "PhobosFramework_PageLogs".Translate(), DrawLogs))
            .Add(new SettingsPage("verbose", 20f, () => "PhobosFramework_PageVerbose".Translate(), DrawVerbose))
            .Add(new SettingsPage("testing", 30f, () => "PhobosFramework_PageTesting".Translate(), DrawTesting));
    }

    /// <summary>The first page: what opens our windows, and how they look, sound and speak up.</summary>
    static void DrawGeneral(SettingsList list)
    {
        FrameworkSettings s = Settings;
        // Framework 0.362.0: the setup wizard, every page, at any time.
        list.Section("PhobosFramework_SectionSetup".Translate());
        if (list.Button("PhobosFramework_SetupButton".Translate(), "PhobosFramework_SetupButtonDesc".Translate())) Setup.SetupWizard.OpenAll();
        if (list.Button("PhobosFramework_NewsButton".Translate(), "PhobosFramework_NewsButtonDesc".Translate())) News.ModNews.OpenArchive();
        if (list.Button("PhobosFramework_GuideButton".Translate(), "PhobosFramework_GuideButtonDesc".Translate())) Guide.ModGuide.Open();
        list.Check("PhobosFramework_SettingShowNews".Translate(), ref s.showNews, Defaults.showNews, "PhobosFramework_SettingShowNewsDesc".Translate());
        list.Check("PhobosFramework_SettingOfferColonySetup".Translate(), ref s.offerColonySetup, Defaults.offerColonySetup,
            "PhobosFramework_SettingOfferColonySetupDesc".Translate());
        list.Check("PhobosFramework_SettingFirstStepsLetter".Translate(), ref s.firstStepsLetter, Defaults.firstStepsLetter,
            "PhobosFramework_SettingFirstStepsLetterDesc".Translate());
        list.Section("PhobosFramework_SectionWindows".Translate());
        list.Check("PhobosFramework_SettingMarkWhatIsNew".Translate(), ref s.markWhatIsNew, Defaults.markWhatIsNew, "PhobosFramework_SettingMarkWhatIsNewDesc".Translate());
        list.Section("PhobosFramework_SectionColonists".Translate());
        list.Check("PhobosFramework_SettingNoticePickUpLoops".Translate(), ref s.noticePickUpLoops, Defaults.noticePickUpLoops,
            "PhobosFramework_SettingNoticePickUpLoopsDesc".Translate(Rules.LoopWatchRule.TurnsForLoop.Named("TURNS")));
        if (ModsConfig.AnomalyActive)
            list.Check("PhobosFramework_SettingDuplicatesNotice".Translate(), ref s.duplicatesNotice, Defaults.duplicatesNotice,
                "PhobosFramework_SettingDuplicatesNoticeDesc".Translate());
        // Only where a mind can be kept do the two differ.
        if (OptionalMods.IsActive(OptionalMods.AlteredCarbon))
            list.Radio("PhobosFramework_SettingKeepsakesWhen".Translate(), ref s.keepsakesWhen, Defaults.keepsakesWhen,
                new[] { Identity.KeepsakesWhen.ReallyGone, Identity.KeepsakesWhen.BodyGone },
                when => ("PhobosFramework_KeepsakesWhen" + when).Translate(), when => ("PhobosFramework_KeepsakesWhen" + when + "Desc").Translate(),
                "PhobosFramework_SettingKeepsakesWhenDesc".Translate());
        list.Section("PhobosFramework_SectionMail".Translate());
        list.Radio("PhobosFramework_SettingMostMailKept".Translate(), ref s.mostMailKept, Defaults.mostMailKept, MailboxRule.MostChoices,
            most => "PhobosFramework_MostMailKeptOption".Translate(most.ToString("N0").Named("MOST")), null, "PhobosFramework_SettingMostMailKeptDesc".Translate());
        // Every promise is made in Signals and Society's letters.
        if (OptionalMods.IsActive(OptionalMods.RadioFramework))
            list.Check("PhobosFramework_SettingMailPromisesBreak".Translate(), ref s.mailPromisesBreak, Defaults.mailPromisesBreak, "PhobosFramework_SettingMailPromisesBreakDesc".Translate());
        if (!Correspondence.CorrespondenceSwitches.ShownElsewhere) Correspondence.CorrespondenceSwitches.Draw(list);
        // Framework 0.806.0 (slice fx-s6): how buildings' visual effects are drawn, as "Vehicle effects" is for vehicles.
        list.Section("PhobosFramework_SectionEffects".Translate());
        list.Radio("PhobosFramework_SettingBuildingEffects".Translate(), ref s.buildingEffects, Defaults.buildingEffects, (FxLevel[])System.Enum.GetValues(typeof(FxLevel)),
            level => ("PhobosFramework_BuildingEffects" + level).Translate(), level => ("PhobosFramework_BuildingEffects" + level + "Desc").Translate(),
            "PhobosFramework_SettingBuildingEffectsDesc".Translate());
        list.Section("PhobosFramework_SectionSound".Translate());
        bool louder = list.Slider("PhobosFramework_SettingSoundVolume".Translate(SoundVolumeRule.Percent(s.soundVolume).Named("PERCENT")), ref s.soundVolume,
                Defaults.soundVolume, 0f, SoundVolumeRule.MaxFactor,
                "PhobosFramework_SettingSoundVolumeDesc".Translate(SoundVolumeRule.Percent(SoundVolumeRule.MaxFactor).Named("MAX")), SoundVolumeRule.Snap);
        louder |= list.Figures(ref s.soundVolume, SoundVolumeRule.Figures, static x => x.ToStringPercent());
        if (louder) Sounds.PhobosSoundVolume.Apply(s.soundVolume);
        list.Note("PhobosFramework_SoundVehiclesElsewhere".Translate());
    }

    /// <summary>Machines and what feeds them: parts, topping up, wear, power lines and standby.</summary>
    static void DrawMachines(SettingsList list)
    {
        FrameworkSettings s = Settings;
        list.Section("PhobosFramework_SectionBuildCosts".Translate());
        list.Radio("PhobosFramework_SettingBillParts".Translate(), ref s.billPartsSource, Defaults.billPartsSource,
            new[] { Bills.BillPartsSource.OthersWhereInstalled, Bills.BillPartsSource.AlwaysOurs },
            source => source == Bills.BillPartsSource.AlwaysOurs ? "PhobosFramework_BillPartsOurs".Translate() : "PhobosFramework_BillPartsOthers".Translate(),
            source => source == Bills.BillPartsSource.AlwaysOurs ? "PhobosFramework_BillPartsOursDesc".Translate() : "PhobosFramework_BillPartsOthersDesc".Translate(),
            "PhobosFramework_SettingBillPartsDesc".Translate(), restart: true);
        list.Section("PhobosFramework_SectionTopUp".Translate());
        list.Check("PhobosFramework_SettingTopUpMachines".Translate(), ref s.topUpMachines, Defaults.topUpMachines, "PhobosFramework_SettingTopUpMachinesDesc".Translate());
        using (list.Needs(s.topUpMachines, "PhobosFramework_SettingTopUpMachines".Translate()))
        {
            list.Radio("PhobosFramework_SettingTopUpLevel".Translate(), ref s.topUpLevel, Defaults.topUpLevel,
                (TopUpLevel[])System.Enum.GetValues(typeof(TopUpLevel)), level => ("PhobosFramework_TopUpLevel" + level).Translate(),
                level => ("PhobosFramework_TopUpLevel" + level + "Desc").Translate(), "PhobosFramework_SettingTopUpLevelDesc".Translate());
        }
        // Only with a mod whose drones have a recall (Framework 0.1038.0): without one, neither row does anything.
        if (Recall.Recalls.KindCount > 0)
        {
            list.Check("PhobosFramework_SettingRecallInTime".Translate(), ref s.recallInTime, Defaults.recallInTime, "PhobosFramework_SettingRecallInTimeDesc".Translate());
            list.Check("PhobosFramework_SettingReclaimWrecks".Translate(), ref s.reclaimWrecks, Defaults.reclaimWrecks, "PhobosFramework_SettingReclaimWrecksDesc".Translate());
        }
        list.Section("PhobosFramework_SectionPlants".Translate());
        // Always shown: the Framework's own line transformer breaks down.
        list.Check("PhobosFramework_SettingBreakdownsByUse".Translate(), ref s.breakdownsByUse, Defaults.breakdownsByUse, "PhobosFramework_SettingBreakdownsByUseDesc".Translate());
        // Only where some mod brings such machines (D'thorga Chemistry, or a building on the machine model), or vehicles, whose wear it
        // covers too (Framework 0.627.0).
        if (Plants.PlantNetworks.Part is { AnyPlant: true } || OptionalMods.IsActive(OptionalMods.VehicleFramework) || Machines.MachineKinds.Any)
        {
            list.Check("PhobosFramework_SettingPlantPartsWear".Translate(), ref s.plantPartsWear, Defaults.plantPartsWear, "PhobosFramework_SettingPlantPartsWearDesc".Translate());
            using (list.Needs(s.plantPartsWear, "PhobosFramework_SettingPlantPartsWear".Translate()))
            {
                list.Radio("PhobosFramework_SettingPlantWearPace".Translate(), ref s.plantWearPace, Defaults.plantWearPace, PlantWearPaces,
                    pace => (pace < 1f ? "PhobosFramework_PlantWearSlow" : pace > 1f ? "PhobosFramework_PlantWearFast" : "PhobosFramework_PlantWearNormal").Translate(),
                    null, "PhobosFramework_SettingPlantWearPaceDesc".Translate());
            }
            // Framework 0.1036.0 (HM342): only where there is a works, and computers to run it from.
            if (Plants.PlantNetworks.Part is { AnyPlant: true })
                list.Check("PhobosFramework_SettingDesksRunWorks".Translate(), ref s.desksRunWorks, Defaults.desksRunWorks, "PhobosFramework_SettingDesksRunWorksDesc".Translate());
            // Framework 0.1050.0 (HM289): only where there is a rotary kiln.
            if (Plants.PlantNetworks.Part is { AnyRotaryKiln: true })
                list.Check("PhobosFramework_SettingHotKilnBends".Translate(), ref s.hotKilnBends, Defaults.hotKilnBends, "PhobosFramework_SettingHotKilnBendsDesc".Translate());
            // Framework 0.1053.0 (HM213): only where there is a blast furnace.
            if (Plants.PlantNetworks.Part is { AnyBlastFurnace: true })
                list.Check("PhobosFramework_SettingColdFurnace".Translate(), ref s.coldFurnaceLosesLining, Defaults.coldFurnaceLosesLining, "PhobosFramework_SettingColdFurnaceDesc".Translate());
                list.Check("PhobosFramework_SettingMercuryCells".Translate(), ref s.mercuryCellsMayBeBuilt, Defaults.mercuryCellsMayBeBuilt, "PhobosFramework_SettingMercuryCellsDesc".Translate());
            // Framework 0.1069.0 (FC58 and FC64): only where there is a neutron source.
            if (Plants.PlantNetworks.Part is { AnyNeutronSource: true })
            {
                list.Check("PhobosFramework_SettingNeutronDose".Translate(), ref s.neutronDose, Defaults.neutronDose, "PhobosFramework_SettingNeutronDoseDesc".Translate());
                list.Check("PhobosFramework_SettingBatchesSpoil".Translate(), ref s.batchesSpoil, Defaults.batchesSpoil, "PhobosFramework_SettingBatchesSpoilDesc".Translate());
            }
            // Framework 0.1047.0 (HM481), widened in 0.1072.0 (FC82): only where there is a works that takes the dead, the bone works or the fermenter.
            if (Plants.PlantNetworks.Part is { AnyWorksTakeTheDead: true })
                list.Check("PhobosFramework_SettingBoneWorksHumanDead".Translate(), ref s.boneWorksTakesHumanDead, Defaults.boneWorksTakesHumanDead, "PhobosFramework_SettingBoneWorksHumanDeadDesc".Translate());
            // Framework 0.1048.0 (HM500): only where a works smokes at home.
            if (Plants.PlantNetworks.Part is { AnySmoky: true })
                list.Check("PhobosFramework_SettingWorksSmokeIll".Translate(), ref s.worksSmokeMakesIll, Defaults.worksSmokeMakesIll, "PhobosFramework_SettingWorksSmokeIllDesc".Translate());
            // Framework 0.994.0 (SA16): only with Odyssey, which has the ships.
            if (ModsConfig.OdysseyActive)
                list.Check("PhobosFramework_SettingHitsTripMachines".Translate(), ref s.hitsTripMachines, Defaults.hitsTripMachines, "PhobosFramework_SettingHitsTripMachinesDesc".Translate());
            // Framework 0.748.0 (tf-asphalt-heater): only where some plant has a store kept hot by a heater of its own (D'thorga Chemistry's asphalt tank), or,
            // since 0.764.0 (card tf8-heater-setting), some pipe has a heating cable.
            if (Plants.PlantNetworks.Part is { AnyHeating: true } heated)
                list.Radio("PhobosFramework_SettingStoreHeater".Translate(), ref s.storeHeaterTimes, Defaults.storeHeaterTimes, heated.HeaterSteps,
                    times => times <= 1f ? "PhobosFramework_StoreHeaterAsBuilt".Translate() : "PhobosFramework_StoreHeaterTimes".Translate(times.ToString("0").Named("TIMES")),
                    null, "PhobosFramework_SettingStoreHeaterDesc".Translate(heated.HeaterSteps[^1].ToString("0").Named("MOST")));
            // MH8: only where some machine of ours runs hot (a computer, Framework 0.631.0).
            if (Machines.MachineKinds.AnyHeat)
                list.Check("PhobosFramework_SettingMachinesSlowWhenHot".Translate(), ref s.machinesSlowWhenHot, Defaults.machinesSlowWhenHot, "PhobosFramework_SettingMachinesSlowWhenHotDesc".Translate());
            // Framework 0.785.0 (wm-hydraulic-figures): where something can carry hydraulics, a vehicle or the dry dock's gate.
            if (OptionalMods.IsActive(OptionalMods.VehicleFramework) || Machines.MachineKinds.Any)
                list.Radio("PhobosFramework_SettingHydraulicFigures".Translate(), ref s.hydraulicFigures, Defaults.hydraulicFigures,
                    (Rules.HydraulicFigures[])System.Enum.GetValues(typeof(Rules.HydraulicFigures)), x => ("PhobosFramework_HydraulicFigures" + x).Translate(),
                    x => ("PhobosFramework_HydraulicFigures" + x + "Desc").Translate(), "PhobosFramework_SettingHydraulicFiguresDesc".Translate());
            // Framework 0.790.0 (wm-track-figures): where tracked vehicles can be, with Vehicle Framework.
            if (OptionalMods.IsActive(OptionalMods.VehicleFramework))
                list.Radio("PhobosFramework_SettingTrackFigures".Translate(), ref s.trackFigures, Defaults.trackFigures,
                    (Rules.TrackFigures[])System.Enum.GetValues(typeof(Rules.TrackFigures)), x => ("PhobosFramework_TrackFigures" + x).Translate(),
                    x => ("PhobosFramework_TrackFigures" + x + "Desc").Translate(), "PhobosFramework_SettingTrackFiguresDesc".Translate());
            // Framework 0.785.0 (wm-burst-oil-burns): shown with the figures above.
            if (OptionalMods.IsActive(OptionalMods.VehicleFramework) || Machines.MachineKinds.Any)
                list.Radio("PhobosFramework_SettingSpiltOil".Translate(), ref s.spiltOil, Defaults.spiltOil,
                    (Phobos.VehicleSystems.SpiltOil[])System.Enum.GetValues(typeof(Phobos.VehicleSystems.SpiltOil)), x => ("PhobosFramework_SpiltOil" + x).Translate(),
                    x => ("PhobosFramework_SpiltOil" + x + "Desc").Translate(), "PhobosFramework_SettingSpiltOilDesc".Translate());
            // Framework 0.640.0 (computers kit, CK14): only where some mod brings a machine that can be a home's store.
            if (Computing.DataStores.AnyRack)
                list.Radio("PhobosFramework_SettingStoreFull".Translate(), ref s.storeFull, Defaults.storeFull,
                    (Computing.StoreFull[])System.Enum.GetValues(typeof(Computing.StoreFull)), x => ("PhobosFramework_StoreFull" + x).Translate(),
                    x => ("PhobosFramework_StoreFull" + x + "Desc").Translate(), "PhobosFramework_SettingStoreFullDesc".Translate());
        }
        list.Section("PhobosFramework_SectionPowerLines".Translate());
        list.Check("PhobosFramework_SettingPowerLinesWear".Translate(), ref s.powerLinesWear, Defaults.powerLinesWear, "PhobosFramework_SettingPowerLinesWearDesc".Translate());
        // Fire and tapping are the power lines' alone, which D'thorga Signals and Society brings (Framework 0.956.0), so they are shown only with it
        // (the owner's card of 28 Dec 2026: "Leave them, but hide the two without Signals and Society"). Wear and cutting hold for fuel and water lines too.
        bool powerLines = OptionalMods.IsActive(OptionalMods.RadioFramework);
        if (powerLines)
            list.Check("PhobosFramework_SettingPowerLinesBurn".Translate(), ref s.powerLinesBurn, Defaults.powerLinesBurn, "PhobosFramework_SettingPowerLinesBurnDesc".Translate());
        list.Check("PhobosFramework_SettingPowerLinesCut".Translate(), ref s.powerLinesCut, Defaults.powerLinesCut, "PhobosFramework_SettingPowerLinesCutDesc".Translate());
        if (powerLines)
            list.Check("PhobosFramework_SettingPowerLinesTapped".Translate(), ref s.powerLinesTapped, Defaults.powerLinesTapped, "PhobosFramework_SettingPowerLinesTappedDesc".Translate());
        list.Section("PhobosFramework_SectionStandby".Translate());
        if (Power.StandbyKinds.OtherModActive != null) list.Note("PhobosFramework_StandbyOtherMod".Translate(Power.StandbyKinds.OtherModActive.Named("MOD")));
        list.Check("PhobosFramework_SettingStandbyPower".Translate(), ref s.standbyPower, Defaults.standbyPower,
            "PhobosFramework_SettingStandbyPowerDesc".Translate(Rules.StandbyPowerRule.DefaultStandbyPercent.Named("PERCENT")));
        using (list.Needs(s.standbyPower, "PhobosFramework_SettingStandbyPower".Translate()))
        {
            list.Check("PhobosFramework_SettingStandbyLights".Translate(), ref s.standbyLights, Defaults.standbyLights,
                "PhobosFramework_SettingStandbyLightsDesc".Translate());
            using (list.Needs(s.standbyLights, "PhobosFramework_SettingStandbyLights".Translate()))
            {
                list.Check("PhobosFramework_SettingStandbyAnimalsLight".Translate(), ref s.standbyAnimalsLight, Defaults.standbyAnimalsLight,
                    "PhobosFramework_SettingStandbyAnimalsLightDesc".Translate());
            }
            list.Check("PhobosFramework_SettingStandbyMachines".Translate(), ref s.standbyMachines, Defaults.standbyMachines,
                "PhobosFramework_SettingStandbyMachinesDesc".Translate());
            list.Check("PhobosFramework_SettingStandbyOthers".Translate(), ref s.standbyOthers, Defaults.standbyOthers,
                "PhobosFramework_SettingStandbyOthersDesc".Translate());
            list.Check("PhobosFramework_SettingStandbyDoors".Translate(), ref s.standbyDoors, Defaults.standbyDoors,
                "PhobosFramework_SettingStandbyDoorsDesc".Translate());
            list.Radio("PhobosFramework_SettingStandbyPercent".Translate(), ref s.standbyPercent, Defaults.standbyPercent,
                Rules.StandbyPowerRule.StandbyPercents, percent => "PhobosFramework_StandbyPercentOption".Translate(percent.Named("PERCENT")),
                null, "PhobosFramework_SettingStandbyPercentDesc".Translate());
        }
    }

    /// <summary>What other factions do, the land they hold and the skies over the world map.</summary>
    static void DrawWorldMap(SettingsList list)
    {
        FrameworkSettings s = Settings;
        // Dispatches, territory and the skies are the Framework's world part's (Framework 0.957.0; docs/development/framework-homes.md, slice fh-s6), which
        // loads only while Vehicle Framework, D'thorga Signals and Society or D'thorga Industry is active: without it nothing reads these settings, so
        // they are not shown (the agent's choice, after the owner's card fh-line-settings of 28 Dec 2026 hid two power line settings the same way).
        // The merchants' introductions are the core's (every mod's goods are sold through them), so that one setting is always shown, in its old place.
        list.Section("PhobosFramework_SectionDispatches".Translate());
        if (World != null)
        {
            list.Check("PhobosFramework_SettingRescues".Translate(), ref s.rescues, Defaults.rescues, "PhobosFramework_SettingRescuesDesc".Translate());
            using (list.Needs(s.rescues, "PhobosFramework_SettingRescues".Translate()))
            {
                list.Check("PhobosFramework_SettingRescueMechanics".Translate(), ref s.rescueMechanics, Defaults.rescueMechanics, "PhobosFramework_SettingRescueMechanicsDesc".Translate());
            }
            list.Check("PhobosFramework_SettingBeatenRaidsWeaken".Translate(), ref s.beatenRaidsWeaken, Defaults.beatenRaidsWeaken,
                "PhobosFramework_SettingBeatenRaidsWeakenDesc".Translate(((int)Rules.TownLossRule.RecoverDays).Named("DAYS"),
                    ((int)System.Math.Round(Rules.TownLossRule.LeastDefenderShare * 100)).Named("PERCENT")));
            list.Check("PhobosFramework_SettingFactionsPlanAttacks".Translate(), ref s.factionsPlanAttacks, Defaults.factionsPlanAttacks,
                "PhobosFramework_SettingFactionsPlanAttacksDesc".Translate());
        }
        list.Check("PhobosFramework_SettingMerchantIntroductions".Translate(), ref s.merchantIntroductions, Defaults.merchantIntroductions,
            "PhobosFramework_SettingMerchantIntroductionsDesc".Translate());
        if (World is not { } world) return;
        list.Check("PhobosFramework_SettingLandShapesTowns".Translate(), ref s.landShapesTowns, Defaults.landShapesTowns, "PhobosFramework_SettingLandShapesTownsDesc".Translate());
        using (list.Needs(s.landShapesTowns, "PhobosFramework_SettingLandShapesTowns".Translate()))
        {
            list.Check("PhobosFramework_SettingLandShapesRunningWorlds".Translate(), ref s.landShapesRunningWorlds, Defaults.landShapesRunningWorlds,
                "PhobosFramework_SettingLandShapesRunningWorldsDesc".Translate());
        }
        // Framework 0.695.0: territory (docs/development/territories.md, TE8 and its settings).
        list.Section("PhobosFramework_SectionTerritory".Translate());
        if (list.Check("PhobosFramework_SettingFactionsHoldLand".Translate(), ref s.factionsHoldLand, Defaults.factionsHoldLand, "PhobosFramework_SettingFactionsHoldLandDesc".Translate()))
            World?.TerritoryStale();
        using (list.Needs(s.factionsHoldLand, "PhobosFramework_SettingFactionsHoldLand".Translate()))
        {
            list.Check("PhobosFramework_SettingShowTerritory".Translate(), ref s.showTerritory, Defaults.showTerritory, "PhobosFramework_SettingShowTerritoryDesc".Translate());
            using (list.Needs(s.showTerritory, "PhobosFramework_SettingShowTerritory".Translate()))
            {
                if (s.showTerritory)
                    list.Radio("PhobosFramework_SettingTerritoryShading".Translate(), ref s.territoryShading, Defaults.territoryShading, TerritoryShadings,
                        shading => shading.ToStringPercent(), null, "PhobosFramework_SettingTerritoryShadingDesc".Translate());
            }
            TerritoryFigures crossing = world.Territory;
            list.Check("PhobosFramework_SettingCrossingSlowed".Translate(), ref s.crossingSlowed, Defaults.crossingSlowed,
                "PhobosFramework_SettingCrossingSlowedDesc".Translate(crossing.crossingSlower.ToStringPercent().Named("SHARE"),
                    crossing.borderWaitHours.ToString("0.#").Named("HOURS")));
            // Only vehicles go to sea.
            if (OptionalMods.IsActive(OptionalMods.VehicleFramework))
            {
                list.Check("PhobosFramework_SettingBoatsHeld".Translate(), ref s.boatsHeld, Defaults.boatsHeld, "PhobosFramework_SettingBoatsHeldDesc".Translate());
            }
        }
        list.Check("PhobosFramework_SettingTravellersLoseWay".Translate(), ref s.travellersLoseWay, Defaults.travellersLoseWay,
            "PhobosFramework_SettingTravellersLoseWayDesc".Translate(world.WayLossMost.ToStringPercent().Named("SHARE")));
        list.Section("PhobosFramework_SectionSkies".Translate());
        list.Check("PhobosFramework_SettingHelpersShotDown".Translate(), ref s.helpersShotDown, Defaults.helpersShotDown, "PhobosFramework_SettingHelpersShotDownDesc".Translate());
        using (list.Needs(s.helpersShotDown, "PhobosFramework_SettingHelpersShotDown".Translate()))
        {
            list.Check("PhobosFramework_SettingCrashEnemies".Translate(), ref s.crashEnemies, Defaults.crashEnemies, "PhobosFramework_SettingCrashEnemiesDesc".Translate());
        }
        if (OptionalMods.IsActive(OptionalMods.VehicleFramework))
        {
            list.Check("PhobosFramework_SettingAircraftShotAt".Translate(), ref s.aircraftShotAt, Defaults.aircraftShotAt, "PhobosFramework_SettingAircraftShotAtDesc".Translate());
            using (list.Needs(s.aircraftShotAt, "PhobosFramework_SettingAircraftShotAt".Translate()))
            {
                list.Check("PhobosFramework_SettingCrewlessIgnoreDefences".Translate(), ref s.crewlessIgnoreDefences, Defaults.crewlessIgnoreDefences,
                    "PhobosFramework_SettingCrewlessIgnoreDefencesDesc".Translate());
                // Of no use while crewless flights ignore defences altogether.
                if (!s.crewlessIgnoreDefences)
                    list.Radio("PhobosFramework_SettingCrewlessRisk".Translate(), ref s.crewlessRiskPercent, Defaults.crewlessRiskPercent, FrameworkSettings.CrewlessRiskChoices,
                        percent => "PhobosFramework_CrewlessRiskOption".Translate(percent.Named("PERCENT")), null, "PhobosFramework_SettingCrewlessRiskDesc".Translate());
            }
        }
        if (world.SkiesInUse)
            list.Check("PhobosFramework_SettingFriendlyFire".Translate(), ref s.friendlyFire, Defaults.friendlyFire, "PhobosFramework_SettingFriendlyFireDesc".Translate());
    }

    /// <summary>What burns, poisons, irradiates and is launched.</summary>
    static void DrawDangers(SettingsList list)
    {
        FrameworkSettings s = Settings;
        list.Section("PhobosFramework_SectionGases".Translate());
        list.Check("PhobosFramework_SettingFiresGiveCarbonMonoxide".Translate(), ref s.firesGiveCarbonMonoxide, Defaults.firesGiveCarbonMonoxide,
            "PhobosFramework_SettingFiresGiveCarbonMonoxideDesc".Translate());
        list.Check("PhobosFramework_SettingKeepOutOfBadAir".Translate(), ref s.keepOutOfBadAir, Defaults.keepOutOfBadAir,
            "PhobosFramework_SettingKeepOutOfBadAirDesc".Translate());
        list.Check("PhobosFramework_SettingFiresNeedAir".Translate(), ref s.firesNeedAir, Defaults.firesNeedAir,
            "PhobosFramework_SettingFiresNeedAirDesc".Translate());
        using (list.Needs(s.firesNeedAir, "PhobosFramework_SettingFiresNeedAir".Translate()))
        {
            using (list.Needs(s.firesGiveCarbonMonoxide, "PhobosFramework_SettingFiresGiveCarbonMonoxide".Translate()))
            {
                list.Check("PhobosFramework_SettingFlareUps".Translate(), ref s.flareUps, Defaults.flareUps,
                    "PhobosFramework_SettingFlareUpsDesc".Translate());
            }
        }
        list.Section("PhobosFramework_SectionRadiation".Translate());
        if (!RadiationDoses.Active) list.Note("PhobosFramework_RadiationNeedsModel".Translate());
        list.Check("PhobosFramework_SettingRadiationFromNuclear".Translate(), ref s.radiationFromNuclear, Defaults.radiationFromNuclear,
            "PhobosFramework_SettingRadiationFromNuclearDesc".Translate());
        list.Check("PhobosFramework_SettingRadiationFromAntimatter".Translate(), ref s.radiationFromAntimatter, Defaults.radiationFromAntimatter,
            "PhobosFramework_SettingRadiationFromAntimatterDesc".Translate());
        list.Radio("PhobosFramework_SettingCapsuleGrade".Translate(), ref s.capsuleGrade, Defaults.capsuleGrade,
            (Rules.CapsuleGrade[])System.Enum.GetValues(typeof(Rules.CapsuleGrade)), grade => ("PhobosFramework_CapsuleGrade" + grade).Translate(),
            grade => ("PhobosFramework_CapsuleGrade" + grade + "Desc").Translate(
                Rules.RadioisotopeRule.VeryHotCelsius.ToString("#,0").Named("DEGREES"), ((float)Rules.RadioisotopeRule.RealisticChance).ToStringPercent().Named("CHANCE")),
            "PhobosFramework_SettingCapsuleGradeDesc".Translate());
        // Framework 0.634.0 (docs/development/launch-kit.md): the launch kit's two settings.
        list.Section("PhobosFramework_SectionLaunches".Translate());
        list.Radio("PhobosFramework_SettingLaunchSmoke".Translate(), ref s.launchSmoke, Defaults.launchSmoke,
            (Rules.LaunchSmoke[])System.Enum.GetValues(typeof(Rules.LaunchSmoke)), level => ("PhobosFramework_LaunchSmoke" + level).Translate(), null,
            "PhobosFramework_SettingLaunchSmokeDesc".Translate());
        list.Check("PhobosFramework_SettingBackblastHurts".Translate(), ref s.backblastHurts, Defaults.backblastHurts, "PhobosFramework_SettingBackblastHurtsDesc".Translate());
        // Framework 0.958.0 (docs/development/framework-homes.md, slice fh-s6.2): strikes and their launch keys are the world part's, so without it
        // nothing reads these two, and they are not shown (as the owner chose for the world part's other settings, card fh-world-settings-hidden).
        if (World != null)
        {
            list.Check("PhobosFramework_SettingMissilesNeedTwoKeys".Translate(), ref s.missilesNeedTwoKeys, Defaults.missilesNeedTwoKeys,
                "PhobosFramework_SettingMissilesNeedTwoKeysDesc".Translate());
            list.Radio("PhobosFramework_SettingNuclearTown".Translate(), ref s.nuclearTown, Defaults.nuclearTown,
                (Strikes.NuclearTownEnd[])System.Enum.GetValues(typeof(Strikes.NuclearTownEnd)), end => ("PhobosFramework_NuclearTown" + end).Translate(),
                end => ("PhobosFramework_NuclearTown" + end + "Desc").Translate(), "PhobosFramework_SettingNuclearTownDesc".Translate());
        }
    }

    /// <summary>Fields and the weather over them.</summary>
    static void DrawFields(SettingsList list)
    {
        FrameworkSettings s = Settings;
        list.Section("PhobosFramework_SectionFields".Translate());
        if (list.Check("PhobosFramework_SettingRainSoaksFields".Translate(), ref s.rainSoaksFields, Defaults.rainSoaksFields,
                "PhobosFramework_SettingRainSoaksFieldsDesc".Translate(Environment.RainSoakedFields.SoakedFactor.ToString("0.#").Named("FACTOR"))))
        {
            Environment.RainSoakedFields.Apply();
        }
        // Only where some mod brings such instruments (D'thorga Weather).
        if (Forecasts.WeatherInstruments.Exist)
        {
            list.Section("PhobosFramework_SectionWeather".Translate());
            list.Radio("PhobosFramework_SettingWeatherCard".Translate(), ref s.weatherCard, Defaults.weatherCard,
                (Forecasts.WeatherCardPlace[])System.Enum.GetValues(typeof(Forecasts.WeatherCardPlace)), place => ("PhobosFramework_WeatherCard" + place).Translate(), null,
                "PhobosFramework_SettingWeatherCardDesc".Translate());
            list.Check("PhobosFramework_SettingFrostWarnings".Translate(), ref s.frostWarnings, Defaults.frostWarnings, "PhobosFramework_SettingFrostWarningsDesc".Translate());
            list.Check("PhobosFramework_SettingSowingLetters".Translate(), ref s.sowingLetters, Defaults.sowingLetters, "PhobosFramework_SettingSowingLettersDesc".Translate());
        }
    }

    /// <summary>How fast the game runs with our mods, and what they write down.</summary>
    static void DrawLogs(SettingsList list)
    {
        FrameworkSettings s = Settings;
        list.Section("PhobosFramework_SectionPerformance".Translate());
        if (list.Check("PhobosFramework_SettingQuickCompLookups".Translate(), ref s.quickCompLookups, Defaults.quickCompLookups,
                "PhobosFramework_SettingQuickCompLookupsDesc".Translate()))
        {
            Patching.CompLookupLock.Apply();
        }
        list.Check("PhobosFramework_SettingPlacesRestByThemselves".Translate(), ref s.placesRestByThemselves, Defaults.placesRestByThemselves,
            "PhobosFramework_SettingPlacesRestByThemselvesDesc".Translate(RimWorld.GenDate.ToStringTicksToPeriod(Rules.PlaceRestRule.UnvisitedTicks).Named("PERIOD")));
        list.Check("PhobosFramework_SettingPlacesPeopleLiveBySums".Translate(), ref s.placesPeopleLiveBySums, Defaults.placesPeopleLiveBySums,
            "PhobosFramework_SettingPlacesPeopleLiveBySumsDesc".Translate());
        list.Section("PhobosFramework_SectionLogFiles".Translate());
        list.Check("PhobosFramework_SettingKeepGameLogAlive".Translate(), ref s.keepGameLogAlive, Defaults.keepGameLogAlive,
            "PhobosFramework_SettingKeepGameLogAliveDesc".Translate(Rules.GameLogRule.MaxRevivals.Named("COUNT")));
        list.Check("PhobosFramework_SettingNoteOurPartInErrors".Translate(), ref s.noteOurPartInErrors, Defaults.noteOurPartInErrors,
            "PhobosFramework_SettingNoteOurPartInErrorsDesc".Translate(Rules.ErrorAttributionRule.MaxNotesPerSession.Named("COUNT")));
        list.Check("PhobosFramework_SettingWriteColonyMoodFile".Translate(), ref s.writeColonyMoodFile, Defaults.writeColonyMoodFile,
            "PhobosFramework_SettingWriteColonyMoodFileDesc".Translate(Mood.ColonyMoodFile.OutputPath.Named("PATH")));
        // Both work only in dev mode (FrameworkDebugActions, PatchedDefsDump), so they are shown only there (settings audit, 20 Nov 2026).
        if (!Prefs.DevMode) return;
        list.Section("PhobosFramework_SectionDeveloper".Translate());
        list.Check("PhobosFramework_SettingShowGasOverlay".Translate(), ref s.showGasOverlay, Defaults.showGasOverlay,
            "PhobosFramework_SettingShowGasOverlayDesc".Translate());
        list.Check("PhobosFramework_SettingWritePatchedDefs".Translate(), ref s.writePatchedDefsOnce, Defaults.writePatchedDefsOnce,
            "PhobosFramework_SettingWritePatchedDefsDesc".Translate(Debug.PatchedDefsDump.OutputPath.Named("PATH")), restart: true);
    }

    /// <summary>Verbose logging (owner, 16 Nov 2026): the master switch, then a tick for each log of ours, named as its lines are headed in the log.</summary>
    static void DrawVerbose(SettingsList list)
    {
        FrameworkSettings s = Settings;
        list.Note("PhobosFramework_SectionVerboseDesc".Translate());
        list.Check("PhobosFramework_SettingVerboseAll".Translate(), ref s.verboseAll, Defaults.verboseAll, "PhobosFramework_SettingVerboseAllDesc".Translate());
        list.Section("PhobosFramework_SectionVerbose".Translate());
        foreach (Logging.LogTopic topic in Logging.Logs.Topics)
        {
            // Under the master switch every tick shows on and greyed, and none is marked as changed.
            bool on = s.verboseAll || s.Verbose(topic.Key);
            if (list.Check("PhobosFramework_SettingVerboseTopic".Translate(topic.Label.Named("LOG")), ref on, s.verboseAll ? null : false,
                    "PhobosFramework_SettingVerboseTopicDesc".Translate(), enabled: !s.verboseAll) && !s.verboseAll)
            {
                s.SetVerbose(topic.Key, on);
            }
        }
    }

    /// <summary>Seen-in-play notes (owner, 17 Nov 2026): for testing with D'thorga Companion's Tests page; off by default.</summary>
    static void DrawTesting(SettingsList list)
    {
        FrameworkSettings s = Settings;
        list.Check("PhobosFramework_SettingNoteSeenInPlay".Translate(), ref s.noteSeenInPlay, Defaults.noteSeenInPlay,
            "PhobosFramework_SettingNoteSeenInPlayDesc".Translate(Debug.SeenInPlay.OutputPath.Named("PATH")));
        // Framework 0.138.0 (seen-in-play checks, E8): greyed while notes are off, as it says nothing without them.
        list.Check("PhobosFramework_SettingSayWhenTestHappens".Translate(), ref s.sayWhenTestHappens, Defaults.sayWhenTestHappens,
            "PhobosFramework_SettingSayWhenTestHappensDesc".Translate(), enabled: s.noteSeenInPlay);
    }
}
