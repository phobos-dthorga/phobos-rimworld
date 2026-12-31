using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Patching;
using Phobos.Framework.Rules;
using Phobos.Shared;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>Player preferences for vehicle systems. Physics lives in the system Defs and the rules Def, never here.</summary>
public class VehicleSystemsSettings : ModSettings
{
    public enum Scope
    {
        AllVehicles,
        PhobosOnly,
    }

    /// <summary>Which vehicles get systems at all. Needs a restart.</summary>
    public Scope scope = Scope.AllVehicles;
    /// <summary>Package IDs (lower case) whose vehicles get no systems. Needs a restart.</summary>
    public List<string> disabledPackages = new();
    /// <summary>Loadout kinds that are off. Needs a restart.</summary>
    public List<string> disabledKinds = new();
    /// <summary>How a vehicle's standing switches show on the command bar (Framework 0.1035.0; the owner's cards of 31 Dec 2026). Live.</summary>
    public Phobos.Framework.Vehicles.Rules.SwitchesShown barSwitches = Phobos.Framework.Vehicles.Rules.SwitchesShown.Dashboard;
    /// <summary>The families of buttons (<see cref="PhobosBarFamilyDef"/>, by Def name) that are not gathered into a tile. Live.</summary>
    public List<string> barFamiliesOff = new();
    /// <summary>The buttons the player pinned to the bar, by their ids. Live.</summary>
    public List<string> barPins = new();
    /// <summary>The player's own switch presets. Live.</summary>
    public List<SavedSwitchPreset> barPresets = new();
    /// <summary>System Defs that are off. Live.</summary>
    public List<string> disabledSystems = new();
    /// <summary>Figures only: the systems run and show, but nothing happens to the vehicle. Live.</summary>
    public bool showOnly;
    /// <summary>Chemfuel thickens in deep cold the way diesel gels. Live.</summary>
    public bool fuelGelling;
    /// <summary>A flammable load explodes when its tank is destroyed under it (owner, 8 Nov 2026: on, with this setting to turn it off). Live.</summary>
    public bool tankExplosions = true;
    /// <summary>A tank holds one kind of fluid until its compartment upgrades are fitted (owner, 9 Nov 2026: on). Off, every liquid tank has its most compartments free. Live.</summary>
    public bool tankCompartmentsNeedUpgrades = true;
    /// <summary>A destroyed part needs replacement supplies; ordinary damage stays free (vehicle health, slice 3). Live.</summary>
    public bool destroyedPartsNeedSupplies = true;
    /// <summary>How much of the part an engine or transmission costs to replace: at 100%, the whole part. Live.</summary>
    public float wholePartShare = 1f;
    /// <summary>How much of the full materials any other destroyed part costs to replace. Agent default. Live.</summary>
    public float otherPartShare = 0.5f;
    /// <summary>Colonists can patch leaks and shorts in the field. Live.</summary>
    public bool fieldFixes = true;
    public bool tuningNeedsRig = true;
    /// <summary>A vehicle whose footprint is at least this many cells long has its dyno-bay work done where it stands (Framework 0.557.0;
    /// owner, 9 Dec 2026, for the Globemaster). 0 turns it off. Agent default: 20, which takes the C-17 (29 long) and no truck. Live.</summary>
    public int noRigLength = 20;
    /// <summary>What the time to fit and tune is multiplied by (Framework 0.91.0; owner, 11 Nov 2026: a day or more each by default, with
    /// presets). Live: waiting work takes the new figure.</summary>
    public float fitTimeFactor = 1f;
    /// <summary>What the materials to fit and tune are multiplied by (Framework 0.91.0). Live.</summary>
    public float fitMaterialFactor = 1f;
    /// <summary>Added to how many colonists may work on one vehicle job at once, which goes by the vehicle's size (the owner's cards of
    /// 7 Dec 2026, "by vehicle size, with a setting"; <see cref="VehicleWorkLimits"/>). Live.</summary>
    public int workersPerJobAdjust;
    /// <summary>A bigger vehicle costs more to fit and tune, by its weight (Framework 0.91.0). Live.</summary>
    public bool fitCostScalesWithWeight = true;
    /// <summary>Sling loads (Framework 0.92.0; owner, 11 Nov 2026: each of these a setting): a hot day lifts less. Live.</summary>
    public bool slingHeatDerating = true;
    /// <summary>A colonist hooks a sling load up; off, the helicopter does it itself. Live.</summary>
    public bool slingGroundCrew = true;
    /// <summary>Sling slice 2 (Framework 0.101.0; owner, 11 Nov 2026: each a setting): strong wind or a storm grounds a lift. Live.</summary>
    public bool slingWeather = true;
    /// <summary>A slung flight flies slower and burns more fuel per tile. Live.</summary>
    public bool slingSlowFlight = true;
    /// <summary>Emergency release in flight, and a load dropped when its helicopter crashes; off, no release and a crash keeps the load. Live.</summary>
    public bool slingRelease = true;
    /// <summary>Vehicles without a drivetrain of ours may tow, on the plain rule (Framework 0.101.0; owner, 11 Nov 2026: off by default, with a
    /// warning). Live.</summary>
    public bool hitchOthersPlainRule;
    /// <summary>A vehicle that tows takes a wider way round, and its route is checked for its trailer (Framework 0.277.0; agent default on: it
    /// risks nothing of the player's, and only lengthens a route). Live.</summary>
    public bool hitchWiderWay = true;
    /// <summary>A vehicle fitted with a control radio may be driven from a radio station with nobody aboard (Framework 0.278.0;
    /// docs/development/autonomous-vehicles.md: the risk is moderate, so on by default). Live: off, no vehicle is driven from afar.</summary>
    public bool remoteControl = true;
    /// <summary>A remote gun (a turret no seat works, on a vehicle with the remote control kit) fires by itself without a station's picture
    /// (Framework 0.280.0; the owner's card of 24 Nov 2026: off by default, the risk is high). Live.</summary>
    public bool remoteGunsFireAlone;
    /// <summary>A vehicle with the route kit may follow a leader or run a loop with nobody aboard (Framework 0.281.0; autonomous-vehicles.md,
    /// step 7a: the risk is moderate, so on by default). Live: off, no vehicle follows or loops, and one doing so stops.</summary>
    public bool routeControl = true;
    /// <summary>A mechanitor may drive a vehicle with the mech control link through their bandwidth (Framework 0.282.0; step 7b; Biotech).
    /// Live: off, no vehicle is driven by a mechanitor, and one driving stops.</summary>
    public bool mechControl = true;
    /// <summary>A vehicle driven from afar prefers ground where its link holds (Framework 0.279.0; autonomous-vehicles.md, step 8: risk low,
    /// so on by default, an agent default for the owner to revise). Live.</summary>
    public bool remoteKeepToCover = true;
    /// <summary>Another faction's vehicle may be found with fittings and a tune.</summary>
    public bool enemyFitSets = true;
    public DisplayMode displayMode = DisplayMode.Plain;
    /// <summary>Small marks drift along the systems schematic's pipes while something flows (Framework 0.363.0; the owner's answer of 28 Nov
    /// 2026: a preference that starts off). Off, colour alone shows what flows. Looks only. Live.</summary>
    public bool schematicFlowMarks;
    /// <summary>The drivetrain and turbines: off, figures only, or feeding load, heat and the speed cap. Live.</summary>
    public DrivetrainMode drivetrainMode = DrivetrainMode.Full;
    /// <summary>Fuel follows the engine model's load instead of the vehicle author's flat rates. On by default since Framework 0.131.0
    /// (owner, 18 Nov 2026, reversing the default of 8 Nov 2026): the author's rate still holds at a nominal cruise. Live.</summary>
    public bool loadDependentFuel = true;
    /// <summary>What happens when a jet is too heavy or the day too hot for it to hover onto its pad (owner, 8 Nov 2026: a choice). Live.</summary>
    public HoverLimit hoverLimit = HoverLimit.RefusePadUseRunway;
    /// <summary>A steam boiler without a fusible plug explodes if its crown sheet is uncovered (owner, 8 Nov 2026: off by default, with
    /// a warning). Live.</summary>
    public bool boilerExplosions;
    /// <summary>Water stops draw a steam locomotive's real tender or tank capacity instead of a tenth of it (owner, 8 Nov 2026: scaled by
    /// default). Live.</summary>
    public bool realisticFeedWater;
    /// <summary>A fuel-burning night heater keeps a closed cab warm while a caravan camps (owner, 8 Nov 2026: a setting, off). Live.</summary>
    public bool nightHeater;
    /// <summary>Blind flying (Framework 0.110.0, avionics A1): an aircraft without working instruments takes off at night or in fog with a
    /// warning instead of being refused (owner, 13 Nov 2026: refuse by default, a setting to warn only).</summary>
    public bool blindFlightWarnOnly;
    /// <summary>A crew whose oxygen fails at height is short of breath for a while (Framework 0.119.0, avionics A14; owner, 13 and 17 Nov 2026: a
    /// setting, off by default, giving a short-lived condition of our own). Live.</summary>
    public bool altitudeHypoxia;
    /// <summary>A flare that reaches dry ground may start a fire there (Framework 0.482.0; slice 12 of the 6 Dec 2026 round, ACM18; the owner's
    /// card of 6 Dec 2026: a setting, off by default). High risk: buildings and crops, at once and partly unseen. Live.</summary>
    public bool flaresStartFires;
    /// <summary>A fixed share of a cluster bomb's bomblets does not go off and lies where it fell, a hazard to whoever steps on it (Framework 0.919.0;
    /// AR23 of docs/development/aircraft-attack-runs.md; the owner's card ar-duds: a setting, off by default). High risk: our own people, long
    /// after the raid. Live: a run keeps what it was ordered with.</summary>
    public bool clusterDuds;
    /// <summary>Aircraft may drop very large bombs, whose burst fells a wood and kills anyone in the open near it, our own too (Framework 0.962.0; docs/development/
    /// ramp-bombs.md; the owner's card of 29 Dec 2026: a setting, on by default). High risk, and never by surprise: the player lays each one, and its preview
    /// counts who of ours it reaches. Live: off, a run already ordered keeps its bomb aboard.</summary>
    public bool largeBombs = true;
    /// <summary>An aircraft over a map can be shot down: its worn controls, its airframe, its engines and its crew decide whether it stays up, and it is
    /// steered down, slides and may burn (Framework 0.923.0; AR36 to AR40 of docs/development/aircraft-attack-runs.md; the owner's card
    /// ar-shot-down: a setting, on by default). High risk: an aircraft and its crew at once. Live: one already coming down finishes.</summary>
    public bool aircraftShotDown = true;
    /// <summary>With Combat Extended, a weapon reaches an aircraft over a map, or down from one, only by the straight line (Framework 0.998.0; GP3 of
    /// docs/development/aircraft-protection.md).</summary>
    public bool heightIsArmour = true;
    /// <summary>An aircraft landing in poor visibility without its instruments, or with its flight controls shot about, may land hard and
    /// damage its landing gear (avionics A4; aircraft service-life upgrades, 21 Nov 2026). Moderate risk (agent's grade: damage to a part,
    /// never the crew, after the player's own choice to land), so on. Live.</summary>
    public bool roughLandings = true;
    /// <summary>An aircraft's sight, night sight and radar decide how well it aims (avionics A10, A11; aircraft service-life upgrades, 21 Nov
    /// 2026). Low risk (agent's grade), so on. Live.</summary>
    public bool avionicsAim = true;
    /// <summary>A submersible under sea ice on the world map cannot come up, raise a mast or launch where the ice is thicker than its hull can break
    /// (Framework 0.731.0; SF15, SF21; the owner's answer to sf-ice-and-moments). Moderate risk (the record's grade): air and charge while no thin ice
    /// is in reach, warned by the boat's ice line and its reserve. On. Off: ice never traps a boat. Live.</summary>
    public bool trappedUnderIce = true;
    /// <summary>A hit on a submarine's pressure hull holes the compartment it lands in, water comes in faster the deeper she is, and with more
    /// water than her ballast can lift, or deeper than her damaged hull allows, she blows her tanks and comes up (Framework 0.833.0; SB42, SF19 to
    /// SF21). High risk (the record's grade), on by the owner's card sf-flood-risk: "On by default, but the player can disable if they so choose,
    /// especially within the setup wizard". Off: hits still reach inside, but nothing floods. Live.</summary>
    public bool hullsFlood = true;
    /// <summary>A vehicle with a walk-in cabin (the Osprey) can be walked into, on the ground or in flight (Framework, vehicle cabins; owner, 22 Nov
    /// 2026: on, "a setting people can turn off"). Low risk (agent's grade): it moves the player's people, never harms them. Live.</summary>
    public bool vehicleCabins = true;
    /// <summary>A vehicle caravan keeps going at night while every vehicle has a rested driver, a passenger taking over from a tired one
    /// (Framework 0.214.0, B3; owner, 13 Nov 2026: "a setting, off by default", about twice the ground in a day). Moderate (agent's grade):
    /// people arrive tired and fuel burns faster; nobody is harmed by it. Off by the owner's choice. Live.</summary>
    public bool driveThroughNight;
    /// <summary>Hotboxing (Framework 0.233.0; docs/development/vehicle-hotboxing.md; the owner, 12 Nov 2026: "everything is a setting"): a rider
    /// who smokes fills a closed cab, and the others share the high and remember it. Moderate (agent's grade): a mood swing and a slower
    /// driver, never harm beyond the drug's own; on by default. Live.</summary>
    public bool hotboxing = true;
    /// <summary>People use parked vehicles (Framework 0.289.0; docs/development/vehicle-parked-use.md; the owner's cards of 25 Nov 2026): colonists
    /// go to the colony's parked vehicles by themselves, to sit with the radio, for a hotbox session, to warm up, to nap with no bed, and to eat
    /// and drink from its stores when the map has nothing else. Low risk (agent's grade: their own stores and battery, in sight), so on. Each
    /// vehicle's "Open to the colony" switch keeps one for the road. Live.</summary>
    public bool parkedVehicleUse = true;
    /// <summary>A visitor's radio plays on past the starting battery's start line, so a vehicle can be found flat in the morning (Framework
    /// 0.289.0; the owner's card of 25 Nov 2026: guarded by default, the harsh way as a setting, off). Live.</summary>
    public bool visitorsFlattenBattery;
    /// <summary>A lead-acid house battery left run down in deep cold freezes and cracks, and is lost with its tray (Framework 0.333.0; the owner's
    /// card of 27 Nov 2026, "lead-acid, honest"). A slow loss with a warning, so on by default (shared rules, designs.md). Live.</summary>
    public bool houseBatteryFreezes = true;
    /// <summary>A lead-acid house battery loses capacity to deep drains and to sitting run down (Framework 0.344.0; the owner's card of 27 Nov
    /// 2026, "Deep-discharge wear"). A slow loss, shown on the battery, so on by default (shared rules, designs.md). Live.</summary>
    public bool houseBatteryWear = true;
    /// <summary>Another mod's air defence sees our aircraft in flight on the world map and may shoot at them (Framework 0.119.0, AD3; owner,
    /// 13 Nov 2026). Shown only while The Dead Man's Switch - Expedition is active. Live.</summary>
    public bool airDefenceSeesAircraft = true;
    /// <summary>An engine's service falls due as soon as its oil is low, so a worn engine burning oil calls a mechanic early (owner, 10 Nov
    /// 2026: oil use is a reason to service, with a setting to make it only a cost: on). Live.</summary>
    public bool lowOilCallsService = true;
    /// <summary>A turbocharger that fails while the engine runs sends pieces of its compressor wheel into the engine, taking a share of the
    /// engine's health (Framework 0.320.0; the owner's card of 26 Nov 2026). Risk moderate, the agent's grade the owner chose (a slow loss seen
    /// coming: low boost and blue smoke first): on. Live.</summary>
    public bool turboFailureDamagesEngine = true;
    /// <summary>Lights, heaters and climate control take power from the engine through the alternator, so they cost a little heat, and
    /// fuel when fuel follows the engine model (crosslink 5; owner, 10 Nov 2026: on, with this setting to turn it off). Live.</summary>
    public bool accessoriesLoadEngine = true;
    /// <summary>On a descent on the world map the brakes heat and, hot, fade, so a laden vehicle slows (Framework 0.251.0; the owner's choice of
    /// 23 Nov 2026: "its own setting, on by default"; risk graded moderate: a slower trip and faster pad wear, never a crash). Off: descents
    /// still cost the brakes wear by the energy they take, but never heat them. Live.</summary>
    public bool brakeFade = true;
    /// <summary>Rough ground wears tyres, tracks and suspension faster than a road (crosslink 6; owner, 10 Nov 2026: a setting, on). Live.</summary>
    public bool roughGroundWear = true;
    /// <summary>A vehicle of the player's on a drive the player did not order (an errand, a tow, a push, a caravan setting off) passes over
    /// traps without setting them off (Framework 0.213.0, VehicleTraps; owner, 21 Nov 2026: "enabled by default"). It takes risk away rather
    /// than adding it. Live.</summary>
    public bool errandsPassTraps = true;
    /// <summary>Headlights light the ground ahead of the vehicle (Framework 0.104.0; owner, 12 Nov 2026: by default). Off, they still draw
    /// on the battery and give no light: for a player who wants every last tick. Live.</summary>
    public bool headlightBeams = true;
    /// <summary>Vehicles' visual effects (Framework 0.321.0; the owner's cards of 26 Nov 2026): smoke in the colour of what burns, sparks,
    /// drips and coughs for faults; exhaust, dust, mud, spray, ruts, rotor downwash and touchdowns for moving vehicles. Full to start (the
    /// owner's pick); Light thins only what moving vehicles throw up; Off draws none. Looks only, never saved. Live.</summary>
    public FxLevel vehicleEffects = FxLevel.Full;
    /// <summary>The headlights and work lamps of the player's vehicles switch themselves on and off (Framework 0.171.0; owner, 19 Nov 2026:
    /// "a setting that's on by default"): headlights while the vehicle is driven at night, work lamps while it stands at night with people
    /// near. Each vehicle's button then says whether its lights may switch themselves on at all. Off, the buttons switch them by hand. Live.</summary>
    public bool autoLights = true;
    /// <summary>Rain, falling snow and ice take grip from the driven wheels, which tells on hills, in mud and when towing (Framework 0.113.0,
    /// cross-links G5; owner, 13 Nov 2026: on, with this setting). Live.</summary>
    public bool weatherGrip = true;
    /// <summary>Thin air at height takes engine power, rotor lift and cooling (Framework 0.132.0; owner, 18 Nov 2026: altitude, built with the
    /// turbine slice). Off, every tile is at the sea. Live.</summary>
    public bool thinAir = true;
    /// <summary>An aircraft's fuel follows its engines: flying between tiles, and hovering, climbing and idling on a map (Framework 0.132.0;
    /// owner, 18 Nov 2026: "world flight and on-map phases"). Off, aircraft burn their authors' flat rates. Live.</summary>
    public bool aircraftFuel = true;
    /// <summary>A damaged turbine engine gives part of its output, not all or nothing (Framework 0.247.0, per-engine realism; the owner's card of
    /// 23 Nov 2026). Risk moderate, the agent's grade (a shot-up aircraft is weaker before an engine stops, and may not hover heavy): on. Live.</summary>
    public bool damagedEnginesWeaker = true;
    /// <summary>A twin jet with one engine out or weaker than the other dodges less, its thrust pulling it sideways (Framework 0.247.0, per-engine
    /// realism step 2). Risk moderate, the agent's grade (more hits on a damaged jet, in sight): on. Live.</summary>
    public bool lopsidedThrust = true;
    /// <summary>Each aircraft engine's own fuel and oil can stop it: a dead fuel pump or fuel frozen past its freezing point starves an
    /// engine, and one run without oil pressure seizes in a few hours; with every engine out on the world map, or no fuel left (Framework
    /// 0.979.0), the aircraft glides to the best place in reach, or crashes where there is none (Framework 0.360.0; the vehicle standard, batch 3;
    /// the owner's card of 27 Nov 2026: "real, with a setting", on). Risk high, the agent's grade (an engine, and a single-engine aircraft, can be lost in the air). Off, the readings are
    /// kept and shown but no engine stops or is harmed by them. Live.</summary>
    public bool aircraftEngineFaults = true;
    /// <summary>An aircraft engine that stopped in the air for want of fuel has to be relit once fuel reaches it, below 6,000 m for a jet, one engine after another (Framework
    /// 0.989.0; AM7 in docs/development/airmanship.md). Risk moderate, the owner's word of 14 Dec 2026 (card am-relight-risk: "the relight rules get their own setting, on").
    /// Off, or with <see cref="aircraftEngineFaults"/> off, it runs again as soon as fuel reaches it, as before. Live.</summary>
    public bool enginesNeedRelight = true;
    /// <summary>An aircraft's turbine engines light one after another before it may take off, about 6 game minutes each (Framework 0.252.0,
    /// per-engine realism round two, step 9). Risk low, the agent's grade (a few seconds' wait): on. Live.</summary>
    public bool enginesStartInTurn = true;
    /// <summary>A turbine's compressor fouls as it runs, faster on rough ground, costing it a little output and fuel until a water wash clears
    /// it (Framework 0.300.0; the owner's cards of 26 Nov 2026). Risk low, the agent's grade (at most 5% less output, a wash asked for at
    /// half): on. Off, nothing fouls and fouling already gained costs nothing. Live.</summary>
    public bool compressorFouling = true;
    /// <summary>Fuel filters clog with the fuel burned, faster with dirty fuel, and a clogged one gives the engine three quarters of its power
    /// until the engine service changes it (Framework 0.365.0; docs/development/vehicle-fuel-filter.md). Risk low, the agent's grade (a slow loss
    /// with a lamp first): on. Off, nothing clogs and a clogged filter costs nothing. Live.</summary>
    public bool fuelFilters = true;
    /// <summary>A blocked fuel filter starves the engine, which stops and will not start until the filter is changed (the owner's answer of
    /// 28 Nov 2026: "Weaken it only, by default, with a setting for players to enable it to starve the engine"). Risk high: it strands a
    /// vehicle, and an aircraft's engines stop in the air, so off until the player turns it on. Live.</summary>
    public bool fuelFilterStarves;
    /// <summary>Turbine aircraft have an intake separator switch, automatic by default, and a fitted inlet barrier clogs on rough ground until the
    /// compressor wash cleans it (Framework 0.365.0; docs/development/vehicle-inlet-separator.md). Risk low, the agent's grade (a few percent
    /// of power, chosen by the player or judged by the ground): on. Off, no switch is offered and nothing changes from before. Live.</summary>
    public bool intakeSeparators = true;
    /// <summary>Each leg between tiles is flown at a height of its own: over the highest ground, under the ceiling the engines reach and the
    /// oxygen line, with fuel and speed following it (Framework 0.141.0; owner, 18 Nov 2026: build it). Off, every leg is flown as its author
    /// made it, with avionics A14's fixed figures for a jet whose oxygen is out. Live.</summary>
    public bool cruiseHeight = true;
    /// <summary>Every aircraft flies between world tiles at its real cruise speed, its world fuel burn scaled so its range stays the
    /// author's (Framework 0.559.0; the owner, 9 Dec 2026: on by default, every aircraft). Live: <see cref="WorldSpeeds.Apply"/>.</summary>
    public bool realWorldSpeeds = true;
    /// <summary>Ammunition in a burning vehicle's cargo can cook off (Framework 0.113.0, cross-links G13; owner, 13 Nov 2026: on by default,
    /// and only ever where Combat Extended's ammunition system is on). Live.</summary>
    public bool ammoCookOff = true;
    /// <summary>Other factions' vehicles wear in a fire as the player's do (Framework 0.221.0, vehicle-fire.md FR6; owner, 22 Nov 2026).
    /// Risk moderate, the agent's grade: on. Live.</summary>
    public bool fireWearOthers = true;
    /// <summary>A ground fire under a vehicle that cannot catch fire wears its soft parts (Framework 0.221.0, FR5; owner, 22 Nov 2026: "soft
    /// parts only"). Risk moderate, the agent's grade: on. Live.</summary>
    public bool fireWearUnderFireproof = true;
    /// <summary>The player's crews get out of a burning vehicle by themselves once it stops (Framework 0.245.0, vehicle-fire.md FR8; the owner's
    /// card of 23 Nov 2026). Risk low, the agent's grade (it saves people; a crew may leave a gun it was firing): on. Live.</summary>
    public bool playerCrewsBailOut = true;
    /// <summary>A wheeled vehicle's tyres smoulder after a fire in its running gear is out, and may light again (Framework 0.245.0, FR11). Risk
    /// moderate, the agent's grade (the vehicle burns again, in sight): on. Live.</summary>
    public bool tyresRelight = true;
    /// <summary>A burning tyre may burst, a small blast hurting people near (Framework 0.245.0, FR11). Risk high, the agent's grade (people
    /// near): off. Live.</summary>
    public bool tyreBursts;
    /// <summary>Spall inside vehicles (Framework 0.207.0; docs/development/vehicle-spall.md): a round that beats an outer plate of the rifle
    /// class or heavier throws debris into the compartment behind it, wounding the crew and holing inner parts there. Combat Extended only.
    /// The owner graded its risk moderate (21 Nov 2026), so it starts on. Live.</summary>
    public bool spallInsideVehicles = true;
    /// <summary>Vehicles' glass cracks and breaks, and a cab with its glass gone is open (Framework 0.238.0; owner, 22 Nov 2026).</summary>
    public bool vehicleGlass = true;
    /// <summary>A vehicle aboard a gravship that nobody chained down slides when she burns hard, is rammed or crash-lands, and hits what stands in its way with its full
    /// weight (Framework 0.993.0; SA6, SA16 in docs/development/secured-aboard.md). Risk high, and on from the start all the same: the owner's card sa-slide-people of
    /// 29 Dec 2026, "because the alert and the chains give fair warning. An exception to your rule, made knowingly". Off: it stays where it is parked. Live.</summary>
    public bool looseVehiclesSlide = true;
    /// <summary>Breaking glass cuts the people behind it (Framework 0.238.0, VG5; owner, 22 Nov 2026: behind its own setting).</summary>
    public bool glassSplinters = true;
    /// <summary>The same on vehicles from other mods (owner, 21 Nov 2026: every vehicle, behind its own setting). Live.</summary>
    public bool spallOnOtherVehicles = true;
    /// <summary>A heavy hit the plate stops (a near miss of its armour, or a large blast) still knocks a little spall off the inside (owner,
    /// 21 Nov 2026, after Rheinmetall's brochure). Live.</summary>
    public bool shockSpall = true;
    /// <summary>Raiders of an industrial or better faction may arrive in one of our aircraft, which puts them down and leaves (Framework 0.157.0;
    /// owner, 19 Nov 2026: on, with a setting). Off, raids never arrive that way. Live: read as each raid picks how it arrives.</summary>
    public bool raidersArriveByAir = true;
    /// <summary>Vehicle Framework's own helicopters given our flight in XML (the Cherokee, the Louie, the Mosquito) fly over the map on it
    /// (Framework 0.160.0; owner, 18 Nov 2026: a setting, off by default). Off, they fly as their authors made them. Live, for a helicopter
    /// on the ground; one in the air finishes its flight first.</summary>
    public bool stockHelicoptersFly;
    /// <summary>An aircraft whose author closed every tile to it (the C-17, Vanilla Vehicles Expanded's Warbird and Smuggler) may still attack a
    /// town and land on open ground from the world map (Framework 0.582.0; the owner's card of 10 Dec 2026, "Add the choices"). Its risk is low
    /// (choices only the player orders), so on by default. Off, those aircraft keep their authors' rule. Live.</summary>
    public bool aircraftLandAnywhere = true;
    /// <summary>Whose cargo hook the Chinook, Caracal and Griffon (Transport Helicopters, by potemkinvillager; the Griffon since Framework
    /// 0.491.1, the owner's card of 6 Dec 2026) carry: ours, which lifts a vehicle; their
    /// author's, which carries cargo nets; or both (Framework 0.398.0; the owner's answer of 1 Dec 2026: a setting, ours only by default). Read
    /// by D'thorga Vehicles' XML patches, so it takes effect at the next start.</summary>
    public OursOrTheirs transportHeliHook = OursOrTheirs.Ours;
    /// <summary>Whose searchlight the Chinook, Caracal and Griffon carry: our searchlight fitting's turret, their author's own, or both (Framework
    /// 0.398.0; the owner's answer of 1 Dec 2026: as the hook, ours only by default). Takes effect at the next start.</summary>
    public OursOrTheirs transportHeliSearchlight = OursOrTheirs.Ours;
    /// <summary>Parachute airdrops can hurt people and damage what lands (Framework 0.288.0; docs/development/airdrop.md; the owner's card of
    /// 25 Nov 2026: the real figures, on). Off, everything lands unharmed; the wind still carries it. Live.</summary>
    public bool airdropLandingRisk = true;
    /// <summary>A vehicle may be dropped with its crew inside, as the Soviet Kentavr and Reaktavr drops did (Framework 0.288.0; the owner's
    /// card of 25 Nov 2026: high risk, so off). Off, a vehicle's crew rides down in the aircraft's seats or jumps. Live.</summary>
    public bool airdropCrewInside;
    /// <summary>The packer's skill (the parachute's quality) decides whether a canopy fails (Framework 0.293.0; the owner's card of 25 Nov 2026:
    /// "gated by a setting, disabled by default"). Off, canopies never fail. Live.</summary>
    public bool airdropPackerSkill;
    /// <summary>An aeroplane that can may pull a vehicle out low over a strip on its platform (LAPES, Framework 0.323.0; the owner's card of
    /// 26 Nov 2026: on by default, against the rule that high-risk behaviours start off). Off, the order is not offered. Live.</summary>
    public bool airdropLapes = true;
    /// <summary>Other authors' aircraft given our airdrop in XML (the C-17) drop on it, replacing their own (Framework 0.288.0; the owner's card
    /// of 25 Nov 2026: off by default). Their faults while on ours are D'thorga's. Live, for the next flight.</summary>
    public bool stockAircraftAirdrop;
    /// <summary>The C-130's and C-295's own map airdrops scatter with our wind, and landings can hurt people and land vehicles hard, by our airdrop
    /// rules (Framework 0.857.0; the owner's answer of 22 Dec 2026: off by default). It hooks their author's private code by name
    /// (<see cref="AuthorDrops"/>). Live.</summary>
    public bool authorDropsOurRules;
    /// <summary>A resting caravan's cooks turn its raw food into simple meals at a field kitchen it carries, once a night (Framework 0.121.0;
    /// vehicle-field-kitchen.md; owner, 13 Nov 2026: a setting, on by default). Live.</summary>
    public bool caravanCooking = true;
    /// <summary>A trailer's waste tank has a dump valve onto the ground (Framework 0.283.0; the owner's card of 25 Nov 2026). Its risk is low
    /// (ordered, seen, stopped at will: fouled ground and colonists who walk through it), so on by default (the shared risk rule). Live.</summary>
    public bool trailerWasteDump = true;
    /// <summary>A jump-start needs a crafted jump-start kit, in stock or aboard (owner, 8 Nov 2026: default on). Live.</summary>
    public bool jumpStartNeedsKit = true;
    /// <summary>Every vehicle is assumed to carry a booster pack, so a jump-start needs no other vehicle (owner, 8 Nov 2026: off). Live.</summary>
    public bool assumeBoosterPack;
    /// <summary>People aboard a closed cab are glad of it or unhappy in it, by their own comfort range (agent default, owner to revise:
    /// on). Live.</summary>
    public bool cabMoods = true;
    /// <summary>Every closed cab has automatic climate control, not only the vehicles built with it (owner, 8 Nov 2026: a blanket
    /// option; agent default: off). Live.</summary>
    public bool climateControlAll;
    /// <summary>Keep Vehicle Framework's own Health tab instead of ours (agent default: ours). Needs a restart: tabs are set while Defs load.</summary>
    public bool keepVehicleFrameworkHealthTab;
    /// <summary>The fleet board's button on the bottom bar. Takes effect at once.</summary>
    public bool fleetBoardButton = true;
    /// <summary>Days of warning before a vehicle left parked in the wild is lost; 0 is no warning.</summary>
    public int parkedWarningDays = 3;
    /// <summary>Bay trips (Framework 0.201.0; docs/development/vehicle-bay-trips.md; owner, 20 Nov 2026): a vehicle with work that sends it is
    /// driven to a dyno bay, repaired and driven home without being told. Risk moderate (agent's grade), so on. Live.</summary>
    public bool bayTrips = true;
    /// <summary>What sends a vehicle to a dyno bay (owner, 20 Nov 2026: a setting for each level, starting at broken or bay-only). Live.</summary>
    public Phobos.Framework.Rules.BayTripTrigger bayTripTrigger = Phobos.Framework.Rules.BayTripTrigger.Broken;
    /// <summary>A vehicle that cannot drive is towed to the bay by one with a recovery winch (bay trips, batch 3; risk low, agent's grade: the
    /// tow vehicle's brakes and clutch wear as on any tow, and it never takes one heavier than the tow ratio). Live.</summary>
    public bool bayTripTowing = true;
    /// <summary>With nothing to tow it, colonists push a light vehicle to the bay by hand (bay trips, batch 4; risk low, agent's grade). Live.</summary>
    public bool bayTripPushing = true;
    /// <summary>An electric vehicle's battery that overheats far enough catches fire and bursts (agent default, as boiler explosions:
    /// off, with a warning). Live.</summary>
    public bool batteryFires;
    /// <summary>D'thorga Vehicles turns Vanilla Vehicles Expanded's Lightning into an electric van, to try the electric systems (owner,
    /// 8 Nov 2026: a test vehicle; agent default: off). Needs a restart: it changes the vehicle's design while the game loads.</summary>
    public bool electricLightning;
    /// <summary>A journey away from any map where something went wrong (a new fault, a halt, someone hurt) is also a letter (Framework
    /// 0.181.0, EM25; agent default, agreed by the owner on 20 Nov 2026: on). Every journey goes in the logbook either way. Live.</summary>
    public bool tripLetters = true;
    /// <summary>A running engine fills the closed room it stands in with carbon monoxide (Framework 0.187.0, EM20; owner, 20 Nov 2026: off by
    /// default). Harms only with D'thorga Medical, which turns breathing it into poisoning. Live.</summary>
    public bool exhaustIndoors;
    /// <summary>A destroyed vehicle leaves its hull, which is taken apart for salvaged parts (Framework 0.187.0, EM2 and EM3; owner, 20 Nov
    /// 2026: both kinds of loss stay; agent default: on). Live.</summary>
    public bool hullsStay = true;
    /// <summary>A convoy whose last colonist dies leaves its vehicles at a place on the world map, to come back for (Framework 0.187.0, EM2;
    /// owner, 20 Nov 2026; agent default: on). Live.</summary>
    public bool lostConvoysStay = true;
    /// <summary>Depots weather: frost or a wet climate wears their vehicles and leaks their loose fuel cans, a little a day (Framework
    /// 0.200.0, DP8; owner, 20 Nov 2026: a pressure with a cause; low risk, so on by the owner's rule on settings by risk). Live.</summary>
    public bool depotWeather = true;
    /// <summary>Fuel kept in a depot past three months starts to go stale (Framework 0.200.0, DP9; moderate risk: on). Live.</summary>
    public bool depotFuelAgeing = true;
    /// <summary>A hostile settlement within six tiles finds a depot after days set by its distance and strips it (Framework 0.200.0, DP7,
    /// with DP10's wars; high risk: off by the owner's rule). Live.</summary>
    public bool depotHostileNeighbours;
    /// <summary>How often settlements offer contracts for the player's vehicles, as a share of the game's own trade requests (Framework
    /// 0.308.0; owner's card of 26 Nov 2026: a slider, "how often or least often they desire"); 0 offers none. Live.</summary>
    public float contractFrequency = 1f;
    /// <summary>A contract's place on the world map (the stranded vehicle, the casualty) may hold enemies or animals, as the game's own rescue
    /// quests do, where violent quests are allowed (Framework 0.311.0; owner's card of 26 Nov 2026: its own setting; high risk, so off). Live.</summary>
    public bool contractSiteDanger;
    /// <summary>The slider's far end: three times as often as the game's trade requests (agent's figure).</summary>
    public const float ContractFrequencyMost = 3f;
    /// <summary>A moving convoy of the player's vehicles may choose to drive through or turn back from an ambush, on one named roll (Framework
    /// 0.322.0, EM44; the owner's card of 26 Nov 2026: its own setting; agent default: on, as the game's fight stays the first choice). Live.</summary>
    public bool ambushChoices = true;
    /// <summary>A vehicle dragging a trailer on wrecked running gear crawls, and the gear wears further (Framework 0.322.0, EM42; the
    /// owner's card of 26 Nov 2026: its own setting, on). Live.</summary>
    public bool trailerFaults = true;
    /// <summary>A test hole on the world map can break into insect tunnels, by the game's deep drill rule (Framework 0.322.0, EM35; the
    /// owner's card of 26 Nov 2026: high risk, so off; with it off a test hole yields a little less). Live.</summary>
    public bool testHoleInsects;
    /// <summary>Heavy vehicles bog on soft, wet ground on the world map (Framework 0.324.0, EM43; moderate risk by the agent's grade, so on,
    /// as the record of 26 Nov 2026 has it). Live.</summary>
    public bool bogging = true;
    /// <summary>Taking casualties aboard also collects downed enemies the game would let you capture, as prisoners (Framework 0.335.0,
    /// EM21(d); the owner's card of 27 Nov 2026, "Order it, and collect them too"). Each capture costs goodwill as the game's own does, so
    /// it has its own setting: moderate risk by the agent's grade, so on. Live.</summary>
    public bool litterCollectsEnemies = true;
    /// <summary>Whether a crewless supply run needs radio reach home the whole way or only to set off and at its stops (Framework 0.329.0;
    /// the owner's card of 26 Nov 2026: "a setting ... to their preferred playing style"; agent default: the whole way). Live.</summary>
    public SupplyRunRadio supplyRunRadio = SupplyRunRadio.AllTheWay;
    /// <summary>What a crewless supply run does when it drives out of reach (Framework 0.329.0; the owner's card: a setting; agent default:
    /// it holds, as remote-controlled vehicles do by default). Live.</summary>
    public SupplyRunLostLink supplyRunLostLink = SupplyRunLostLink.Hold;
    /// <summary>A round flown with nobody aboard needs its radios to reach home to keep flying its leg (UA4, Framework 0.545.0; the owner's
    /// cards of 8 Dec 2026). Graded moderate by the agent, so on. Live.</summary>
    public bool crewlessFlightLink = true;
    /// <summary>How long a crewless aircraft that lost its link circles before it gives up and flies home, in game hours (the owner's card: one
    /// hour by default, set per mission; a setting until the mission planner).</summary>
    public float crewlessLoiterHours = 1f;
    /// <summary>The loiters offered, as preset buttons (authored).</summary>
    public static readonly float[] CrewlessLoiterChoices = { 0.5f, 1f, 2f, 4f };
    /// <summary>How far the vehicle systems' messages nobody asked for are quietened (Framework 0.186.0, VehicleMessageLevel; owner's
    /// choice of 20 Nov 2026: a setting; agent default: every message, as before). Live.</summary>
    public MessageLevel messageLevel = MessageLevel.All;

