using System.Collections.Generic;
using Phobos.Framework.Defs;
using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Air combat (Framework 0.119.0; owner, 13 and 17 Nov 2026; docs/development/air-defence-tie-ins.md, AD2, AD3 and AD7, and
/// docs/development/vehicle-avionics.md, A12, A14 and A16): what another mod's air defence does to our aircraft, and what their warning
/// receivers, countermeasures and oxygen do about it. The first loaded instance wins; another mod may patch it in XML. Every figure is authored
/// unless it names the owner.
/// </summary>
public class PhobosAirCombatRulesDef : PhobosRulesDef
{
    // ---- Rough landings and the autopilot (avionics A3, A4; aircraft service-life upgrades) ----

    /// <summary>The chance a landing goes hard when the crew cannot see to land (poor visibility, instruments out) or the controls are poor.</summary>
    public float roughLandingChance = 0.4f;
    /// <summary>Flight control below this makes a landing risky, whatever the weather (A8's "below half").</summary>
    public float roughLandingControlBelow = 0.5f;
    /// <summary>A working autopilot's factor on that chance (A3: halved).</summary>
    public float autopilotRoughLandingFactor = 0.5f;
    /// <summary>The share of the landing gear's full health a hard landing takes (through the hard-landing wear, never below one health).</summary>
    public float roughLandingWear = 0.3f;

    // ---- Aiming (avionics A10, A11; aircraft service-life upgrades) ----

    /// <summary>Accuracy with only a basic sight (A10's "degraded": misses ×1.25).</summary>
    public float aimBasicSight = 0.8f;
    /// <summary>Accuracy with the sight out or none (A10: misses ×1.5).</summary>
    public float aimNoSight = 0.667f;
    /// <summary>Accuracy at night without a night sight, and in bad weather without a radar (A11: ×0.7).</summary>
    public float aimBlind = 0.7f;
    /// <summary>The share of the weather's loss a working radar gives back (A11: half).</summary>
    public float radarGivesBack = 0.5f;
    /// <summary>The sky's light below which it is night to an aimer (authored; the game's own darkness for a person's sight is about this).</summary>
    public float aimDarkBelowGlow = 0.3f;

    // ---- A hit in flight (AD3) ----

    /// <summary>The damage one interceptor's hit does to an aircraft in flight, shared out over this many hits where its own hit areas put them.</summary>
    public float interceptDamage = 60f;
    public int interceptHits = 4;
    public float interceptArmourPenetration = 0.5f;
    public DamageDef? interceptDamageDef;
    /// <summary>An aircraft whose body integrity falls below this share has an airframe that has failed: it comes down.</summary>
    public float airframeFailsBelow = 0.2f;

    // ---- Tracks: how an aircraft in flight looks (AD3) ----

    /// <summary>An aircraft climbs to its cruise over this many tiles after take-off and comes down over as many before it lands.</summary>
    public float climbTiles = 1.5f;

    // ---- The warning receiver (AD2) ----

    /// <summary>A warning of one kind about one aircraft is not repeated within this many hours.</summary>
    public float warningCooldownHours = 1f;

    /// <summary>The weakest radar pulse the warning receiver hears, in dBm, and its antennas' gain, in dBi (slice 23 of the 6 Dec 2026
    /// round, FDP3): the one-way sum for a radar aboard another faction's aircraft (<c>RadarRule.HeardRangeMetres</c>). Authored.</summary>
    public float warningReceiverFloorDbm = -60f;
    public float warningReceiverGainDbi = 0f;

    /// <summary>Inside a jamming field the receiver still hears a radar or launcher within this many times the jammer's distance (slice 26 of
    /// the 6 Dec 2026 round, FDP6; <c>BurnThroughRule.HeardRange</c>). Authored.</summary>
    public float warningReceiverBurnThrough = 3f;

    // ---- Countermeasures (A16) ----

    /// <summary>The cartridges the dispensers fire; loaded into their magazine (Framework 0.180.0; cargo before).</summary>
    public ThingDef? cartridgeDef;
    /// <summary>
    /// A salvo is a programme (Framework 0.479.0; docs/development/aircraft-countermeasures.md): one cartridge is one flare or one chaff
    /// bundle, released evenly over the programme's seconds. The short programme is most aircraft's; the long one a big transport's
    /// (its avionics' <c>longProgramme</c>). <see cref="programmeFlareShare"/> of each are flares, the rest chaff, at least one of each.
    /// </summary>
    public int shortProgrammeCartridges = 4;
    public float shortProgrammeSeconds = 1f;
    public int longProgrammeCartridges = 8;
    public float longProgrammeSeconds = 2f;
    public float programmeFlareShare = 0.75f;
    /// <summary>Aircraft whose salvo is the long programme, by vehicle defName (names, so an aircraft from a mod not loaded is no error); a
    /// loadout's avionics may say so too (<c>longProgramme</c>).</summary>
    public List<string> longProgrammeVehicles = new();
    /// <summary>How many cartridges a magazine must be short before a hauler walks out to top it up (Framework 0.180.0). An order by hand
    /// ignores it.</summary>
    public int magazineLeastLoad = 10;
    /// <summary>The share of its magazine another faction's aircraft arrives with, picked once per aircraft between these (Framework
    /// 0.180.0; owner, 20 Nov 2026: "partly full"). Rounded down to whole salvos.</summary>
    public float otherFactionsFillMin = 0.25f;
    public float otherFactionsFillMax = 0.75f;
    /// <summary>On the world map: the factor on an air defence's chance to hit, fired on the receiver's cue and fired late, by eye, without it.</summary>
    public float hitChanceFactorCued = 0.6f;
    public float hitChanceFactorLate = 0.85f;
    /// <summary>On the world map: the factor on the time a fire-control radar needs to lock on, with chaff fired on the receiver's cue.</summary>
    public float lockTimeFactorCued = 1.5f;
    /// <summary>The self-protection jamming pod (Framework 0.226.0; docs/development/ea6b-prowler.md, step 3; all authored): on a map, the
    /// chance an automated turret's shot at the aircraft misses; on the world map, the factors on an air defence's chance to hit and on its
    /// radar's lock-on time.</summary>
    public float ecmPodMissChance = 0.3f;
    public float ecmPodHitChanceFactor = 0.8f;
    public float ecmPodLockTimeFactor = 1.4f;
    /// <summary>On a map (the Harrier's button): the dodge chance a salvo adds. Since Framework 0.482.0 (ACM12) it lasts while the salvo's
    /// flares are in the air (its programme and a flare's burn), and <see cref="mapSalvoTicks"/> is no longer read.</summary>
    public float mapSalvoEvasionBonus = 0.25f;
    public int mapSalvoTicks = 600;

    // ---- Luring (slice 12 of the 6 Dec 2026 round; ACM9 to ACM13, LureRule) ----

    /// <summary>The chance each flare lures a heat seeker, and each chaff bundle a radar-guided one, in a salvo fired on a warning receiver's
    /// cue; fired late, by eye, the chance is multiplied by <see cref="lureLateFactor"/>. Authored.</summary>
    public float lurePerFlare = 0.35f;
    public float lurePerChaff = 0.3f;
    public float lureLateFactor = 0.5f;
    /// <summary>The chance each flare draws an unguided rocket instead (ACM12). Authored.</summary>
    public float rocketLurePerFlare = 0.15f;
    /// <summary>On the world map, how long after a salvo a missile arriving is still met by it, in ticks (a missile in flight takes a while to
    /// reach its aircraft there). Authored.</summary>
    public int worldLureTicks = 2500;
    /// <summary>The chance a flare that reaches dry ground starts a fire there, with the setting on (ACM18). Authored.</summary>
    public float flareFireChance = 0.1f;

    // ---- Evasion (A12) ----

    /// <summary>The factor on the Harrier's dodge chance with its warning receiver out: the crew sees the shot late.</summary>
    public float noWarningEvasionFactor = 0.75f;
    /// <summary>No dodge chance goes above this, however many salvos are fired.</summary>
    public float evasionCap = 0.85f;

    // ---- Hypoxia (A14; the player's setting, off by default) ----

    /// <summary>The condition a crew gets when its oxygen fails at height, and its severity.</summary>
    public HediffDef? hypoxiaHediff;
    public float hypoxiaSeverity = 0.5f;
}