    /// <summary>Where another author's vehicle has its own version of something of ours: which the player keeps (Framework 0.398.0).</summary>
    public enum OursOrTheirs
    {
        Ours,
        Theirs,
        Both,
    }

    public enum HoverLimit
    {
        RefusePadUseRunway,
        AllowWithDamage,
        WarnOnly,
    }

    /// <summary>Whether the player's setting of this name is on; an unknown name reads off (and is a config error at load:
    /// <see cref="UnknownFlag"/>). The names XML may give When_Setting, Input_Setting and every other setting field.</summary>
    public bool FlagOn(string name) => Flag(name) == true;

    /// <summary>Whether a setting of this name exists for XML to name (the owner's card of 28 Nov 2026, "Load checks").</summary>
    public static bool IsFlag(string? name) => name != null && VehicleSystemsMod.Settings.Flag(name) != null;

    /// <summary>A config error for a setting field naming no setting, or null (read by NestedConfigChecks through each holder).</summary>
    public static string? UnknownFlag(string? name, string holder) => name == null || IsFlag(name) ? null
        : holder + " names the setting \"" + name + "\", which is no setting of the vehicle systems, so it always reads off";

    /// <summary>
    /// Settings that are gone, with the answer each now gives for good, so another mod's XML that names one still loads and reads what the
    /// game does (docs/modding/stability.md). The first went in Framework 0.977.0: leaking fuel always feeds a fire.
    /// </summary>
    static readonly Dictionary<string, bool> RetiredFlags = new() { ["fuelFeedsFire"] = true };

    /// <summary>The one list of settings XML may name: the setting's value, or null for an unknown name.</summary>
    bool? Flag(string name) => name switch
    {
        // The owner's card of 28 Nov 2026: two settings the guide named that XML could not, the figures-only switch and compressor fouling.
        "showOnly" => showOnly,
        "compressorFouling" => compressorFouling,
        "fuelGelling" => fuelGelling,
        "fuelFilters" => fuelFilters,
        "fuelFilterStarves" => fuelFilters && fuelFilterStarves,
        "intakeSeparators" => intakeSeparators,
        "tankExplosions" => tankExplosions,
        "tankCompartmentsNeedUpgrades" => tankCompartmentsNeedUpgrades,
        "boilerExplosions" => boilerExplosions,
        "realisticFeedWater" => realisticFeedWater,
        "nightHeater" => nightHeater,
        "blindFlightWarnOnly" => blindFlightWarnOnly,
        "altitudeHypoxia" => altitudeHypoxia,
        "flaresStartFires" => flaresStartFires,
        "clusterDuds" => clusterDuds,
        "largeBombs" => largeBombs,
        "aircraftShotDown" => aircraftShotDown,
        "heightIsArmour" => heightIsArmour,
        "airDefenceSeesAircraft" => airDefenceSeesAircraft,
        "roughLandings" => roughLandings,
        "avionicsAim" => avionicsAim,
        "trappedUnderIce" => trappedUnderIce,
        "hullsFlood" => hullsFlood,
        "vehicleCabins" => vehicleCabins,
        "driveThroughNight" => driveThroughNight,
        "hotboxing" => hotboxing,
        "parkedVehicleUse" => parkedVehicleUse,
        "visitorsFlattenBattery" => visitorsFlattenBattery,
        "houseBatteryFreezes" => houseBatteryFreezes,
        "houseBatteryWear" => houseBatteryWear,
        "lowOilCallsService" => lowOilCallsService,
        "turboFailureDamagesEngine" => turboFailureDamagesEngine,
        "accessoriesLoadEngine" => accessoriesLoadEngine,
        "brakeFade" => brakeFade,
        "roughGroundWear" => roughGroundWear,
        "weatherGrip" => weatherGrip,
        "thinAir" => thinAir,
        "aircraftFuel" => aircraftFuel,
        "damagedEnginesWeaker" => damagedEnginesWeaker,
        "lopsidedThrust" => lopsidedThrust,
        "aircraftEngineFaults" => aircraftEngineFaults,
        "enginesNeedRelight" => aircraftEngineFaults && enginesNeedRelight,
        "enginesStartInTurn" => enginesStartInTurn,
        "cruiseHeight" => cruiseHeight,
        "ammoCookOff" => ammoCookOff,
        "fireWearOthers" => fireWearOthers,
        "fireWearUnderFireproof" => fireWearUnderFireproof,
        "playerCrewsBailOut" => playerCrewsBailOut,
        "tyresRelight" => tyresRelight,
        "tyreBursts" => tyreBursts,
        "spallInsideVehicles" => spallInsideVehicles,
        "vehicleGlass" => vehicleGlass,
        "looseVehiclesSlide" => looseVehiclesSlide,
        "glassSplinters" => glassSplinters,
        "spallOnOtherVehicles" => spallOnOtherVehicles,
        "shockSpall" => shockSpall,
        "raidersArriveByAir" => raidersArriveByAir,
        "stockHelicoptersFly" => stockHelicoptersFly,
        "aircraftLandAnywhere" => aircraftLandAnywhere,
        "airdropLandingRisk" => airdropLandingRisk,
        "airdropCrewInside" => airdropCrewInside,
        "airdropPackerSkill" => airdropPackerSkill,
        "airdropLapes" => airdropLapes,
        "stockAircraftAirdrop" => stockAircraftAirdrop,
        "authorDropsOurRules" => authorDropsOurRules,
        "caravanCooking" => caravanCooking,
        "trailerWasteDump" => trailerWasteDump,
        "jumpStartNeedsKit" => jumpStartNeedsKit,
        "assumeBoosterPack" => assumeBoosterPack,
        "cabMoods" => cabMoods,
        "climateControlAll" => climateControlAll,
        "keepVehicleFrameworkHealthTab" => keepVehicleFrameworkHealthTab,
        "batteryFires" => batteryFires,
        "exhaustIndoors" => exhaustIndoors,
        "hullsStay" => hullsStay,
        "lostConvoysStay" => lostConvoysStay,
        "electricLightning" => electricLightning,
        _ => RetiredFlags.TryGetValue(name, out bool always) ? always : null,
    };

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref scope, "PhobosVehicleSystems_Scope", Scope.AllVehicles);
        Scribe_Collections.Look(ref disabledPackages, "PhobosVehicleSystems_DisabledPackages", LookMode.Value);
        Scribe_Collections.Look(ref disabledKinds, "PhobosVehicleSystems_DisabledKinds", LookMode.Value);
        Scribe_Collections.Look(ref disabledSystems, "PhobosVehicleSystems_DisabledSystems", LookMode.Value);
        Scribe_Values.Look(ref showOnly, "PhobosVehicleSystems_ShowOnly", false);
        Scribe_Values.Look(ref fuelGelling, "PhobosVehicleSystems_FuelGelling", false);
        Scribe_Values.Look(ref tankExplosions, "PhobosVehicleSystems_TankExplosions", true);
        Scribe_Values.Look(ref tankCompartmentsNeedUpgrades, "PhobosVehicleSystems_TankCompartmentsNeedUpgrades", true);
        Scribe_Values.Look(ref destroyedPartsNeedSupplies, "PhobosVehicleSystems_DestroyedPartsNeedSupplies", true);
        Scribe_Values.Look(ref wholePartShare, "PhobosVehicleSystems_WholePartShare", 1f);
        Scribe_Values.Look(ref otherPartShare, "PhobosVehicleSystems_OtherPartShare", 0.5f);
        Scribe_Values.Look(ref fieldFixes, "PhobosVehicleSystems_FieldFixes", true);
        Scribe_Values.Look(ref tuningNeedsRig, "PhobosVehicleSystems_TuningNeedsRig", true);
        Scribe_Values.Look(ref noRigLength, "PhobosVehicleSystems_NoRigLength", 20);
        Scribe_Values.Look(ref fitTimeFactor, "PhobosVehicleSystems_FitTimeFactor", 1f);
        Scribe_Values.Look(ref fitMaterialFactor, "PhobosVehicleSystems_FitMaterialFactor", 1f);
        Scribe_Values.Look(ref workersPerJobAdjust, "PhobosVehicleSystems_WorkersPerJobAdjust", 0);
        Scribe_Values.Look(ref fitCostScalesWithWeight, "PhobosVehicleSystems_FitCostScalesWithWeight", true);
        Scribe_Values.Look(ref slingHeatDerating, "PhobosVehicleSystems_SlingHeatDerating", true);
        Scribe_Values.Look(ref slingGroundCrew, "PhobosVehicleSystems_SlingGroundCrew", true);
        Scribe_Values.Look(ref slingWeather, "PhobosVehicleSystems_SlingWeather", true);
        Scribe_Values.Look(ref slingSlowFlight, "PhobosVehicleSystems_SlingSlowFlight", true);
        Scribe_Values.Look(ref slingRelease, "PhobosVehicleSystems_SlingRelease", true);
        Scribe_Values.Look(ref hitchOthersPlainRule, "PhobosVehicleSystems_HitchOthersPlainRule", false);
        Scribe_Values.Look(ref hitchWiderWay, "PhobosVehicleSystems_HitchWiderWay", true);
        Scribe_Values.Look(ref remoteControl, "PhobosVehicleSystems_RemoteControl", true);
        Scribe_Values.Look(ref remoteKeepToCover, "PhobosVehicleSystems_RemoteKeepToCover", true);
        Scribe_Values.Look(ref remoteGunsFireAlone, "PhobosVehicleSystems_RemoteGunsFireAlone", false);
        Scribe_Values.Look(ref routeControl, "PhobosVehicleSystems_RouteControl", true);
        Scribe_Values.Look(ref mechControl, "PhobosVehicleSystems_MechControl", true);
        Scribe_Values.Look(ref enemyFitSets, "PhobosVehicleSystems_EnemyFitSets", true);
        Scribe_Values.Look(ref displayMode, "PhobosVehicleSystems_DisplayMode", DisplayMode.Plain);
        Scribe_Values.Look(ref schematicFlowMarks, "PhobosVehicleSystems_SchematicFlowMarks", false);
        Scribe_Values.Look(ref drivetrainMode, "PhobosVehicleSystems_DrivetrainMode", DrivetrainMode.Full);
        Scribe_Values.Look(ref loadDependentFuel, "PhobosVehicleSystems_LoadDependentFuel", true);
        Scribe_Values.Look(ref hoverLimit, "PhobosVehicleSystems_HoverLimit", HoverLimit.RefusePadUseRunway);
        Scribe_Values.Look(ref boilerExplosions, "PhobosVehicleSystems_BoilerExplosions", false);
        Scribe_Values.Look(ref realisticFeedWater, "PhobosVehicleSystems_RealisticFeedWater", false);
        Scribe_Values.Look(ref nightHeater, "PhobosVehicleSystems_NightHeater", false);
        Scribe_Values.Look(ref blindFlightWarnOnly, "PhobosVehicleSystems_BlindFlightWarnOnly", false);
        Scribe_Values.Look(ref altitudeHypoxia, "PhobosVehicleSystems_AltitudeHypoxia", false);
        Scribe_Values.Look(ref flaresStartFires, "PhobosVehicleSystems_FlaresStartFires", false);
        Scribe_Values.Look(ref clusterDuds, "PhobosVehicleSystems_ClusterDuds", false);
        Scribe_Values.Look(ref largeBombs, "PhobosVehicleSystems_LargeBombs", true);
        Scribe_Values.Look(ref aircraftShotDown, "PhobosVehicleSystems_AircraftShotDown", true);
        Scribe_Values.Look(ref heightIsArmour, "PhobosVehicleSystems_HeightIsArmour", true);
        Scribe_Values.Look(ref roughLandings, "PhobosVehicleSystems_RoughLandings", true);
        Scribe_Values.Look(ref avionicsAim, "PhobosVehicleSystems_AvionicsAim", true);
        Scribe_Values.Look(ref vehicleCabins, "PhobosVehicleSystems_VehicleCabins", true);
        Scribe_Values.Look(ref trappedUnderIce, "PhobosVehicleSystems_TrappedUnderIce", true);
        Scribe_Values.Look(ref hullsFlood, "PhobosVehicleSystems_HullsFlood", true);
        Scribe_Values.Look(ref driveThroughNight, "PhobosVehicleSystems_DriveThroughNight", false);
        Scribe_Values.Look(ref hotboxing, "PhobosVehicleSystems_Hotboxing", true);
        Scribe_Values.Look(ref parkedVehicleUse, "PhobosVehicleSystems_ParkedVehicleUse", true);
        Scribe_Values.Look(ref visitorsFlattenBattery, "PhobosVehicleSystems_VisitorsFlattenBattery", false);
        Scribe_Values.Look(ref houseBatteryFreezes, "PhobosVehicleSystems_HouseBatteryFreezes", true);
        Scribe_Values.Look(ref houseBatteryWear, "PhobosVehicleSystems_HouseBatteryWear", true);
        Scribe_Values.Look(ref airDefenceSeesAircraft, "PhobosVehicleSystems_AirDefenceSeesAircraft", true);
        Scribe_Values.Look(ref lowOilCallsService, "PhobosVehicleSystems_LowOilCallsService", true);
        Scribe_Values.Look(ref turboFailureDamagesEngine, "PhobosVehicleSystems_TurboFailureDamagesEngine", true);
        Scribe_Values.Look(ref accessoriesLoadEngine, "PhobosVehicleSystems_AccessoriesLoadEngine", true);
        Scribe_Values.Look(ref brakeFade, "PhobosVehicleSystems_BrakeFade", true);
        Scribe_Values.Look(ref roughGroundWear, "PhobosVehicleSystems_RoughGroundWear", true);
        Scribe_Values.Look(ref errandsPassTraps, "PhobosVehicleSystems_ErrandsPassTraps", true);
        Scribe_Values.Look(ref headlightBeams, "PhobosVehicleSystems_HeadlightBeams", true);
        Scribe_Values.Look(ref vehicleEffects, "PhobosVehicleSystems_VehicleEffects", FxLevel.Full);
        Scribe_Values.Look(ref autoLights, "PhobosVehicleSystems_AutoLights", true);
        Scribe_Values.Look(ref weatherGrip, "PhobosVehicleSystems_WeatherGrip", true);
        Scribe_Values.Look(ref thinAir, "PhobosVehicleSystems_ThinAir", true);
        Scribe_Values.Look(ref aircraftFuel, "PhobosVehicleSystems_AircraftFuel", true);
        Scribe_Values.Look(ref damagedEnginesWeaker, "PhobosVehicleSystems_DamagedEnginesWeaker", true);
        Scribe_Values.Look(ref lopsidedThrust, "PhobosVehicleSystems_LopsidedThrust", true);
        Scribe_Values.Look(ref aircraftEngineFaults, "PhobosVehicleSystems_AircraftEngineFaults", true);
        Scribe_Values.Look(ref enginesNeedRelight, "PhobosVehicleSystems_EnginesNeedRelight", true);
        Scribe_Values.Look(ref enginesStartInTurn, "PhobosVehicleSystems_EnginesStartInTurn", true);
        Scribe_Values.Look(ref compressorFouling, "PhobosVehicleSystems_CompressorFouling", true);
        Scribe_Values.Look(ref fuelFilters, "PhobosVehicleSystems_FuelFilters", true);
        Scribe_Values.Look(ref fuelFilterStarves, "PhobosVehicleSystems_FuelFilterStarves", false);
        Scribe_Values.Look(ref intakeSeparators, "PhobosVehicleSystems_IntakeSeparators", true);
        Scribe_Values.Look(ref cruiseHeight, "PhobosVehicleSystems_CruiseHeight", true);
        Scribe_Values.Look(ref realWorldSpeeds, "PhobosVehicleSystems_RealWorldSpeeds", true);
        Scribe_Values.Look(ref ammoCookOff, "PhobosVehicleSystems_AmmoCookOff", true);
        Scribe_Values.Look(ref fireWearOthers, "PhobosVehicleSystems_FireWearOthers", true);
        Scribe_Values.Look(ref fireWearUnderFireproof, "PhobosVehicleSystems_FireWearUnderFireproof", true);
        Scribe_Values.Look(ref playerCrewsBailOut, "PhobosVehicleSystems_PlayerCrewsBailOut", true);
        Scribe_Values.Look(ref tyresRelight, "PhobosVehicleSystems_TyresRelight", true);
        Scribe_Values.Look(ref tyreBursts, "PhobosVehicleSystems_TyreBursts", false);
        Scribe_Values.Look(ref spallInsideVehicles, "PhobosVehicleSystems_SpallInsideVehicles", true);
        Scribe_Values.Look(ref vehicleGlass, "PhobosVehicleSystems_VehicleGlass", true);
        Scribe_Values.Look(ref looseVehiclesSlide, "PhobosVehicleSystems_LooseVehiclesSlide", true);
        Scribe_Values.Look(ref glassSplinters, "PhobosVehicleSystems_GlassSplinters", true);
        Scribe_Values.Look(ref spallOnOtherVehicles, "PhobosVehicleSystems_SpallOnOtherVehicles", true);
        Scribe_Values.Look(ref shockSpall, "PhobosVehicleSystems_ShockSpall", true);
        Scribe_Values.Look(ref raidersArriveByAir, "PhobosVehicleSystems_RaidersArriveByAir", true);
        Scribe_Values.Look(ref stockHelicoptersFly, "PhobosVehicleSystems_StockHelicoptersFly", false);
        Scribe_Values.Look(ref aircraftLandAnywhere, "PhobosVehicleSystems_AircraftLandAnywhere", true);
        Scribe_Values.Look(ref transportHeliHook, "PhobosVehicleSystems_TransportHeliHook", OursOrTheirs.Ours);
        Scribe_Values.Look(ref transportHeliSearchlight, "PhobosVehicleSystems_TransportHeliSearchlight", OursOrTheirs.Ours);
        Scribe_Values.Look(ref airdropLandingRisk, "PhobosVehicleSystems_AirdropLandingRisk", true);
        Scribe_Values.Look(ref airdropCrewInside, "PhobosVehicleSystems_AirdropCrewInside", false);
        Scribe_Values.Look(ref airdropPackerSkill, "PhobosVehicleSystems_AirdropPackerSkill", false);
        Scribe_Values.Look(ref airdropLapes, "PhobosVehicleSystems_AirdropLapes", true);
        Scribe_Values.Look(ref stockAircraftAirdrop, "PhobosVehicleSystems_StockAircraftAirdrop", false);
        Scribe_Values.Look(ref authorDropsOurRules, "PhobosVehicleSystems_AuthorDropsOurRules", false);
        Scribe_Values.Look(ref caravanCooking, "PhobosVehicleSystems_CaravanCooking", true);
        Scribe_Values.Look(ref trailerWasteDump, "PhobosVehicleSystems_TrailerWasteDump", true);
        Scribe_Values.Look(ref jumpStartNeedsKit, "PhobosVehicleSystems_JumpStartNeedsKit", true);
        Scribe_Values.Look(ref assumeBoosterPack, "PhobosVehicleSystems_AssumeBoosterPack", false);
        Scribe_Values.Look(ref cabMoods, "PhobosVehicleSystems_CabMoods", true);
        Scribe_Values.Look(ref climateControlAll, "PhobosVehicleSystems_ClimateControlAll", false);
        Scribe_Values.Look(ref keepVehicleFrameworkHealthTab, "PhobosVehicleSystems_KeepVfHealthTab", false);
        Scribe_Values.Look(ref fleetBoardButton, "PhobosVehicleSystems_FleetBoardButton", true);
        Scribe_Values.Look(ref parkedWarningDays, "PhobosVehicleSystems_ParkedWarningDays", 3);
        Scribe_Values.Look(ref bayTrips, "PhobosVehicleSystems_BayTrips", true);
        Scribe_Values.Look(ref bayTripTrigger, "PhobosVehicleSystems_BayTripTrigger", Phobos.Framework.Rules.BayTripTrigger.Broken);
        Scribe_Values.Look(ref bayTripTowing, "PhobosVehicleSystems_BayTripTowing", true);
        Scribe_Values.Look(ref bayTripPushing, "PhobosVehicleSystems_BayTripPushing", true);
        Scribe_Values.Look(ref batteryFires, "PhobosVehicleSystems_BatteryFires", false);
        Scribe_Values.Look(ref electricLightning, "PhobosVehicleSystems_ElectricLightning", false);
        Scribe_Values.Look(ref tripLetters, "PhobosVehicleSystems_TripLetters", true);
        Scribe_Values.Look(ref exhaustIndoors, "PhobosVehicleSystems_ExhaustIndoors", false);
        Scribe_Values.Look(ref hullsStay, "PhobosVehicleSystems_HullsStay", true);
        Scribe_Values.Look(ref lostConvoysStay, "PhobosVehicleSystems_LostConvoysStay", true);
        Scribe_Values.Look(ref depotWeather, "PhobosVehicleSystems_DepotWeather", true);
        Scribe_Values.Look(ref depotFuelAgeing, "PhobosVehicleSystems_DepotFuelAgeing", true);
        Scribe_Values.Look(ref depotHostileNeighbours, "PhobosVehicleSystems_DepotHostileNeighbours", false);
        Scribe_Values.Look(ref contractFrequency, "PhobosVehicleSystems_ContractFrequency", 1f);
        Scribe_Values.Look(ref contractSiteDanger, "PhobosVehicleSystems_ContractSiteDanger", false);
        Scribe_Values.Look(ref ambushChoices, "PhobosVehicleSystems_AmbushChoices", true);
        Scribe_Values.Look(ref trailerFaults, "PhobosVehicleSystems_TrailerFaults", true);
        Scribe_Values.Look(ref testHoleInsects, "PhobosVehicleSystems_TestHoleInsects", false);
        Scribe_Values.Look(ref bogging, "PhobosVehicleSystems_Bogging", true);
        Scribe_Values.Look(ref litterCollectsEnemies, "PhobosVehicleSystems_LitterCollectsEnemies", true);
        Scribe_Values.Look(ref supplyRunRadio, "PhobosVehicleSystems_SupplyRunRadio", SupplyRunRadio.AllTheWay);
        Scribe_Values.Look(ref supplyRunLostLink, "PhobosVehicleSystems_SupplyRunLostLink", SupplyRunLostLink.Hold);
        Scribe_Values.Look(ref crewlessFlightLink, "PhobosVehicleSystems_CrewlessFlightLink", true);
        Scribe_Values.Look(ref crewlessLoiterHours, "PhobosVehicleSystems_CrewlessLoiterHours", 1f);
        Scribe_Values.Look(ref messageLevel, "PhobosVehicleSystems_MessageLevel", MessageLevel.All);
        Scribe_Values.Look(ref barSwitches, "PhobosVehicleSystems_BarSwitches", Phobos.Framework.Vehicles.Rules.SwitchesShown.Dashboard);
        Scribe_Collections.Look(ref barFamiliesOff, "PhobosVehicleSystems_BarFamiliesOff", LookMode.Value);
        Scribe_Collections.Look(ref barPins, "PhobosVehicleSystems_BarPins", LookMode.Value);
        Scribe_Collections.Look(ref barPresets, "PhobosVehicleSystems_BarPresets", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            disabledPackages ??= new List<string>();
            disabledKinds ??= new List<string>();
            disabledSystems ??= new List<string>();
            barFamiliesOff ??= new List<string>();
            barPins ??= new List<string>();
            barPresets ??= new List<SavedSwitchPreset>();
        }
    }
}

/// <summary>
/// D'thorga Framework's vehicle systems part, loaded only with Vehicle Framework (LoadFolders.xml). Runs in the Mod constructor so
/// its patch on VehicleDef.ResolveReferences is in place before any Def is resolved.
/// </summary>
public class VehicleSystemsMod : SettingsBookMod
{
    public static readonly Phobos.Logging.PhobosLog Logger = Phobos.Framework.Logging.Logs.For("D'thorga Framework", "Vehicle systems");
    /// <summary>The finer logs for verbose logging (Framework 0.114.0; owner, 16 Nov 2026: a tick per part). Each writes only Debug lines
    /// so far: stage changes, breakdowns and cook-off; repairs and fittings done; hitching; sling loads.</summary>
    public static readonly Phobos.Logging.PhobosLog StagesLog = Phobos.Framework.Logging.Logs.For("D'thorga Framework", "Vehicle stages");
    public static readonly Phobos.Logging.PhobosLog RepairsLog = Phobos.Framework.Logging.Logs.For("D'thorga Framework", "Vehicle repairs and fittings");
    public static readonly Phobos.Logging.PhobosLog HitchLog = Phobos.Framework.Logging.Logs.For("D'thorga Framework", "Hitch and trailers");
    public static readonly Phobos.Logging.PhobosLog SlingLog = Phobos.Framework.Logging.Logs.For("D'thorga Framework", "Sling loads");
    /// <summary>Other factions' vessels (Framework 0.804.0): where each berths, and why one is out at sea.</summary>
    public static readonly Phobos.Logging.PhobosLog VesselsLog = Phobos.Framework.Logging.Logs.For("D'thorga Framework", "Faction vessels");
    /// <summary>The drive model (Framework 0.114.2; owner, 16 Nov 2026: the first gap to fill): what holds a vehicle back, its cap, the clutch.</summary>
    public static readonly Phobos.Logging.PhobosLog DriveLog = Phobos.Framework.Logging.Logs.For("D'thorga Framework", "Vehicle drive");
    /// <summary>Spall inside vehicles (Framework 0.207.0): each spall's pool, what the liner stopped and how many fragments flew.</summary>
    public static readonly Phobos.Logging.PhobosLog SpallLog = Phobos.Framework.Logging.Logs.For("D'thorga Framework", "Vehicle spall");

    /// <summary>The Harmony ID is the Framework's packageId with the part's name; never change it once published.</summary>
    public const string HarmonyId = "PhobosDthorga.Framework.VehicleSystems";
    public const string LogPrefix = "[D'thorga Framework]";

    public static VehicleSystemsSettings Settings { get; private set; } = new();

    public VehicleSystemsMod(ModContentPack content) : base(content)
    {
        // Framework 0.482.0 (ACM18): fires where flares land, behind their setting.
        Phobos.Framework.Effects.MapComponent_PhobosFlares.Landed = FlareFires.Landed;
        Settings = GetSettings<VehicleSystemsSettings>();
        // Framework 0.625.0: the shared inputs, conditions and effects check the settings XML names against ours at load.
        MachineFlags.Register(VehicleSystemsSettings.UnknownFlag);
        // Figures only covers our buildings' machines too (Framework 0.629.0; the owner's card of 12 Dec 2026, "Cover buildings too").
        MachineFiguresOnly.Source = () => Settings.showOnly;
        AddSettingsPages();
        RegisterSetup();
        // XML patches (PatchOperationPhobosFlag) run after every mod's constructor, so the flags are ready for them.
        PatchFlags.Register("PhobosVehicleSystems.electricLightning", () => Settings.electricLightning);
        // Framework 0.398.0: which of the Chinook's and Caracal's hooks and searchlights go, ours or their author's (D'thorga Vehicles' patches).
        PatchFlags.Register(TransportHeliFlags.DropOurHook, () => Settings.transportHeliHook == VehicleSystemsSettings.OursOrTheirs.Theirs);
        PatchFlags.Register(TransportHeliFlags.DropTheirHook, () => Settings.transportHeliHook == VehicleSystemsSettings.OursOrTheirs.Ours);
        PatchFlags.Register(TransportHeliFlags.DropOurSearchlight, () => Settings.transportHeliSearchlight == VehicleSystemsSettings.OursOrTheirs.Theirs);
        PatchFlags.Register(TransportHeliFlags.DropTheirSearchlight, () => Settings.transportHeliSearchlight == VehicleSystemsSettings.OursOrTheirs.Ours);
        HarmonyPatchApplier.ApplyEach(new Harmony(HarmonyId), typeof(VehicleSystemsMod).Assembly, LogPrefix);
        // Before the load line, which counts them (Framework 0.125.0, UH12).
        // Slice 8 of the 6 Dec 2026 round (GAT7): our own ground jammers join the one list of emitters (slice 9, GAT5).
        Phobos.Framework.Emitters.EmitterList.Register(JamFields.GroundJammers);
        // Framework 0.943.0 (JS17 and JS19): an aircraft's radar turned on another, and a transponder that answers everyone, are emitters too.
        AimedJamming.Register();
        Transponder.Register();
        // Framework 0.817.0 (PE5): a hull's rooms find their watch bill, so the core's watch knows whose posts they are.
        HerWatch.Register();
        // Framework 0.495.0 (FDP8, slice 28 of the 6 Dec 2026 round): a vehicle's weather mast is the map's barometer while it stands there.
        Phobos.Framework.Forecasts.MapComponent_PhobosForecast.AddBarometerSource(WeatherMasts.OnMap);
        // Framework 0.1021.0 (HM419): something tall built beside an aircraft's stand says what it costs.
        Phobos.Framework.Buildings.TallThings.Joined += AircraftStands.TallBuilt;
        // Framework 0.727.0: the game meter names a cabin's map by its vehicle ("cabin of Osprey"), for the kit's per-map report.
        Phobos.Framework.Debug.GameMeterMaps.AddHolder(static map =>
            map.generatorDef == VehicleCabinDefOf.PhobosVehicleCabinMap ? VehicleCabins.WayOut(map)?.Vehicle : null);
        // Framework 0.954.0 (slice fh-s2.2): walk-in insides and the round-trip run moved here from the core, which asks through these two.
        Phobos.Framework.Debug.GameMeterMaps.AddHolder(static map => Phobos.Framework.Insides.WalkIns.InsideOf(map)?.parent);
        Phobos.Framework.Runs.GameRuns.RoundTrips = Phobos.Framework.Runs.RunTrips.Take;
        LongEventHandler.ExecuteWhenFinished(VehicleLoadOut.AddSwitches);
        LongEventHandler.ExecuteWhenFinished(Contracts.ApplyFrequency);
        LongEventHandler.ExecuteWhenFinished(LogLoaded);
        // Framework 0.321.0: the effects emitter reads a vehicle's heading as our flight does.
        VehicleFx.UseVehicleHeadings();
        Phobos.Framework.Work.PhobosGameEvents.GameLoaded += VehicleSelfTest.AfterLoad;
    }

    /// <summary>The settings the setup wizard offers (Framework 0.362.0), with the labels this mod's settings window shows.</summary>
    void RegisterSetup()
    {
        Phobos.Framework.Setup.SetupSettings.Choice("vehicles.scope", this, () => "PhobosVehicleSettings_Scope".Translate(), null,
            () => Settings.scope, x => Settings.scope = x, Defaults.scope,
            (VehicleSystemsSettings.Scope[])System.Enum.GetValues(typeof(VehicleSystemsSettings.Scope)),
            x => ("PhobosVehicleSystems_Scope" + x).Translate(), restart: true);
        Phobos.Framework.Setup.SetupSettings.Choice("vehicles.drivetrain", this, () => "PhobosVehicleSettings_Drivetrain".Translate(), null,
            () => Settings.drivetrainMode, x => Settings.drivetrainMode = x, Defaults.drivetrainMode,
            (DrivetrainMode[])System.Enum.GetValues(typeof(DrivetrainMode)), x => ("PhobosVehicleSystems_Drivetrain" + x).Translate());
        Tick("vehicles.destroyedParts", "PhobosVehicleSystems_SettingDestroyedParts", () => Settings.destroyedPartsNeedSupplies,
            x => Settings.destroyedPartsNeedSupplies = x, Defaults.destroyedPartsNeedSupplies);
        Phobos.Framework.Setup.SetupSettings.Choice("vehicles.hoverLimit", this, () => "PhobosVehicleSystems_SettingHoverLimit".Translate(), null,
            () => Settings.hoverLimit, x => Settings.hoverLimit = x, Defaults.hoverLimit,
            (VehicleSystemsSettings.HoverLimit[])System.Enum.GetValues(typeof(VehicleSystemsSettings.HoverLimit)),
            x => ("PhobosVehicleSystems_Hover" + x).Translate());
        Tick("vehicles.jumpStartNeedsKit", "PhobosVehicleSystems_SettingJumpStartNeedsKit", () => Settings.jumpStartNeedsKit,
            x => Settings.jumpStartNeedsKit = x, Defaults.jumpStartNeedsKit);
        Tick("vehicles.assumeBoosterPack", "PhobosVehicleSystems_SettingAssumeBoosterPack", () => Settings.assumeBoosterPack,
            x => Settings.assumeBoosterPack = x, Defaults.assumeBoosterPack);
        Tick("vehicles.realisticFeedWater", "PhobosVehicleSystems_SettingRealisticFeedWater", () => Settings.realisticFeedWater,
            x => Settings.realisticFeedWater = x, Defaults.realisticFeedWater);
        Tick("vehicles.boilerExplosions", "PhobosVehicleSystems_SettingBoilerExplosions", () => Settings.boilerExplosions,
            x => Settings.boilerExplosions = x, Defaults.boilerExplosions);
        Phobos.Framework.Setup.SetupSettings.Choice("vehicles.displayMode", this, () => "PhobosFramework_SettingDisplayMode".Translate(), null,
            () => Settings.displayMode, x => Settings.displayMode = x, Defaults.displayMode,
            (DisplayMode[])System.Enum.GetValues(typeof(DisplayMode)), x => ("PhobosFramework_DisplayMode" + x).Translate());
        // Framework 0.575.0: travel speeds and crewless runs, asked in Vehicles and travel (the coverage check).
        Tick("vehicles.realWorldSpeeds", "PhobosVehicleSystems_SettingRealWorldSpeeds", () => Settings.realWorldSpeeds, x => Settings.realWorldSpeeds = x,
            Defaults.realWorldSpeeds);
        Tick("vehicles.crewlessFlightLink", "PhobosVehicleSettings_CrewlessFlightLink", () => Settings.crewlessFlightLink, x => Settings.crewlessFlightLink = x,
            Defaults.crewlessFlightLink);
        Phobos.Framework.Setup.SetupSettings.Choice("vehicles.crewlessLoiterHours", this, () => "PhobosVehicleSettings_CrewlessLoiter".Translate(),
            () => "PhobosVehicleSettings_CrewlessLoiterDesc".Translate(), () => Settings.crewlessLoiterHours, x => Settings.crewlessLoiterHours = x,
            Defaults.crewlessLoiterHours, VehicleSystemsSettings.CrewlessLoiterChoices,
            hours => "PhobosVehicleSettings_CrewlessLoiterOption".Translate(hours.ToString("0.#").Named("HOURS")));
        Phobos.Framework.Setup.SetupSettings.Choice("vehicles.supplyRunRadio", this, () => "PhobosVehicleSettings_SupplyRunRadio".Translate(),
            () => "PhobosVehicleSettings_SupplyRunRadioDesc".Translate(), () => Settings.supplyRunRadio, x => Settings.supplyRunRadio = x, Defaults.supplyRunRadio,
            (SupplyRunRadio[])System.Enum.GetValues(typeof(SupplyRunRadio)), x => ("PhobosVehicleSettings_SupplyRunRadio" + x).Translate());
        Phobos.Framework.Setup.SetupSettings.Choice("vehicles.supplyRunLostLink", this, () => "PhobosVehicleSettings_SupplyRunLostLink".Translate(),
            () => "PhobosVehicleSettings_SupplyRunLostLinkDesc".Translate(), () => Settings.supplyRunLostLink, x => Settings.supplyRunLostLink = x,
            Defaults.supplyRunLostLink, (SupplyRunLostLink[])System.Enum.GetValues(typeof(SupplyRunLostLink)),
            x => ("PhobosVehicleSettings_SupplyRunLostLink" + x).Translate());
        // Framework 0.576.0: the settings that take effect at the next start, asked up front (the owner's card of 10 Dec 2026, "Ask the
        // restart ones"). The transport helicopters' pair is asked only with Transport Helicopters, the Lightning only with VVE Tier 3.
        var oursOrTheirs = (VehicleSystemsSettings.OursOrTheirs[])System.Enum.GetValues(typeof(VehicleSystemsSettings.OursOrTheirs));
        Phobos.Framework.Setup.SetupSettings.Choice("vehicles.transportHeliHook", this, () => "PhobosVehicleSystems_SettingTransportHeliHook".Translate(),
            () => "PhobosVehicleSystems_SettingTransportHeliHookDesc".Translate(), () => Settings.transportHeliHook, x => Settings.transportHeliHook = x,
            Defaults.transportHeliHook, oursOrTheirs, x => ("PhobosVehicleSystems_TransportHeliHook" + x).Translate(), restart: true);
        Phobos.Framework.Setup.SetupSettings.Choice("vehicles.transportHeliSearchlight", this,
            () => "PhobosVehicleSystems_SettingTransportHeliSearchlight".Translate(), () => "PhobosVehicleSystems_SettingTransportHeliSearchlightDesc".Translate(),
            () => Settings.transportHeliSearchlight, x => Settings.transportHeliSearchlight = x, Defaults.transportHeliSearchlight, oursOrTheirs,
            x => ("PhobosVehicleSystems_TransportHeliSearchlight" + x).Translate(), restart: true);
        Phobos.Framework.Setup.SetupSettings.Tick("vehicles.electricLightning", this, () => "PhobosVehicleSystems_SettingElectricLightning".Translate(),
            () => "PhobosVehicleSystems_SettingElectricLightningDesc".Translate(), () => Settings.electricLightning, x => Settings.electricLightning = x,
            Defaults.electricLightning, restart: true);
        Phobos.Framework.Setup.SetupSettings.Tick("vehicles.keepVfHealthTab", this, () => "PhobosVehicleSystems_SettingKeepVfHealthTab".Translate(),
            () => "PhobosVehicleSystems_SettingKeepVfHealthTabDesc".Translate(), () => Settings.keepVehicleFrameworkHealthTab,
            x => Settings.keepVehicleFrameworkHealthTab = x, Defaults.keepVehicleFrameworkHealthTab, restart: true);
        // Framework 0.794.0: the settings that shape how a colony goes, asked in nine grouped questions (wear, aircraft engines,
        // dangers, crews, workshop, enemies, airdrops, sling loads, depots); the rest are kept to the settings window with reasons.
        Tick("vehicles.loadDependentFuel", "PhobosVehicleSystems_SettingLoadFuel", () => Settings.loadDependentFuel, x => Settings.loadDependentFuel = x, Defaults.loadDependentFuel);
        Tick("vehicles.accessoriesLoadEngine", "PhobosVehicleSystems_SettingAccessoryLoad", () => Settings.accessoriesLoadEngine, x => Settings.accessoriesLoadEngine = x, Defaults.accessoriesLoadEngine);
        Tick("vehicles.brakeFade", "PhobosVehicleSystems_SettingBrakeFade", () => Settings.brakeFade, x => Settings.brakeFade = x, Defaults.brakeFade);
        Tick("vehicles.roughGroundWear", "PhobosVehicleSystems_SettingRoughGround", () => Settings.roughGroundWear, x => Settings.roughGroundWear = x, Defaults.roughGroundWear);
        Tick("vehicles.weatherGrip", "PhobosVehicleSystems_SettingWeatherGrip", () => Settings.weatherGrip, x => Settings.weatherGrip = x, Defaults.weatherGrip);
        Tick("vehicles.thinAir", "PhobosVehicleSystems_SettingThinAir", () => Settings.thinAir, x => Settings.thinAir = x, Defaults.thinAir);
        Tick("vehicles.fuelFilters", "PhobosVehicleSystems_SettingFuelFilters", () => Settings.fuelFilters, x => Settings.fuelFilters = x, Defaults.fuelFilters);
        Tick("vehicles.turboFailureDamagesEngine", "PhobosVehicleSystems_SettingTurboFailureDamagesEngine", () => Settings.turboFailureDamagesEngine, x => Settings.turboFailureDamagesEngine = x, Defaults.turboFailureDamagesEngine);
        Tick("vehicles.fuelFilterStarves", "PhobosVehicleSystems_SettingFuelFilterStarves", () => Settings.fuelFilterStarves, x => Settings.fuelFilterStarves = x, Defaults.fuelFilterStarves);
        Tick("vehicles.fuelGelling", "PhobosVehicleSystems_SettingFuelGelling", () => Settings.fuelGelling, x => Settings.fuelGelling = x, Defaults.fuelGelling);
        Tick("vehicles.aircraftFuel", "PhobosVehicleSystems_SettingAircraftFuel", () => Settings.aircraftFuel, x => Settings.aircraftFuel = x, Defaults.aircraftFuel);
        Tick("vehicles.cruiseHeight", "PhobosVehicleSystems_SettingCruiseHeight", () => Settings.cruiseHeight, x => Settings.cruiseHeight = x, Defaults.cruiseHeight);
        Tick("vehicles.damagedEnginesWeaker", "PhobosVehicleSystems_SettingDamagedEnginesWeaker", () => Settings.damagedEnginesWeaker, x => Settings.damagedEnginesWeaker = x, Defaults.damagedEnginesWeaker);
        Tick("vehicles.lopsidedThrust", "PhobosVehicleSystems_SettingLopsidedThrust", () => Settings.lopsidedThrust, x => Settings.lopsidedThrust = x, Defaults.lopsidedThrust);
        Tick("vehicles.enginesStartInTurn", "PhobosVehicleSystems_SettingEnginesStartInTurn", () => Settings.enginesStartInTurn, x => Settings.enginesStartInTurn = x, Defaults.enginesStartInTurn);
        Tick("vehicles.aircraftEngineFaults", "PhobosVehicleSystems_SettingAircraftEngineFaults", () => Settings.aircraftEngineFaults, x => Settings.aircraftEngineFaults = x, Defaults.aircraftEngineFaults);
        Tick("vehicles.enginesNeedRelight", "PhobosVehicleSystems_SettingEnginesNeedRelight", () => Settings.enginesNeedRelight, x => Settings.enginesNeedRelight = x, Defaults.enginesNeedRelight);
        Tick("vehicles.compressorFouling", "PhobosVehicleSystems_SettingCompressorFouling", () => Settings.compressorFouling, x => Settings.compressorFouling = x, Defaults.compressorFouling);
        Tick("vehicles.intakeSeparators", "PhobosVehicleSystems_SettingIntakeSeparators", () => Settings.intakeSeparators, x => Settings.intakeSeparators = x, Defaults.intakeSeparators);
        Tick("vehicles.roughLandings", "PhobosVehicleSystems_SettingRoughLandings", () => Settings.roughLandings, x => Settings.roughLandings = x, Defaults.roughLandings);
        Tick("vehicles.blindFlightWarnOnly", "PhobosVehicleSystems_SettingBlindFlightWarnOnly", () => Settings.blindFlightWarnOnly, x => Settings.blindFlightWarnOnly = x, Defaults.blindFlightWarnOnly);
        Tick("vehicles.altitudeHypoxia", "PhobosVehicleSystems_SettingAltitudeHypoxia", () => Settings.altitudeHypoxia, x => Settings.altitudeHypoxia = x, Defaults.altitudeHypoxia);
        Tick("vehicles.ammoCookOff", "PhobosVehicleSystems_SettingAmmoCookOff", () => Settings.ammoCookOff, x => Settings.ammoCookOff = x, Defaults.ammoCookOff);
        Tick("vehicles.tankExplosions", "PhobosVehicleSystems_SettingTankExplosions", () => Settings.tankExplosions, x => Settings.tankExplosions = x, Defaults.tankExplosions);
        Tick("vehicles.tyresRelight", "PhobosVehicleSystems_SettingTyresRelight", () => Settings.tyresRelight, x => Settings.tyresRelight = x, Defaults.tyresRelight);
        Tick("vehicles.shockSpall", "PhobosVehicleSystems_SettingShockSpall", () => Settings.shockSpall, x => Settings.shockSpall = x, Defaults.shockSpall);
        Tick("vehicles.glassSplinters", "PhobosVehicleSystems_SettingGlassSplinters", () => Settings.glassSplinters, x => Settings.glassSplinters = x, Defaults.glassSplinters);
        Tick("vehicles.trappedUnderIce", "PhobosVehicleSystems_SettingTrappedUnderIce", () => Settings.trappedUnderIce, x => Settings.trappedUnderIce = x, Defaults.trappedUnderIce);
        Tick("vehicles.hullsFlood", "PhobosVehicleSystems_SettingHullsFlood", () => Settings.hullsFlood, x => Settings.hullsFlood = x, Defaults.hullsFlood);
        Tick("vehicles.spallInsideVehicles", "PhobosVehicleSystems_SettingSpall", () => Settings.spallInsideVehicles, x => Settings.spallInsideVehicles = x, Defaults.spallInsideVehicles);
        Tick("vehicles.spallOnOtherVehicles", "PhobosVehicleSystems_SettingSpallOthers", () => Settings.spallOnOtherVehicles, x => Settings.spallOnOtherVehicles = x, Defaults.spallOnOtherVehicles);
        Tick("vehicles.fireWearOthers", "PhobosVehicleSystems_SettingFireWearOthers", () => Settings.fireWearOthers, x => Settings.fireWearOthers = x, Defaults.fireWearOthers);
        Tick("vehicles.fireWearUnderFireproof", "PhobosVehicleSystems_SettingFireWearUnderFireproof", () => Settings.fireWearUnderFireproof, x => Settings.fireWearUnderFireproof = x, Defaults.fireWearUnderFireproof);
        Tick("vehicles.looseVehiclesSlide", "PhobosDeckChains_Setting", () => Settings.looseVehiclesSlide, x => Settings.looseVehiclesSlide = x, Defaults.looseVehiclesSlide);
        Tick("vehicles.tyreBursts", "PhobosVehicleSystems_SettingTyreBursts", () => Settings.tyreBursts, x => Settings.tyreBursts = x, Defaults.tyreBursts);
        Tick("vehicles.batteryFires", "PhobosVehicleSystems_SettingBatteryFires", () => Settings.batteryFires, x => Settings.batteryFires = x, Defaults.batteryFires);
        Tick("vehicles.flaresStartFires", "PhobosVehicleSystems_SettingFlaresStartFires", () => Settings.flaresStartFires, x => Settings.flaresStartFires = x, Defaults.flaresStartFires);
        Tick("vehicles.cabMoods", "PhobosVehicleSystems_SettingCabMoods", () => Settings.cabMoods, x => Settings.cabMoods = x, Defaults.cabMoods);
        Tick("vehicles.climateControlAll", "PhobosVehicleSystems_SettingClimateAll", () => Settings.climateControlAll, x => Settings.climateControlAll = x, Defaults.climateControlAll);
        Tick("vehicles.houseBatteryFreezes", "PhobosVehicleSystems_SettingHouseBatteryFreezes", () => Settings.houseBatteryFreezes, x => Settings.houseBatteryFreezes = x, Defaults.houseBatteryFreezes);
        Tick("vehicles.houseBatteryWear", "PhobosVehicleSystems_SettingHouseBatteryWear", () => Settings.houseBatteryWear, x => Settings.houseBatteryWear = x, Defaults.houseBatteryWear);
        Tick("vehicles.bogging", "PhobosVehicleSystems_SettingBogging", () => Settings.bogging, x => Settings.bogging = x, Defaults.bogging);
        Tick("vehicles.trailerFaults", "PhobosVehicleSystems_SettingTrailerFaults", () => Settings.trailerFaults, x => Settings.trailerFaults = x, Defaults.trailerFaults);
        Tick("vehicles.visitorsFlattenBattery", "PhobosVehicleSystems_SettingVisitorsFlattenBattery", () => Settings.visitorsFlattenBattery, x => Settings.visitorsFlattenBattery = x, Defaults.visitorsFlattenBattery);
        Tick("vehicles.testHoleInsects", "PhobosVehicleSystems_SettingTestHoleInsects", () => Settings.testHoleInsects, x => Settings.testHoleInsects = x, Defaults.testHoleInsects);
        Tick("vehicles.tuningNeedsRig", "PhobosVehicleSystems_SettingTuningNeedsRig", () => Settings.tuningNeedsRig, x => Settings.tuningNeedsRig = x, Defaults.tuningNeedsRig);
        Tick("vehicles.tankCompartmentsNeedUpgrades", "PhobosVehicleSystems_SettingTankCompartments", () => Settings.tankCompartmentsNeedUpgrades, x => Settings.tankCompartmentsNeedUpgrades = x, Defaults.tankCompartmentsNeedUpgrades);
        Tick("vehicles.fitCostScalesWithWeight", "PhobosVehicleSystems_SettingFitByWeight", () => Settings.fitCostScalesWithWeight, x => Settings.fitCostScalesWithWeight = x, Defaults.fitCostScalesWithWeight);
        Tick("vehicles.fieldFixes", "PhobosVehicleSystems_SettingFieldFixes", () => Settings.fieldFixes, x => Settings.fieldFixes = x, Defaults.fieldFixes);
        Tick("vehicles.raidersArriveByAir", "PhobosVehicleSystems_SettingRaidersFly", () => Settings.raidersArriveByAir, x => Settings.raidersArriveByAir = x, Defaults.raidersArriveByAir);
        Tick("vehicles.enemyFitSets", "PhobosVehicleSystems_SettingEnemyFitSets", () => Settings.enemyFitSets, x => Settings.enemyFitSets = x, Defaults.enemyFitSets);
        Tick("vehicles.contractSiteDanger", "PhobosVehicleSystems_SettingContractSiteDanger", () => Settings.contractSiteDanger, x => Settings.contractSiteDanger = x, Defaults.contractSiteDanger);
        Tick("vehicles.airdropLandingRisk", "PhobosAirdrop_SettingLandingRisk", () => Settings.airdropLandingRisk, x => Settings.airdropLandingRisk = x, Defaults.airdropLandingRisk);
        Tick("vehicles.airdropPackerSkill", "PhobosAirdrop_SettingPackerSkill", () => Settings.airdropPackerSkill, x => Settings.airdropPackerSkill = x, Defaults.airdropPackerSkill);
        Tick("vehicles.slingHeatDerating", "PhobosSling_SettingHeat", () => Settings.slingHeatDerating, x => Settings.slingHeatDerating = x, Defaults.slingHeatDerating);
        Tick("vehicles.slingWeather", "PhobosSling_SettingWeather", () => Settings.slingWeather, x => Settings.slingWeather = x, Defaults.slingWeather);
        Tick("vehicles.slingSlowFlight", "PhobosSling_SettingSlowFlight", () => Settings.slingSlowFlight, x => Settings.slingSlowFlight = x, Defaults.slingSlowFlight);
        Tick("vehicles.largeBombs", "PhobosVehicleSystems_SettingLargeBombs", () => Settings.largeBombs, x => Settings.largeBombs = x, Defaults.largeBombs);
        // Slice wz-s1: "Only show me" in How much should vehicles ask of you, and the two dangers to and from aircraft nobody was asked about.
        Tick("vehicles.showOnly", "PhobosVehicleSystems_SettingShowOnly", () => Settings.showOnly, x => Settings.showOnly = x, Defaults.showOnly);
        Tick("vehicles.clusterDuds", "PhobosVehicleSystems_SettingClusterDuds", () => Settings.clusterDuds, x => Settings.clusterDuds = x, Defaults.clusterDuds);
        Tick("vehicles.airDefenceSeesAircraft", "PhobosVehicleSystems_SettingAirDefenceSees", () => Settings.airDefenceSeesAircraft,
            x => Settings.airDefenceSeesAircraft = x, Defaults.airDefenceSeesAircraft);
        Tick("vehicles.aircraftShotDown", "PhobosVehicleSystems_SettingShotDown", () => Settings.aircraftShotDown, x => Settings.aircraftShotDown = x, Defaults.aircraftShotDown);
        Tick("vehicles.heightIsArmour", "PhobosVehicleSystems_SettingHeightIsArmour", () => Settings.heightIsArmour, x => Settings.heightIsArmour = x, Defaults.heightIsArmour);
        Tick("vehicles.slingGroundCrew", "PhobosSling_SettingCrew", () => Settings.slingGroundCrew, x => Settings.slingGroundCrew = x, Defaults.slingGroundCrew);
        Tick("vehicles.depotFuelAgeing", "PhobosDepot_SettingFuelAgeing", () => Settings.depotFuelAgeing, x => Settings.depotFuelAgeing = x, Defaults.depotFuelAgeing);
        Tick("vehicles.depotWeather", "PhobosDepot_SettingWeather", () => Settings.depotWeather, x => Settings.depotWeather = x, Defaults.depotWeather);
        Tick("vehicles.depotHostileNeighbours", "PhobosDepot_SettingHostile", () => Settings.depotHostileNeighbours, x => Settings.depotHostileNeighbours = x, Defaults.depotHostileNeighbours);
    }

    void Tick(string id, string key, System.Func<bool> get, System.Action<bool> set, bool byDefault) =>
        Phobos.Framework.Setup.SetupSettings.Tick(id, this, () => key.Translate(), () => (key + "Desc").Translate(), get, set, byDefault);

    /// <summary>The settings window closing writes the book: a reset to defaults there changes the contract frequency without its slider,
    /// so the quest's weight is set again here.</summary>
    public override void WriteSettings()
    {
        base.WriteSettings();
        Contracts.ApplyFrequency();
    }

    static void LogLoaded()
    {
        var report = new LoadReport(LogPrefix, FrameworkMod.ModVersion, "vehicle systems");
        int systems = DefDatabase<PhobosVehicleSystemDef>.AllDefsListForReading.Count;
        int loadouts = DefDatabase<PhobosVehicleLoadoutDef>.AllDefsListForReading.Count;
        int fitted = VehicleSystems.Designs.Count(d => d.skippedBecause == null);
        report.On(systems + " systems, " + loadouts + " loadouts, " + fitted + " of " + VehicleSystems.Designs.Count + " vehicle designs fitted, "
                  + VehicleSystems.Designs.Sum(d => d.partsAdded) + " parts appended, "
                  + VehicleSystems.Designs.Sum(d => d.def.GetCompProperties<CompProperties_PhobosVehicleSystems>()?.weaponsTied ?? 0) + " weapons tied to a mount");
        if (Settings.showOnly) report.On("figures only (setting)");
        if (Settings.messageLevel != MessageLevel.All) report.On("vehicle messages nobody asked for: " + Settings.messageLevel + " (setting)");
        if (Settings.boilerExplosions) report.On("boiler explosions (setting)");
        if (Settings.realisticFeedWater) report.On("realistic feed water (setting)");
        if (Settings.nightHeater) report.On("night heater at camp (setting)");
        if (!Settings.houseBatteryFreezes) report.Off("a run-down lead-acid house battery freezing in deep cold", "off (setting)");
        if (!Settings.houseBatteryWear) report.Off("a lead-acid house battery wearing from deep drains", "off (setting)");
        if (!Settings.lowOilCallsService) report.Off("low oil calling a service", "off (setting)");
        if (!Settings.turboFailureDamagesEngine) report.Off("a failing turbocharger damaging its engine", "off (setting)");
        if (!Settings.accessoriesLoadEngine) report.Off("accessories loading the engine", "off (setting)");
        if (!Settings.brakeFade) report.Off("brakes heating and fading on descents", "off (setting)");
        if (!Settings.roughGroundWear) report.Off("rough-ground wear", "off (setting)");
        if (!Settings.errandsPassTraps) report.Off("vehicles off the player's orders passing over traps", "off (setting)");
        if (!Settings.headlightBeams) report.Off("headlight beams", "off (setting)");
        if (Settings.vehicleEffects != FxLevel.Full) report.Off("vehicles' visual effects at full", Settings.vehicleEffects == FxLevel.Off ? "off (setting)" : "light (setting)");
        if (!Settings.autoLights) report.Off("lights switching themselves", "off (setting)");
        if (!Settings.weatherGrip) report.Off("weather on grip", "off (setting)");
        if (!Settings.ammoCookOff) report.Off("ammunition cook-off", "off (setting)");
        // Fault-read 25 Nov 2026, D8: under its own setting's line, where it had slipped beneath the tyre bursts'.
        else if (!CookOff.AmmoSystemOn) report.Off("ammunition cook-off", "Combat Extended's ammunition is not in use");
        if (!Settings.fireWearOthers) report.Off("fire wearing other factions' vehicles", "off (setting)");
        if (!Settings.fireWearUnderFireproof) report.Off("ground fire wearing fireproof vehicles' soft parts", "off (setting)");
        if (!Settings.playerCrewsBailOut) report.Off("your crews leaving a burning vehicle", "off (setting)");
        if (!Settings.tyresRelight) report.Off("burning tyres relighting", "off (setting)");
        if (!Settings.damagedEnginesWeaker) report.Off("damaged turbine engines giving less power", "off (setting)");
        if (!Settings.lopsidedThrust) report.Off("lopsided thrust costing twin jets their dodge", "off (setting)");
        if (!Settings.aircraftEngineFaults) report.Off("fuel and oil faults stopping aircraft engines", "off (setting)");
        else if (!Settings.enginesNeedRelight) report.Off("relighting engines that stopped in the air", "off (setting)");
        if (!Settings.enginesStartInTurn) report.Off("aircraft engines lighting one after another", "off (setting)");
        if (!Settings.compressorFouling) report.Off("turbine compressors fouling", "off (setting)");
        if (!Settings.fuelFilters) report.Off("fuel filters clogging", "off (setting)");
        if (!Settings.intakeSeparators) report.Off("intake separators and barrier clogging", "off (setting)");
        if (Settings.tyreBursts) report.On("burning tyres bursting (setting)");
        if (!Settings.spallInsideVehicles) report.Off("spall inside vehicles", "off (setting)");
        else if (!OptionalMods.IsActive(OptionalMods.CombatExtended)) report.Off("spall inside vehicles", "needs Combat Extended");
        else if (!Spall.Ready) report.Off("spall inside vehicles", "Combat Extended's vehicle armour functions not found");
        if (!Settings.heightIsArmour) report.Off("height counting in a weapon's reach to an aircraft", "off (setting)");
        else if (!OptionalMods.IsActive(OptionalMods.CombatExtended)) report.Off("height counting in a weapon's reach to an aircraft", "needs Combat Extended");
        if (ModsConfig.OdysseyActive && !Settings.looseVehiclesSlide) report.Off("loose vehicles sliding on a ship's deck", "off (setting)");
        if (!Settings.caravanCooking) report.Off("caravan cooking", "off (setting)");
        if (Settings.contractFrequency <= 0f) report.Off("settlements' contracts for vehicles", "never offered (setting)");
        else if (Settings.contractFrequency != 1f) report.On("settlements' contracts for vehicles at " + Settings.contractFrequency.ToStringPercent() + " of trade requests (setting)");
        if (Settings.contractSiteDanger) report.On("enemies may wait at contract sites (setting)");
        if (!Settings.ambushChoices) report.Off("choosing how to meet an ambush", "convoys always fight (setting)");
        if (!Settings.trailerFaults) report.Off("trailers on wrecked gear crawl", "towed at full speed (setting)");
        if (Settings.testHoleInsects) report.On("insects in test holes (setting)");
        if (!Settings.bogging) report.Off("heavy vehicles bogging on soft ground", "never stuck (setting)");
        if (!Settings.litterCollectsEnemies) report.Off("litters collecting downed enemies", "only by order (setting)");
        if (Settings.supplyRunRadio != SupplyRunRadio.AllTheWay) report.On("crewless supply runs need reach only at stops (setting)");
        if (Settings.supplyRunLostLink != SupplyRunLostLink.Hold) report.On("crewless supply runs out of reach: " + Settings.supplyRunLostLink + " (setting)");
        if (!Settings.raidersArriveByAir) report.Off("raiders arriving by aircraft", "off (setting)");
        if (Settings.stockHelicoptersFly) report.On("stock helicopters flying over the map (setting)");
        if (!Settings.aircraftLandAnywhere) report.Off("attacks and landings for aircraft their authors keep off the ground", "off (setting)");
        if (ModsConfig.IsActive(TransportHeliFlags.PackageId))
        {
            if (Settings.transportHeliHook != VehicleSystemsSettings.OursOrTheirs.Ours) report.On("Chinook, Caracal and Griffon hooks: " + Settings.transportHeliHook + " (setting)");
            if (Settings.transportHeliSearchlight != VehicleSystemsSettings.OursOrTheirs.Ours) report.On("Chinook, Caracal and Griffon searchlights: " + Settings.transportHeliSearchlight + " (setting)");
        }
        if (!Settings.airdropLandingRisk) report.Off("airdrop landing injuries and damage", "off (setting)");
        if (Settings.airdropCrewInside) report.On("vehicles airdropped with their crew inside (setting)");
        if (Settings.airdropPackerSkill) report.On("parachutes can fail by their packer's skill (setting)");
        if (!Settings.airdropLapes) report.Off("low-level extraction (LAPES)", "off (setting)");
        if (Settings.stockAircraftAirdrop) report.On("other authors' aircraft on D'thorga's airdrop; their faults while on it are D'thorga's (setting)");
        if (Settings.authorDropsOurRules && ModsConfig.IsActive(AuthorDrops.PackageId))
        {
            if (AuthorDrops.Hooked) report.On("the C-130's and C-295's own airdrops by our wind and landings (setting)");
            else report.Off("our wind and landings on the C-130's and C-295's own airdrops", "their author's code has changed");
        }
        if (Settings.jumpStartNeedsKit) report.On("jump-start leads must be crafted (setting)");
        else report.Off("jump-start leads", "free (setting)");
        if (Settings.assumeBoosterPack) report.On("booster pack assumed on every vehicle (setting)");
        if (!Settings.cabMoods) report.Off("cab moods", "off (setting)");
        if (Settings.climateControlAll) report.On("climate control in every closed cab (setting)");
        if (Settings.keepVehicleFrameworkHealthTab) report.Off("the Health tab", "Vehicle Framework's kept (setting)");
        report.On("other factions' vehicles on the lite tier");
        report.On("\"Vehicles may load from here\" and \"Vehicles may unload here\" on " + VehicleLoadOut.SwitchesAdded + " storage types");
        if (Settings.batteryFires) report.On("battery fires (setting)");
        if (Settings.electricLightning) report.On("the Lightning runs on batteries (setting)");
        foreach (IGrouping<string, DesignRecord> skipped in VehicleSystems.Designs.Where(d => d.skippedBecause != null && d.loadout != null).GroupBy(d => d.skippedBecause!))
        {
            report.Off(skipped.Count() + " design" + (skipped.Count() == 1 ? "" : "s"), skipped.Key);
        }
        foreach (DesignRecord tied in VehicleSystems.Designs.Where(d => d.tied))
        {
            VehicleSystems.Problems.Add(tied.def.defName + ": two loadouts of the same priority claim it; " + tied.loadout?.defName + " (loaded last) wins");
        }
        report.Log();
        foreach (string problem in VehicleSystems.Problems) Log.Warning(LogPrefix + " Vehicle systems: " + problem);
        if (Logger.DebugEnabled)
        {
            foreach (DesignRecord design in VehicleSystems.Designs)
            {
                Logger.Debug(design.def.defName + " (" + design.modName + "): " + (design.skippedBecause != null ? "no systems, " + design.skippedBecause
                    : "loadout " + design.loadout?.defName + ", " + design.partsAdded + " parts appended, "
                      + (design.def.GetCompProperties<CompProperties_PhobosVehicleSystems>()?.weaponsTied ?? 0) + " weapons tied to a mount"));
            }
        }
    }

    static readonly SettingsBook SettingsPages = SettingsBook.For("PhobosDthorga.Framework.VehicleSystems", () => "PhobosVehicleSettings_Book".Translate());
    /// <summary>Every setting at its default, for the pages' changed marks and their reset.</summary>
    static readonly VehicleSystemsSettings Defaults = new();
    static readonly FrameworkSettings FrameworkDefaults = new();
    protected override SettingsBook Book => SettingsPages;

    /// <summary>
    /// Its own entry in the mod settings list, "D'thorga Vehicle Systems", with a page per subject (owner's choices of 20 Nov 2026:
    /// pages with search, and an entry of its own; docs/development/settings-pages.md). Until then it was one scroll of some sixty rows.
    /// The display page also shows a Framework setting (vehicle sounds on other mods' vehicles), so the Framework's file is written too.
    /// </summary>
    void AddSettingsPages()
    {
        SettingsPages.Join(this).AlsoWrites(() => FrameworkMod.Instance)
            .Add(new SettingsPage("which", 0f, () => "PhobosVehicleSettings_PageWhich".Translate(), DrawWhich))
            .Add(new SettingsPage("systems", 10f, () => "PhobosVehicleSettings_PageSystems".Translate(), DrawSystems))
            .Add(new SettingsPage("engines", 20f, () => "PhobosVehicleSettings_PageEngines".Translate(), DrawEngines))
            .Add(new SettingsPage("aircraft", 30f, () => "PhobosVehicleSettings_PageAircraft".Translate(), DrawAircraft))
            .Add(new SettingsPage("aircraft-engines", 32f, () => "PhobosVehicleSettings_PageAircraftEngines".Translate(), DrawAircraftEngines))
            .Add(new SettingsPage("aircraft-weapons", 34f, () => "PhobosVehicleSettings_PageAircraftWeapons".Translate(), DrawAircraftWeapons))
            .Add(new SettingsPage("airdrops", 36f, () => "PhobosVehicleSettings_PageAirdrops".Translate(), DrawAirdrops))
            .Add(new SettingsPage("steam", 40f, () => "PhobosVehicleSettings_PageSteamElectric".Translate(), DrawSteamElectric))
            .Add(new SettingsPage("dangers", 50f, () => "PhobosVehicleSettings_PageDangers".Translate(), DrawDangers))
            .Add(new SettingsPage("repairs", 60f, () => "PhobosVehicleSettings_PageRepairs".Translate(), DrawRepairs))
            .Add(new SettingsPage("crews", 70f, () => "PhobosVehicleSettings_PageCrews".Translate(), DrawCrews))
            .Add(new SettingsPage("remote", 75f, () => "PhobosVehicleSettings_PageRemote".Translate(), DrawRemote))
            .Add(new SettingsPage("display", 80f, () => "PhobosVehicleSettings_PageDisplay".Translate(), DrawDisplay))
            .Add(new SettingsPage("bar", 85f, () => "PhobosVehicleSettings_PageBar".Translate(), DrawCommandBar))
            .Add(new SettingsPage("removing", 90f, () => "PhobosVehicleSettings_PageRemoving".Translate(), DrawRemoving));
    }

    static bool FullDrivetrain => Settings.drivetrainMode == DrivetrainMode.Full;
    static string FullDrivetrainLabel => ("PhobosVehicleSystems_Drivetrain" + DrivetrainMode.Full).Translate();

    static void DrawWhich(SettingsList list)
    {
        VehicleSystemsSettings s = Settings;
        list.Note("PhobosVehicleSystems_RestartNote".Translate());
        list.Radio("PhobosVehicleSettings_Scope".Translate(), ref s.scope, Defaults.scope,
            (VehicleSystemsSettings.Scope[])System.Enum.GetValues(typeof(VehicleSystemsSettings.Scope)), scope => ("PhobosVehicleSystems_Scope" + scope).Translate(),
            scope => ("PhobosVehicleSystems_Scope" + scope + "Desc").Translate(), restart: true);
        list.Section("PhobosVehicleSettings_SectionByMod".Translate());
        foreach (IGrouping<string, DesignRecord> mod in VehicleSystems.DesignsByMod().OrderBy(g => g.First().modName))
        {
            bool on = !s.disabledPackages.Contains(mod.Key);
            if (list.Check("PhobosVehicleSystems_ModVehicles".Translate(mod.First().modName.Named("MOD"), mod.Count().Named("COUNT")), ref on, true,
                    string.Join(", ", mod.Select(d => d.def.LabelCap.ToString())), restart: true))
            {
                Toggle(s.disabledPackages, mod.Key, on);
            }
        }
        list.Section("PhobosVehicleSettings_SectionByKind".Translate());
        foreach (string kind in DefDatabase<PhobosVehicleLoadoutDef>.AllDefsListForReading.Where(l => l.systems.Count > 0).Select(l => l.kind).Distinct().OrderBy(k => k))
        {
            bool on = !s.disabledKinds.Contains(kind);
            string label = ("PhobosVehicleSystems_Kind" + kind).TryTranslate(out TaggedString known) ? known.ToString() : kind;
            if (list.Check(label, ref on, true, restart: true)) Toggle(s.disabledKinds, kind, on);
        }
    }

    static void DrawSystems(SettingsList list)
    {
        VehicleSystemsSettings s = Settings;
        list.Check("PhobosVehicleSystems_SettingShowOnly".Translate(), ref s.showOnly, Defaults.showOnly, "PhobosVehicleSystems_SettingShowOnlyDesc".Translate());
        list.Section("PhobosVehicleSystems_SectionSystems".Translate());
        foreach (PhobosVehicleSystemDef system in DefDatabase<PhobosVehicleSystemDef>.AllDefsListForReading)
        {
            bool on = !s.disabledSystems.Contains(system.defName);
            if (list.Check(system.LabelCap, ref on, true, system.description)) Toggle(s.disabledSystems, system.defName, on);
        }
    }

    static void DrawEngines(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        list.Radio("PhobosVehicleSettings_Drivetrain".Translate(), ref s.drivetrainMode, d.drivetrainMode, (DrivetrainMode[])System.Enum.GetValues(typeof(DrivetrainMode)),
            mode => ("PhobosVehicleSystems_Drivetrain" + mode).Translate(), mode => ("PhobosVehicleSystems_Drivetrain" + mode + "Desc").Translate());
        list.Section("PhobosVehicleSettings_SectionFuel".Translate());
        using (list.Needs(FullDrivetrain, "PhobosVehicleSettings_Drivetrain".Translate(), FullDrivetrainLabel))
        {
            list.Check("PhobosVehicleSystems_SettingLoadFuel".Translate(), ref s.loadDependentFuel, d.loadDependentFuel, "PhobosVehicleSystems_SettingLoadFuelDesc".Translate());
        }
        list.Check("PhobosVehicleSystems_SettingAccessoryLoad".Translate(), ref s.accessoriesLoadEngine, d.accessoriesLoadEngine, "PhobosVehicleSystems_SettingAccessoryLoadDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingBrakeFade".Translate(), ref s.brakeFade, d.brakeFade, "PhobosVehicleSystems_SettingBrakeFadeDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingFuelGelling".Translate(), ref s.fuelGelling, d.fuelGelling, "PhobosVehicleSystems_SettingFuelGellingDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingFuelFilters".Translate(), ref s.fuelFilters, d.fuelFilters, "PhobosVehicleSystems_SettingFuelFiltersDesc".Translate());
        using (list.Needs(s.fuelFilters, "PhobosVehicleSystems_SettingFuelFilters".Translate()))
        {
            list.Check("PhobosVehicleSystems_SettingFuelFilterStarves".Translate(), ref s.fuelFilterStarves, d.fuelFilterStarves,
                "PhobosVehicleSystems_SettingFuelFilterStarvesDesc".Translate());
        }
        list.Check("PhobosVehicleSystems_SettingThinAir".Translate(), ref s.thinAir, d.thinAir, "PhobosVehicleSystems_SettingThinAirDesc".Translate());
        list.Section("PhobosVehicleSettings_SectionGround".Translate());
        list.Check("PhobosVehicleSystems_SettingWeatherGrip".Translate(), ref s.weatherGrip, d.weatherGrip, "PhobosVehicleSystems_SettingWeatherGripDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingRoughGround".Translate(), ref s.roughGroundWear, d.roughGroundWear, "PhobosVehicleSystems_SettingRoughGroundDesc".Translate());
        list.Check("PhobosVehicleSettings_ErrandsPassTraps".Translate(), ref s.errandsPassTraps, d.errandsPassTraps, "PhobosVehicleSettings_ErrandsPassTrapsDesc".Translate());
        list.Check("PhobosHitch_SettingOthers".Translate(), ref s.hitchOthersPlainRule, d.hitchOthersPlainRule, "PhobosHitch_SettingOthersDesc".Translate());
        list.Check("PhobosHitch_SettingWiderWay".Translate(), ref s.hitchWiderWay, d.hitchWiderWay, "PhobosHitch_SettingWiderWayDesc".Translate());
        list.Section("PhobosVehicleSettings_SectionEffects".Translate());
        list.Radio("PhobosVehicleSystems_SettingVehicleEffects".Translate(), ref s.vehicleEffects, d.vehicleEffects, (FxLevel[])System.Enum.GetValues(typeof(FxLevel)),
            level => ("PhobosVehicleSystems_VehicleEffects" + level).Translate(), level => ("PhobosVehicleSystems_VehicleEffects" + level + "Desc").Translate());
        list.Section("PhobosVehicleSettings_SectionLights".Translate());
        list.Check("PhobosVehicleSystems_SettingHeadlightBeams".Translate(), ref s.headlightBeams, d.headlightBeams, "PhobosVehicleSystems_SettingHeadlightBeamsDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingAutoLights".Translate(), ref s.autoLights, d.autoLights, "PhobosVehicleSystems_SettingAutoLightsDesc".Translate());
        list.Section("PhobosVehicleSystems_SectionJumpStarts".Translate());
        list.Check("PhobosVehicleSystems_SettingJumpStartNeedsKit".Translate(), ref s.jumpStartNeedsKit, d.jumpStartNeedsKit, "PhobosVehicleSystems_SettingJumpStartNeedsKitDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingAssumeBoosterPack".Translate(), ref s.assumeBoosterPack, d.assumeBoosterPack, "PhobosVehicleSystems_SettingAssumeBoosterPackDesc".Translate());
    }

    /// <summary>How aircraft fly and land: the first of the four pages the single one of some fifty rows became (Framework 0.1039.0).</summary>
    static void DrawAircraft(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        list.Section("PhobosVehicleSettings_SectionFlight".Translate());
        using (list.Needs(FullDrivetrain, "PhobosVehicleSettings_Drivetrain".Translate(), FullDrivetrainLabel, "PhobosVehicleSettings_PageEngines".Translate()))
        {
            list.Check("PhobosVehicleSystems_SettingAircraftFuel".Translate(), ref s.aircraftFuel, d.aircraftFuel, "PhobosVehicleSystems_SettingAircraftFuelDesc".Translate());
            list.Check("PhobosVehicleSystems_SettingCruiseHeight".Translate(), ref s.cruiseHeight, d.cruiseHeight, "PhobosVehicleSystems_SettingCruiseHeightDesc".Translate());
            list.Radio("PhobosVehicleSystems_SettingHoverLimit".Translate(), ref s.hoverLimit, d.hoverLimit,
                (VehicleSystemsSettings.HoverLimit[])System.Enum.GetValues(typeof(VehicleSystemsSettings.HoverLimit)),
                limit => ("PhobosVehicleSystems_Hover" + limit).Translate(), limit => ("PhobosVehicleSystems_Hover" + limit + "Desc").Translate());
        }
        bool realSpeeds = s.realWorldSpeeds;
        list.Check("PhobosVehicleSystems_SettingRealWorldSpeeds".Translate(), ref s.realWorldSpeeds, d.realWorldSpeeds, "PhobosVehicleSystems_SettingRealWorldSpeedsDesc".Translate());
        if (s.realWorldSpeeds != realSpeeds) WorldSpeeds.Apply();
        list.Check("PhobosVehicleSystems_SettingBlindFlightWarnOnly".Translate(), ref s.blindFlightWarnOnly, d.blindFlightWarnOnly, "PhobosVehicleSystems_SettingBlindFlightWarnOnlyDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingAltitudeHypoxia".Translate(), ref s.altitudeHypoxia, d.altitudeHypoxia, "PhobosVehicleSystems_SettingAltitudeHypoxiaDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingStockHelicopters".Translate(), ref s.stockHelicoptersFly, d.stockHelicoptersFly, "PhobosVehicleSystems_SettingStockHelicoptersDesc".Translate());
        list.Section("PhobosVehicleSettings_SectionLanding".Translate());
        list.Check("PhobosVehicleSystems_SettingRoughLandings".Translate(), ref s.roughLandings, d.roughLandings, "PhobosVehicleSystems_SettingRoughLandingsDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingAircraftLandAnywhere".Translate(), ref s.aircraftLandAnywhere, d.aircraftLandAnywhere,
            "PhobosVehicleSystems_SettingAircraftLandAnywhereDesc".Translate());
    }

    static void DrawAircraftEngines(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        list.Section("PhobosVehicleSettings_SectionEngineFailing".Translate());
        list.Check("PhobosVehicleSystems_SettingDamagedEnginesWeaker".Translate(), ref s.damagedEnginesWeaker, d.damagedEnginesWeaker,
            "PhobosVehicleSystems_SettingDamagedEnginesWeakerDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingLopsidedThrust".Translate(), ref s.lopsidedThrust, d.lopsidedThrust,
            "PhobosVehicleSystems_SettingLopsidedThrustDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingAircraftEngineFaults".Translate(), ref s.aircraftEngineFaults, d.aircraftEngineFaults,
            "PhobosVehicleSystems_SettingAircraftEngineFaultsDesc".Translate());
        using (list.Needs(s.aircraftEngineFaults, "PhobosVehicleSystems_SettingAircraftEngineFaults".Translate()))
        {
            list.Check("PhobosVehicleSystems_SettingEnginesNeedRelight".Translate(), ref s.enginesNeedRelight, d.enginesNeedRelight,
                "PhobosVehicleSystems_SettingEnginesNeedRelightDesc".Translate());
        }
        list.Section("PhobosVehicleSettings_SectionEngineRunning".Translate());
        list.Check("PhobosVehicleSystems_SettingEnginesStartInTurn".Translate(), ref s.enginesStartInTurn, d.enginesStartInTurn,
            "PhobosVehicleSystems_SettingEnginesStartInTurnDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingCompressorFouling".Translate(), ref s.compressorFouling, d.compressorFouling,
            "PhobosVehicleSystems_SettingCompressorFoulingDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingIntakeSeparators".Translate(), ref s.intakeSeparators, d.intakeSeparators,
            "PhobosVehicleSystems_SettingIntakeSeparatorsDesc".Translate());
    }

    static void DrawAircraftWeapons(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        list.Section("PhobosVehicleSettings_SectionAirWeapons".Translate());
        list.Check("PhobosVehicleSystems_SettingAvionicsAim".Translate(), ref s.avionicsAim, d.avionicsAim, "PhobosVehicleSystems_SettingAvionicsAimDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingClusterDuds".Translate(), ref s.clusterDuds, d.clusterDuds, "PhobosVehicleSystems_SettingClusterDudsDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingLargeBombs".Translate(), ref s.largeBombs, d.largeBombs, "PhobosVehicleSystems_SettingLargeBombsDesc".Translate());
        // Framework 0.482.0 (ACM18): flares may start fires where they land, off until turned on.
        list.Check("PhobosVehicleSystems_SettingFlaresStartFires".Translate(), ref s.flaresStartFires, d.flaresStartFires, "PhobosVehicleSystems_SettingFlaresStartFiresDesc".Translate());
        list.Section("PhobosVehicleSettings_SectionAirDangers".Translate());
        list.Check("PhobosVehicleSystems_SettingShotDown".Translate(), ref s.aircraftShotDown, d.aircraftShotDown, "PhobosVehicleSystems_SettingShotDownDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingHeightIsArmour".Translate(), ref s.heightIsArmour, d.heightIsArmour, "PhobosVehicleSystems_SettingHeightIsArmourDesc".Translate());
        if (ModsConfig.IsActive(DmseTieIn.PackageId))
        {
            list.Check("PhobosVehicleSystems_SettingAirDefenceSees".Translate(), ref s.airDefenceSeesAircraft, d.airDefenceSeesAircraft, "PhobosVehicleSystems_SettingAirDefenceSeesDesc".Translate());
        }
    }

    static void DrawAirdrops(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        list.Section("PhobosAirdrop_Section".Translate());
        list.Check("PhobosAirdrop_SettingLandingRisk".Translate(), ref s.airdropLandingRisk, d.airdropLandingRisk, "PhobosAirdrop_SettingLandingRiskDesc".Translate());
        using (list.Needs(s.airdropLandingRisk, "PhobosAirdrop_SettingLandingRisk".Translate()))
        {
            list.Check("PhobosAirdrop_SettingPackerSkill".Translate(), ref s.airdropPackerSkill, d.airdropPackerSkill, "PhobosAirdrop_SettingPackerSkillDesc".Translate());
        }
        list.Check("PhobosAirdrop_SettingCrewInside".Translate(), ref s.airdropCrewInside, d.airdropCrewInside, "PhobosAirdrop_SettingCrewInsideDesc".Translate());
        list.Check("PhobosAirdrop_SettingLapes".Translate(), ref s.airdropLapes, d.airdropLapes, "PhobosAirdrop_SettingLapesDesc".Translate());
        list.Check("PhobosAirdrop_SettingStockAircraft".Translate(), ref s.stockAircraftAirdrop, d.stockAircraftAirdrop, "PhobosAirdrop_SettingStockAircraftDesc".Translate());
        if (ModsConfig.IsActive(AuthorDrops.PackageId))
        {
            list.Check("PhobosAirdrop_SettingAuthorDrops".Translate(), ref s.authorDropsOurRules, d.authorDropsOurRules, "PhobosAirdrop_SettingAuthorDropsDesc".Translate());
            list.Warning(s.authorDropsOurRules && !AuthorDrops.Hooked ? "PhobosAirdrop_SettingAuthorDropsChanged".Translate().ToString() : null);
        }
        list.Section("PhobosSling_Section".Translate());
        list.Check("PhobosSling_SettingHeat".Translate(), ref s.slingHeatDerating, d.slingHeatDerating, "PhobosSling_SettingHeatDesc".Translate());
        list.Check("PhobosSling_SettingCrew".Translate(), ref s.slingGroundCrew, d.slingGroundCrew, "PhobosSling_SettingCrewDesc".Translate());
        list.Check("PhobosSling_SettingWeather".Translate(), ref s.slingWeather, d.slingWeather, "PhobosSling_SettingWeatherDesc".Translate());
        list.Check("PhobosSling_SettingSlowFlight".Translate(), ref s.slingSlowFlight, d.slingSlowFlight, "PhobosSling_SettingSlowFlightDesc".Translate());
        list.Check("PhobosSling_SettingRelease".Translate(), ref s.slingRelease, d.slingRelease, "PhobosSling_SettingReleaseDesc".Translate());
        if (ModsConfig.IsActive(TransportHeliFlags.PackageId))
        {
            var choices = (VehicleSystemsSettings.OursOrTheirs[])System.Enum.GetValues(typeof(VehicleSystemsSettings.OursOrTheirs));
            list.Radio("PhobosVehicleSystems_SettingTransportHeliHook".Translate(), ref s.transportHeliHook, d.transportHeliHook, choices,
                x => ("PhobosVehicleSystems_TransportHeliHook" + x).Translate(), tip: "PhobosVehicleSystems_SettingTransportHeliHookDesc".Translate(), restart: true);
            list.Radio("PhobosVehicleSystems_SettingTransportHeliSearchlight".Translate(), ref s.transportHeliSearchlight, d.transportHeliSearchlight, choices,
                x => ("PhobosVehicleSystems_TransportHeliSearchlight" + x).Translate(), tip: "PhobosVehicleSystems_SettingTransportHeliSearchlightDesc".Translate(), restart: true);
        }
    }

    static void DrawDangers(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        list.Check("PhobosVehicleSystems_SettingTankExplosions".Translate(), ref s.tankExplosions, d.tankExplosions, "PhobosVehicleSystems_SettingTankExplosionsDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingAmmoCookOff".Translate(), ref s.ammoCookOff, d.ammoCookOff, "PhobosVehicleSystems_SettingAmmoCookOffDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingExhaustIndoors".Translate(), ref s.exhaustIndoors, d.exhaustIndoors, "PhobosVehicleSystems_SettingExhaustIndoorsDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingFireWearOthers".Translate(), ref s.fireWearOthers, d.fireWearOthers,
            "PhobosVehicleSystems_SettingFireWearOthersDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingFireWearUnderFireproof".Translate(), ref s.fireWearUnderFireproof, d.fireWearUnderFireproof,
            "PhobosVehicleSystems_SettingFireWearUnderFireproofDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingPlayerCrewsBailOut".Translate(), ref s.playerCrewsBailOut, d.playerCrewsBailOut,
            "PhobosVehicleSystems_SettingPlayerCrewsBailOutDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingTyresRelight".Translate(), ref s.tyresRelight, d.tyresRelight, "PhobosVehicleSystems_SettingTyresRelightDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingTyreBursts".Translate(), ref s.tyreBursts, d.tyreBursts, "PhobosVehicleSystems_SettingTyreBurstsDesc".Translate());
        if (ModsConfig.OdysseyActive)
            list.Check("PhobosDeckChains_Setting".Translate(), ref s.looseVehiclesSlide, d.looseVehiclesSlide, "PhobosDeckChains_SettingDesc".Translate());
        list.Section("PhobosVehicleSystems_SectionSpall".Translate());
        list.Check("PhobosVehicleSystems_SettingSpall".Translate(), ref s.spallInsideVehicles, d.spallInsideVehicles, "PhobosVehicleSystems_SettingSpallDesc".Translate());
        using (list.Needs(s.spallInsideVehicles, "PhobosVehicleSystems_SettingSpall".Translate()))
        {
            list.Check("PhobosVehicleSystems_SettingSpallOthers".Translate(), ref s.spallOnOtherVehicles, d.spallOnOtherVehicles, "PhobosVehicleSystems_SettingSpallOthersDesc".Translate());
            list.Check("PhobosVehicleSystems_SettingShockSpall".Translate(), ref s.shockSpall, d.shockSpall, "PhobosVehicleSystems_SettingShockSpallDesc".Translate());
        }
        list.Check("PhobosVehicleSystems_SettingGlass".Translate(), ref s.vehicleGlass, d.vehicleGlass, "PhobosVehicleSystems_SettingGlassDesc".Translate());
        using (list.Needs(s.vehicleGlass, "PhobosVehicleSystems_SettingGlass".Translate()))
        {
            list.Check("PhobosVehicleSystems_SettingGlassSplinters".Translate(), ref s.glassSplinters, d.glassSplinters, "PhobosVehicleSystems_SettingGlassSplintersDesc".Translate());
        }
        list.Section("PhobosVehicleSettings_SectionSubmarines".Translate());
        list.Check("PhobosVehicleSystems_SettingTrappedUnderIce".Translate(), ref s.trappedUnderIce, d.trappedUnderIce, "PhobosVehicleSystems_SettingTrappedUnderIceDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingHullsFlood".Translate(), ref s.hullsFlood, d.hullsFlood, "PhobosVehicleSystems_SettingHullsFloodDesc".Translate());
        list.Section("PhobosVehicleSettings_SectionOthers".Translate());
        list.Check("PhobosVehicleSystems_SettingRaidersFly".Translate(), ref s.raidersArriveByAir, d.raidersArriveByAir, "PhobosVehicleSystems_SettingRaidersFlyDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingEnemyFitSets".Translate(), ref s.enemyFitSets, d.enemyFitSets, "PhobosVehicleSystems_SettingEnemyFitSetsDesc".Translate());
    }

    static void DrawRepairs(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        list.Section("PhobosVehicleSystems_SectionRepairs".Translate());
        list.Check("PhobosVehicleSystems_SettingDestroyedParts".Translate(), ref s.destroyedPartsNeedSupplies, d.destroyedPartsNeedSupplies, "PhobosVehicleSystems_SettingDestroyedPartsDesc".Translate());
        using (list.Needs(s.destroyedPartsNeedSupplies, "PhobosVehicleSystems_SettingDestroyedParts".Translate()))
        {
            list.Slider("PhobosVehicleSystems_SettingWholePartShare".Translate(s.wholePartShare.ToStringPercent().Named("SHARE")), ref s.wholePartShare, d.wholePartShare, 0f, 1f,
                "PhobosVehicleSystems_SettingWholePartShareDesc".Translate());
            list.Slider("PhobosVehicleSystems_SettingOtherPartShare".Translate(s.otherPartShare.ToStringPercent().Named("SHARE")), ref s.otherPartShare, d.otherPartShare, 0f, 1f,
                "PhobosVehicleSystems_SettingOtherPartShareDesc".Translate());
        }
        list.Check("PhobosVehicleSystems_SettingFieldFixes".Translate(), ref s.fieldFixes, d.fieldFixes, "PhobosVehicleSystems_SettingFieldFixesDesc".Translate());
        list.Section("PhobosVehicleSettings_SectionService".Translate());
        list.Check("PhobosVehicleSystems_SettingLowOilService".Translate(), ref s.lowOilCallsService, d.lowOilCallsService, "PhobosVehicleSystems_SettingLowOilServiceDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingTurboFailureDamagesEngine".Translate(), ref s.turboFailureDamagesEngine, d.turboFailureDamagesEngine,
            "PhobosVehicleSystems_SettingTurboFailureDamagesEngineDesc".Translate());
        if (GameComponent_PhobosServiceKits.InGame)
        {
            // This colony's own choice, saved with it (S4): shown here for convenience, changed only through its service, never reset here.
            bool raw = GameComponent_PhobosServiceKits.RawAccepted;
            if (list.Check("PhobosVehicleSystems_SettingRawServices".Translate(), ref raw, null, "PhobosVehicleSystems_SettingRawServicesDesc".Translate()))
                GameComponent_PhobosServiceKits.SetRawAccepted(raw);
        }
        // Bay trips (Framework 0.201.0): the behaviour's own switch, and what sends a vehicle, as three choices (owner, 20 Nov 2026).
        list.Section("PhobosVehicleSettings_SectionBayTrips".Translate());
        list.Check("PhobosVehicleSettings_BayTrips".Translate(), ref s.bayTrips, d.bayTrips, "PhobosVehicleSettings_BayTripsDesc".Translate());
        using (list.Needs(s.bayTrips, "PhobosVehicleSettings_BayTrips".Translate()))
        {
            list.Radio("PhobosVehicleSettings_BayTripTrigger".Translate(), ref s.bayTripTrigger, d.bayTripTrigger,
                (Phobos.Framework.Rules.BayTripTrigger[])System.Enum.GetValues(typeof(Phobos.Framework.Rules.BayTripTrigger)),
                level => ("PhobosVehicleSettings_BayTripTrigger" + level).Translate(), level => ("PhobosVehicleSettings_BayTripTrigger" + level + "Desc").Translate(),
                "PhobosVehicleSettings_BayTripTriggerDesc".Translate());
            list.Check("PhobosVehicleSettings_BayTripTowing".Translate(), ref s.bayTripTowing, d.bayTripTowing, "PhobosVehicleSettings_BayTripTowingDesc".Translate());
            list.Check("PhobosVehicleSettings_BayTripPushing".Translate(), ref s.bayTripPushing, d.bayTripPushing, "PhobosVehicleSettings_BayTripPushingDesc".Translate());
        }
        list.Section("PhobosVehicleSettings_SectionFittings".Translate());
        list.Check("PhobosVehicleSystems_SettingTuningNeedsRig".Translate(), ref s.tuningNeedsRig, d.tuningNeedsRig, "PhobosVehicleSystems_SettingTuningNeedsRigDesc".Translate());
        using (list.Needs(s.tuningNeedsRig, "PhobosVehicleSystems_SettingTuningNeedsRig".Translate()))
        {
            list.Choice("PhobosVehicleSystems_SettingNoRigLength".Translate(), s.noRigLength, d.noRigLength, new[] { 0, 12, 16, 20, 30 }, NoRigLengthLabel,
                chosen => Settings.noRigLength = chosen, "PhobosVehicleSystems_SettingNoRigLengthDesc".Translate());
        }
        list.Check("PhobosVehicleSystems_SettingTankCompartments".Translate(), ref s.tankCompartmentsNeedUpgrades, d.tankCompartmentsNeedUpgrades, "PhobosVehicleSystems_SettingTankCompartmentsDesc".Translate());
        // What fitting and tuning cost (Framework 0.91.0): presets, not sliders (owner); a change re-prices work already waiting.
        list.Choice("PhobosVehicleSystems_SettingFitTime".Translate(), s.fitTimeFactor, d.fitTimeFactor, new[] { 0.25f, 0.5f, 1f, 2f }, FitTimeLabel,
            chosen => { Settings.fitTimeFactor = chosen; VehicleFittings.CostsChanged(); }, "PhobosVehicleSystems_SettingFitTimeDesc".Translate());
        list.Choice("PhobosVehicleSystems_SettingFitMaterials".Translate(), s.fitMaterialFactor, d.fitMaterialFactor, new[] { 0.4f, 1f, 1.5f }, FitMaterialLabel,
            chosen => { Settings.fitMaterialFactor = chosen; VehicleFittings.CostsChanged(); }, "PhobosVehicleSystems_SettingFitMaterialsDesc".Translate());
        if (list.Check("PhobosVehicleSystems_SettingFitByWeight".Translate(), ref s.fitCostScalesWithWeight, d.fitCostScalesWithWeight, "PhobosVehicleSystems_SettingFitByWeightDesc".Translate()))
            VehicleFittings.CostsChanged();
        // Many hands (the owner's rule and cards of 7 Dec 2026): how many may work on one vehicle job, by size, moved by this.
        list.Choice("PhobosVehicleSystems_SettingWorkersPerJob".Translate(), s.workersPerJobAdjust, d.workersPerJobAdjust, new[] { -2, -1, 0, 1, 2 }, WorkersLabel,
            chosen => { Settings.workersPerJobAdjust = chosen; VehicleWorkLimits.Apply(); }, "PhobosVehicleSystems_SettingWorkersPerJobDesc".Translate());
    }

    static void DrawCrews(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        list.Section("PhobosVehicleSettings_SectionCabs".Translate());
        list.Check("PhobosVehicleSystems_SettingCabMoods".Translate(), ref s.cabMoods, d.cabMoods, "PhobosVehicleSystems_SettingCabMoodsDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingClimateAll".Translate(), ref s.climateControlAll, d.climateControlAll, "PhobosVehicleSystems_SettingClimateAllDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingVehicleCabins".Translate(), ref s.vehicleCabins, d.vehicleCabins, "PhobosVehicleSystems_SettingVehicleCabinsDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingHotboxing".Translate(), ref s.hotboxing, d.hotboxing, "PhobosVehicleSystems_SettingHotboxingDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingParkedVehicleUse".Translate(), ref s.parkedVehicleUse, d.parkedVehicleUse, "PhobosVehicleSystems_SettingParkedVehicleUseDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingVisitorsFlattenBattery".Translate(), ref s.visitorsFlattenBattery, d.visitorsFlattenBattery, "PhobosVehicleSystems_SettingVisitorsFlattenBatteryDesc".Translate());
        list.Section("PhobosVehicleSettings_SectionCamps".Translate());
        list.Check("PhobosVehicleSystems_SettingNightHeater".Translate(), ref s.nightHeater, d.nightHeater, "PhobosVehicleSystems_SettingNightHeaterDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingHouseBatteryFreezes".Translate(), ref s.houseBatteryFreezes, d.houseBatteryFreezes, "PhobosVehicleSystems_SettingHouseBatteryFreezesDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingHouseBatteryWear".Translate(), ref s.houseBatteryWear, d.houseBatteryWear, "PhobosVehicleSystems_SettingHouseBatteryWearDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingCaravanCooking".Translate(), ref s.caravanCooking, d.caravanCooking, "PhobosVehicleSystems_SettingCaravanCookingDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingTrailerWasteDump".Translate(), ref s.trailerWasteDump, d.trailerWasteDump, "PhobosVehicleSystems_SettingTrailerWasteDumpDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingDriveThroughNight".Translate(), ref s.driveThroughNight, d.driveThroughNight, "PhobosVehicleSystems_SettingDriveThroughNightDesc".Translate());
        // Work on the road, third round (Framework 0.322.0; docs/development/vehicle-road-work.md): EM44, EM42 and EM35.
        list.Check("PhobosVehicleSystems_SettingAmbushChoices".Translate(), ref s.ambushChoices, d.ambushChoices, "PhobosVehicleSystems_SettingAmbushChoicesDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingTrailerFaults".Translate(), ref s.trailerFaults, d.trailerFaults, "PhobosVehicleSystems_SettingTrailerFaultsDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingTestHoleInsects".Translate(), ref s.testHoleInsects, d.testHoleInsects, "PhobosVehicleSystems_SettingTestHoleInsectsDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingBogging".Translate(), ref s.bogging, d.bogging, "PhobosVehicleSystems_SettingBoggingDesc".Translate());
        // Framework 0.335.0 (EM21(d)): the litter collects downed enemies as prisoners.
        list.Check("PhobosVehicleSystems_SettingLitterCollectsEnemies".Translate(), ref s.litterCollectsEnemies, d.litterCollectsEnemies,
            "PhobosVehicleSystems_SettingLitterCollectsEnemiesDesc".Translate());
        list.Section("PhobosVehicleSettings_SectionLeftBehind".Translate());
        list.SliderInt("PhobosVehicleSystems_SettingParkedWarning".Translate(s.parkedWarningDays.Named("DAYS")), ref s.parkedWarningDays, d.parkedWarningDays, 0, 14,
            "PhobosVehicleSettings_ParkedWarningDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingHullsStay".Translate(), ref s.hullsStay, d.hullsStay, "PhobosVehicleSystems_SettingHullsStayDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingLostConvoysStay".Translate(), ref s.lostConvoysStay, d.lostConvoysStay, "PhobosVehicleSystems_SettingLostConvoysStayDesc".Translate());
        // Depots (Framework 0.200.0; docs/development/vehicle-depots.md): what time does to fuel left out, each pressure its own setting.
        list.Section("PhobosDepot_SettingsSection".Translate());
        list.Check("PhobosDepot_SettingWeather".Translate(), ref s.depotWeather, d.depotWeather, "PhobosDepot_SettingWeatherDesc".Translate());
        list.Check("PhobosDepot_SettingFuelAgeing".Translate(), ref s.depotFuelAgeing, d.depotFuelAgeing, "PhobosDepot_SettingFuelAgeingDesc".Translate());
        list.Check("PhobosDepot_SettingHostile".Translate(), ref s.depotHostileNeighbours, d.depotHostileNeighbours, "PhobosDepot_SettingHostileDesc".Translate());
    }

    static void DrawRemote(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        // The remote control of vehicles (Framework 0.278.0; docs/development/autonomous-vehicles.md): a vehicle with no crew, driven from afar.
        list.Section("PhobosVehicleSettings_SectionRemote".Translate());
        list.Check("PhobosVehicleSystems_SettingRemoteControl".Translate(), ref s.remoteControl, d.remoteControl, "PhobosVehicleSystems_SettingRemoteControlDesc".Translate());
        using (list.Needs(s.remoteControl, "PhobosVehicleSystems_SettingRemoteControl".Translate()))
        {
            list.Check("PhobosVehicleSystems_SettingRemoteKeepToCover".Translate(), ref s.remoteKeepToCover, d.remoteKeepToCover, "PhobosVehicleSystems_SettingRemoteKeepToCoverDesc".Translate());
            // Framework 0.280.0 (step 6): remote guns, high risk, so off by default (the owner's card of 24 Nov 2026).
            list.Check("PhobosVehicleSystems_SettingRemoteGunsFireAlone".Translate(), ref s.remoteGunsFireAlone, d.remoteGunsFireAlone, "PhobosVehicleSystems_SettingRemoteGunsFireAloneDesc".Translate());
            // Framework 0.281.0 (step 7a): the route level, moderate risk, so on by default.
            list.Check("PhobosVehicleSystems_SettingRouteControl".Translate(), ref s.routeControl, d.routeControl, "PhobosVehicleSystems_SettingRouteControlDesc".Translate());
        }
        // Framework 0.329.0: crewless supply runs and radio reach (the owner's card of 26 Nov 2026: settings for each player's style).
        list.Radio("PhobosVehicleSettings_SupplyRunRadio".Translate(), ref s.supplyRunRadio, d.supplyRunRadio,
            (SupplyRunRadio[])System.Enum.GetValues(typeof(SupplyRunRadio)), mode => ("PhobosVehicleSettings_SupplyRunRadio" + mode).Translate(),
            mode => ("PhobosVehicleSettings_SupplyRunRadio" + mode + "Desc").Translate(), "PhobosVehicleSettings_SupplyRunRadioDesc".Translate());
        list.Radio("PhobosVehicleSettings_SupplyRunLostLink".Translate(), ref s.supplyRunLostLink, d.supplyRunLostLink,
            (SupplyRunLostLink[])System.Enum.GetValues(typeof(SupplyRunLostLink)), mode => ("PhobosVehicleSettings_SupplyRunLostLink" + mode).Translate(),
            mode => ("PhobosVehicleSettings_SupplyRunLostLink" + mode + "Desc").Translate(), "PhobosVehicleSettings_SupplyRunLostLinkDesc".Translate());
        // UA4 (Framework 0.545.0): a crewless aircraft's control link, and its loiter when the link is lost.
        list.Check("PhobosVehicleSettings_CrewlessFlightLink".Translate(), ref s.crewlessFlightLink, d.crewlessFlightLink, "PhobosVehicleSettings_CrewlessFlightLinkDesc".Translate());
        using (list.Needs(s.crewlessFlightLink, "PhobosVehicleSettings_CrewlessFlightLink".Translate()))
        {
            list.Radio("PhobosVehicleSettings_CrewlessLoiter".Translate(), ref s.crewlessLoiterHours, d.crewlessLoiterHours, VehicleSystemsSettings.CrewlessLoiterChoices,
                hours => "PhobosVehicleSettings_CrewlessLoiterOption".Translate(hours.ToString("0.#").Named("HOURS")), null, "PhobosVehicleSettings_CrewlessLoiterDesc".Translate());
        }
        // Framework 0.282.0 (step 7b): the mechanitor level; shown only with Biotech, which it needs.
        if (ModsConfig.BiotechActive) list.Check("PhobosVehicleSystems_SettingMechControl".Translate(), ref s.mechControl, d.mechControl, "PhobosVehicleSystems_SettingMechControlDesc".Translate());
        // Contracts (Framework 0.308.0; docs/development/vehicle-contracts.md): the owner's card of 26 Nov 2026 asked for a slider; it
        // moves in quarters of the game's trade request rate, so it always lands on a round figure.
        list.Section("PhobosVehicleSettings_SectionContracts".Translate());
        string share = s.contractFrequency <= 0f ? "PhobosVehicleSystems_ContractNever".Translate().Resolve() : s.contractFrequency.ToStringPercent();
        if (list.Slider("PhobosVehicleSystems_SettingContractFrequency".Translate(share.Named("SHARE")), ref s.contractFrequency, d.contractFrequency, 0f,
                VehicleSystemsSettings.ContractFrequencyMost, "PhobosVehicleSystems_SettingContractFrequencyDesc".Translate(),
                value => Phobos.Framework.Rules.ContractRule.Frequency(value, VehicleSystemsSettings.ContractFrequencyMost)))
            Contracts.ApplyFrequency();
        using (list.Needs(s.contractFrequency > 0f, "PhobosVehicleSettings_SectionContracts".Translate()))
        {
            // Framework 0.311.0: the owner's card of 26 Nov 2026 asked for its own setting; high risk to people, so off by default.
            list.Check("PhobosVehicleSystems_SettingContractSiteDanger".Translate(), ref s.contractSiteDanger, d.contractSiteDanger,
                "PhobosVehicleSystems_SettingContractSiteDangerDesc".Translate());
        }
    }

    static void DrawDisplay(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        SettingsUi.DisplayModeRow(list, ref s.displayMode);
        list.Check("PhobosVehicleSystems_SettingKeepVfHealthTab".Translate(), ref s.keepVehicleFrameworkHealthTab, d.keepVehicleFrameworkHealthTab,
            "PhobosVehicleSystems_SettingKeepVfHealthTabDesc".Translate(), restart: true);
        list.Check("PhobosVehicleSystems_SettingFleetButton".Translate(), ref s.fleetBoardButton, d.fleetBoardButton, "PhobosVehicleSystems_SettingFleetButtonDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingSchematicFlowMarks".Translate(), ref s.schematicFlowMarks, d.schematicFlowMarks,
            "PhobosVehicleSystems_SettingSchematicFlowMarksDesc".Translate());
        list.Section("PhobosFramework_SectionSound".Translate());
        list.Check("PhobosFramework_SettingSystemSoundsOnOtherVehicles".Translate(), ref FrameworkMod.Settings.systemSoundsOnOtherVehicles,
            FrameworkDefaults.systemSoundsOnOtherVehicles, "PhobosFramework_SettingSystemSoundsOnOtherVehiclesDesc".Translate());
        // The vehicle message level (Framework 0.186.0): only messages nobody asked for; replies and letters always show.
        list.Section("PhobosVehicleSettings_SectionMessages".Translate());
        list.Radio("PhobosVehicleSettings_MessageLevel".Translate(), ref s.messageLevel, d.messageLevel,
            (MessageLevel[])System.Enum.GetValues(typeof(MessageLevel)), level => ("PhobosVehicleSettings_MessageLevel" + level).Translate(),
            level => ("PhobosVehicleSettings_MessageLevel" + level + "Desc").Translate(), "PhobosVehicleSettings_MessageLevelDesc".Translate());
        // Stories (Framework 0.181.0; docs/development/vehicle-emergent-play.md): what a vehicle's life leaves for the player to read.
        list.Section("PhobosVehicleSystems_SectionStories".Translate());
        list.Check("PhobosVehicleSystems_SettingTripLetters".Translate(), ref s.tripLetters, d.tripLetters, "PhobosVehicleSystems_SettingTripLettersDesc".Translate());
    }

    static void DrawSteamElectric(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        list.Section("PhobosVehicleSystems_SectionSteam".Translate());
        list.Check("PhobosVehicleSystems_SettingRealisticFeedWater".Translate(), ref s.realisticFeedWater, d.realisticFeedWater, "PhobosVehicleSystems_SettingRealisticFeedWaterDesc".Translate());
        list.Check("PhobosVehicleSystems_SettingBoilerExplosions".Translate(), ref s.boilerExplosions, d.boilerExplosions, "PhobosVehicleSystems_SettingBoilerExplosionsDesc".Translate());
        list.Warning(s.boilerExplosions ? "PhobosVehicleSystems_BoilerExplosionsWarning".Translate().ToString() : null);
        list.Section("PhobosVehicleSystems_SectionElectric".Translate());
        list.Check("PhobosVehicleSystems_SettingBatteryFires".Translate(), ref s.batteryFires, d.batteryFires, "PhobosVehicleSystems_SettingBatteryFiresDesc".Translate());
        list.Warning(s.batteryFires ? "PhobosVehicleSystems_BatteryFiresWarning".Translate().ToString() : null);
        list.Check("PhobosVehicleSystems_SettingElectricLightning".Translate(), ref s.electricLightning, d.electricLightning,
            "PhobosVehicleSystems_SettingElectricLightningDesc".Translate(), restart: true);
    }

    /// <summary>The command bar (Framework 0.1035.0; the owner's settings card of 31 Dec 2026: "One choice per group, plus pins").</summary>
    static void DrawCommandBar(SettingsList list)
    {
        VehicleSystemsSettings s = Settings, d = Defaults;
        list.Radio("PhobosVehicleSettings_BarSwitches".Translate(), ref s.barSwitches, d.barSwitches,
            (Phobos.Framework.Vehicles.Rules.SwitchesShown[])System.Enum.GetValues(typeof(Phobos.Framework.Vehicles.Rules.SwitchesShown)),
            shown => ("PhobosVehicleSettings_BarSwitches" + shown).Translate(), shown => ("PhobosVehicleSettings_BarSwitches" + shown + "Desc").Translate(),
            "PhobosVehicleSettings_BarSwitchesDesc".Translate());
        list.Section("PhobosVehicleSettings_SectionBarTiles".Translate());
        list.Note("PhobosVehicleSettings_BarTilesNote".Translate());
        foreach (PhobosBarFamilyDef family in DefDatabase<PhobosBarFamilyDef>.AllDefsListForReading.Where(static f => !f.switches).OrderBy(static f => f.order))
        {
            bool folds = !s.barFamiliesOff.Contains(family.defName);
            if (list.Check("PhobosVehicleSettings_BarTile".Translate(family.LabelCap.Named("FAMILY")), ref folds, true, family.description)) Toggle(s.barFamiliesOff, family.defName, folds);
        }
        list.Section("PhobosVehicleSettings_SectionBarOwn".Translate());
        list.Note("PhobosVehicleSettings_BarPinsNote".Translate(s.barPins.Count.Named("COUNT")));
        if (list.Button("PhobosVehicleSettings_BarPinsClear".Translate(), "PhobosVehicleSettings_BarPinsClearDesc".Translate(), s.barPins.Count > 0)) s.barPins.Clear();
        list.Note("PhobosVehicleSettings_BarPresetsNote".Translate(s.barPresets.Count.Named("COUNT")));
    }

    static void DrawRemoving(SettingsList list)
    {
        list.Note("PhobosVehicleSystems_RemoveExplain".Translate());
        if (VehicleSystems.Swept) list.Warning("PhobosVehicleSystems_RemoveDone".Translate().ToString());
        else if (Current.Game != null && list.Button("PhobosVehicleSystems_RemoveButton".Translate()))
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosVehicleSystems_RemoveConfirm".Translate(), Sweep, destructive: true));
    }

    static string NoRigLengthLabel(int length) => length <= 0
        ? "PhobosVehicleSystems_NoRigLengthOff".Translate().Resolve()
        : "PhobosVehicleSystems_NoRigLengthCells".Translate(length.Named("CELLS")).Resolve();

    static string FitTimeLabel(float factor) => factor switch
    {
        <= 0.25f => "PhobosVehicleSystems_FitTimeQuick".Translate().Resolve(),
        <= 0.5f => "PhobosVehicleSystems_FitTimeShorter".Translate().Resolve(),
        <= 1f => "PhobosVehicleSystems_FitTimeStandard".Translate().Resolve(),
        _ => "PhobosVehicleSystems_FitTimeLong".Translate().Resolve(),
    };

    static string WorkersLabel(int adjust) => adjust switch
    {
        <= -2 => "PhobosVehicleSystems_WorkersTwoFewer".Translate().Resolve(),
        -1 => "PhobosVehicleSystems_WorkersOneFewer".Translate().Resolve(),
        0 => "PhobosVehicleSystems_WorkersBySize".Translate().Resolve(),
        1 => "PhobosVehicleSystems_WorkersOneMore".Translate().Resolve(),
        _ => "PhobosVehicleSystems_WorkersTwoMore".Translate().Resolve(),
    };

    static string FitMaterialLabel(float factor) => factor switch
    {
        <= 0.4f => "PhobosVehicleSystems_FitMaterialsLight".Translate().Resolve(),
        <= 1f => "PhobosVehicleSystems_FitMaterialsStandard".Translate().Resolve(),
        _ => "PhobosVehicleSystems_FitMaterialsHeavy".Translate().Resolve(),
    };

    static void Sweep()
    {
        int changed = VehicleSystems.Sweep();
        Messages.Message("PhobosVehicleSystems_RemoveResult".Translate(changed.Named("COUNT")), MessageTypeDefOf.TaskCompletion, historical: false);
        // Dry docks (Framework 0.773.0): a flooded dock's water is a terrain that goes with D'thorga Vehicles, and a save still holding it would
        // log an error and load soil over the dock floor in its place, so every dock is drained at once.
        int docks = DryDocks.DrainAll();
        if (docks > 0)
            Messages.Message("PhobosVehicleSystems_RemoveDocks".Translate(docks.Named("COUNT")), MessageTypeDefOf.TaskCompletion, historical: false);
    }

    static void Toggle(List<string> off, string key, bool on)
    {
        if (on) off.Remove(key);
        else if (!off.Contains(key)) off.Add(key);
    }
}

/// <summary>The service's own button icons, with a visible fallback of ours if a path is wrong (never the game's red X).</summary>
[StaticConstructorOnStartup]
public static class SystemIcons
{
    public static readonly Texture2D Service = Load("Phobos/VehicleSystems/Service");
    public static readonly Texture2D Switch = Load("Phobos/VehicleSystems/Switch");
    public static readonly Texture2D Fittings = Load("Phobos/VehicleSystems/Fittings");
    /// <summary>The intake separator's switch (Framework 0.365.0), drawn by script (scripts/art/draw_separator_icon.py).</summary>
    public static readonly Texture2D IntakeSeparator = Load("Phobos/VehicleSystems/IntakeSeparator");
    /// <summary>The systems schematic's button (Framework 0.363.0), drawn by script (scripts/art/draw_schematic_icon.py).</summary>
    public static readonly Texture2D Schematic = Load("Phobos/VehicleSystems/Schematic");
    /// <summary>The quiet switch (UA9, Framework 0.570.0), drawn by script (scripts/art/draw_emission_control_icon.py).</summary>
    public static readonly Texture2D EmissionControl = Load("Phobos/VehicleSystems/EmissionControl");
    static readonly Dictionary<string, Texture2D> byPath = new();

    static Texture2D Load(string path) => ContentFinder<Texture2D>.Get(path, reportFailure: false) ?? BaseContent.WhiteTex;

    /// <summary>A picture if it exists, else null, for what falls back to words instead of an icon.</summary>
    public static Texture2D? IfExists(string? path) => path.NullOrEmpty() ? null : ContentFinder<Texture2D>.Get(path, reportFailure: false);

    static readonly Dictionary<string, Texture2D?> ifExists = new();

    /// <summary><see cref="IfExists"/>, looked up once per path: for pictures drawn every frame.</summary>
    public static Texture2D? IfExistsCached(string? path)
    {
        if (path.NullOrEmpty()) return null;
        if (!ifExists.TryGetValue(path!, out Texture2D? texture)) ifExists[path!] = texture = IfExists(path);
        return texture;
    }

    public static Texture2D For(string? path)
    {
        if (path.NullOrEmpty()) return Switch;
        if (!byPath.TryGetValue(path!, out Texture2D? texture))
        {
            texture = ContentFinder<Texture2D>.Get(path, reportFailure: false) ?? Switch;
            byPath[path!] = texture;
        }
        return texture;
    }
}
