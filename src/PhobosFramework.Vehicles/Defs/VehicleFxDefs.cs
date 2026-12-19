using Phobos.Framework.Defs;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

// FxTint and FxSpot, and the colours of a fault's signs by tint, moved into the core with Framework 0.784.0 (src/PhobosFramework/Machines/
// MachineSignals.cs, PhobosMachineFxRulesDef), keeping their names, so a building's signs share them.

/// <summary>
/// The figures and colours of vehicles' visual effects (Framework 0.321.0; docs/development/vehicle-effects.md; the owner's cards of 26 Nov
/// 2026). Every figure is authored, a look to tune by eye; the colours are the smoke chemistry's (blue oil, black fuel, white water).
/// </summary>
public class PhobosVehicleFxRulesDef : PhobosRulesDef
{
    public static PhobosVehicleFxRulesDef Rules => Current<PhobosVehicleFxRulesDef>();

    /// <summary>The share of what moving vehicles throw up drawn at the Light setting; a fault's own sign is never thinned.</summary>
    public float lightShare = 0.4f;

    /// <summary>Exhaust: nothing at or below the idle load; <see cref="exhaustCruisePerHour"/> from a light load, rising to
    /// <see cref="exhaustHardPerHour"/> at full load. A diesel's is darker than a petrol's, and a cold engine's white in cold air.</summary>
    public float exhaustIdleLoad = 0.15f;
    public float exhaustCruisePerHour = 25f;
    public float exhaustHardPerHour = 260f;
    public Color exhaustDiesel = new(0.3f, 0.3f, 0.3f, 0.45f);
    public Color exhaustPetrol = new(0.75f, 0.75f, 0.75f, 0.2f);
    /// <summary>A cold engine's exhaust shows white below this air temperature, until its coolant passes <see cref="exhaustWarmCoolant"/>.</summary>
    public float exhaustCondensesBelow = 5f;
    public float exhaustWarmCoolant = 50f;

    /// <summary>What the wheels throw up, an hour at <see cref="groundFullSpeed"/> cells a second and above, scaled by the place's dust.</summary>
    public float groundPerHour = 320f;
    public float groundFullSpeed = 4f;
    /// <summary>Slower than this, cells a second, nothing is thrown up.</summary>
    public float groundMinSpeed = 0.3f;
    /// <summary>Snow deeper than this shows as spray and white ruts.</summary>
    public float snowFromDepth = 0.15f;
    /// <summary>Ground wetter than this is mud.</summary>
    public float mudFromWetness = 0.5f;
    public Color dust = new(0.72f, 0.62f, 0.46f, 0.6f);
    public Color sand = new(0.86f, 0.78f, 0.58f, 0.6f);
    public Color mud = new(0.33f, 0.25f, 0.17f, 0.85f);
    public Color snow = new(1f, 1f, 1f, 0.85f);

    /// <summary>Ruts: a pair every <see cref="rutEveryCells"/> cells on soft ground or snow, lasting <see cref="rutSeconds"/> seconds before
    /// they fade (<see cref="rutSecondsLight"/> at the Light setting).</summary>
    public float rutEveryCells = 0.6f;
    public float rutSeconds = 40f;
    public float rutSecondsLight = 15f;
    public float rutWidth = 0.3f;
    public Color rutSoil = new(0.25f, 0.2f, 0.15f, 0.35f);
    public Color rutSnow = new(0.55f, 0.6f, 0.72f, 0.4f);

    /// <summary>Rotor downwash: puffs an hour at full strength, reaching the ground up to <see cref="downwashReachMetres"/> below the rotor.</summary>
    public float downwashPerHour = 900f;
    public float downwashReachMetres = 30f;

    /// <summary>A rough landing's burst of tyre smoke and dust.</summary>
    public int touchdownPuffs = 10;

    // ---- Slice 3 (Framework 0.326.0): lamps, heat shimmer, flares ----

    /// <summary>Brake lamps: lit while a land vehicle that was moving at <see cref="groundMinSpeed"/> or more loses
    /// <see cref="brakeDropShare"/> of its speed between looks (stopping included), and held <see cref="brakeHoldSeconds"/> after; drawn at
    /// full brightness and <see cref="brakeGlowScale"/> times the lamp's size.</summary>
    public float brakeDropShare = 0.25f;
    public float brakeHoldSeconds = 1.2f;
    public float brakeGlowScale = 1.4f;

    /// <summary>Heat shimmer behind a running turbine or jet: an hour's shimmers per engine at full output, a third of that at idle.</summary>
    public float shimmerPerHour = 900f;
    public float shimmerIdleShare = 0.35f;
    public float shimmerScale = 1.1f;
    /// <summary>Where the jet pipe is, as a share of half the drawn length ahead of the middle (behind, negative): a jet's at its tail, a
    /// turboshaft's (a helicopter, the Osprey's nacelles, a turbine truck) a little behind the middle, thrusters at the back.</summary>
    public float shimmerTurbofanForward = -0.85f;
    public float shimmerTurboshaftForward = -0.2f;
    public float shimmerThrusterForward = -0.75f;
    /// <summary>How far out across the drawn width the outermost engine of several sits, as a share of half the width.</summary>
    public float shimmerSpreadShare = 0.5f;

    /// <summary>
    /// A salvo's flares (Framework 0.479.0; ACM1 to ACM7 in docs/development/aircraft-countermeasures.md): thrown out to both sides at
    /// <see cref="flareSpeed"/> cells a second, keeping <see cref="flareCarryShare"/> of the aircraft's speed, slowed by the air
    /// (<see cref="flareDragSeconds"/>), falling from the aircraft's drawn height over <see cref="flareFallSeconds"/>, burning
    /// <see cref="flareSeconds"/> seconds: a white-hot core on a warm halo, shrinking to <see cref="flareLeastSize"/> of its size, with a trail of
    /// white smoke and a light on the ground beneath (<see cref="flareLightRadius"/> cells). The number of flares is the salvo's programme
    /// (the air combat rules).
    /// </summary>
    public float flareSeconds = 5f;
    public float flareFallSeconds = 5f;
    public float flareSpeed = 3f;
    public float flareCarryShare = 0.7f;
    public float flareDragSeconds = 1.2f;
    public float flareCoreSize = 0.45f;
    public float flareSize = 2f;
    public float flareLeastSize = 0.4f;
    public Color flareCore = new(1f, 1f, 1f, 1f);
    public Color flareGlow = new(1f, 0.82f, 0.55f, 0.9f);
    public Color flareSmoke = new(1f, 1f, 1f, 0.55f);
    public float flareSmokeSize = 0.7f;
    public float flareLightRadius = 7f;
    public Color flareLight = new(1f, 0.9f, 0.75f, 1f);
    /// <summary>The pop of each cartridge as it leaves, and how loud as a share of the sound's own; none when unset.</summary>
    public SoundDef? flarePop;
    public float flarePopVolume = 0.6f;
    /// <summary>A salvo's falling flares, when the aircraft flies on another mod's flight and its height cannot be read: cells to the ground at
    /// full climb.</summary>
    public float flareFallCells = 6f;
    /// <summary>A chaff bundle's cloud: blooms over <see cref="chaffBloomSeconds"/> to <see cref="chaffWidth"/> cells, then hangs, spreading
    /// thinner, for <see cref="chaffSeconds"/>, drifting on the wind at <see cref="chaffDrift"/> cells a second.</summary>
    public float chaffSeconds = 8f;
    public float chaffBloomSeconds = 1f;
    public float chaffWidth = 3f;
    public float chaffDrift = 0.4f;
    public Color chaff = new(0.85f, 0.88f, 0.95f, 0.9f);

    // ---- More effects, slice fx-s4 (Framework 0.808.0; docs/development/more-effects.md, FX24 to FX27): aircraft, round two ----

    /// <summary>FX24: while an aircraft takes off or lands with its landing lights burning, its lamps shine <see cref="landingLampBoost"/>
    /// times their size at full brightness, and a soft pool lies on the ground <see cref="landingPoolAhead"/> cells ahead of the point beneath
    /// it, <see cref="landingPoolSize"/> cells across, fading to nothing at <see cref="landingPoolBelowMetres"/>.</summary>
    public float landingPoolBelowMetres = 150f;
    public float landingLampBoost = 1.6f;
    public float landingPoolSize = 4.5f;
    public float landingPoolAhead = 3f;
    public Color landingPool = new(1f, 0.97f, 0.9f, 0.35f);

    /// <summary>FX25: a smoke trail behind an engine in the air, an hour: thin and grey from a failed engine, black and thicker from a burning
    /// one, more again for each unit of the fire's size.</summary>
    public float engineSmokeFailedPerHour = 300f;
    public float engineSmokeBurningPerHour = 900f;
    public float engineSmokePerFireSize = 600f;
    public float engineSmokeScale = 0.9f;
    public Color engineSmokeFailed = new(0.32f, 0.32f, 0.32f, 0.5f);
    public Color engineSmokeBurning = new(0.06f, 0.06f, 0.06f, 0.8f);

    /// <summary>FX26: at each turbine's light-up, this many grey puffs and shimmers at its jet pipe.</summary>
    public int turbineStartPuffs = 4;
    public int turbineStartShimmers = 3;
    public Color turbineStartSmoke = new(0.55f, 0.55f, 0.55f, 0.5f);

    /// <summary>FX27: wingtip vortices, an hour from each wingtip in saturated air, from air at least <see cref="vortexFromHumidity"/> humid,
    /// below <see cref="vortexBelowMetres"/>, while taking off or landing on a wing (never hovering on rotors).</summary>
    public float vortexFromHumidity = 0.7f;
    public float vortexBelowMetres = 60f;
    public float vortexPerHour = 600f;
    public float vortexScale = 0.6f;
    public Color vortex = new(1f, 1f, 1f, 0.3f);

    // ---- More effects, slice fx-s5 (Framework 0.809.0; docs/development/more-effects.md, FX28 to FX31): vehicles, round two ----

    /// <summary>FX29: an indicator lights once the way ahead, <see cref="indicatorAheadNodes"/> cells along the vehicle's path, turns
    /// <see cref="indicatorOnDegrees"/> or more from its heading, and goes out once the turn left is under <see cref="indicatorOffDegrees"/>.</summary>
    public float indicatorOnDegrees = 45f;
    public float indicatorOffDegrees = 15f;
    public int indicatorAheadNodes = 6;

    /// <summary>FX30: a dim, warm glow in the cab at night while someone is aboard and the electrics have power, this far ahead of the middle
    /// as a share of half the length (an aircraft's of its drawn length).</summary>
    public Color cabGlow = new(1f, 0.78f, 0.5f, 0.3f);
    public float cabGlowSize = 0.8f;
    public float cabForwardLand = 0.4f;
    public float cabForwardBoat = 0.1f;
    public float cabForwardAircraft = 0.75f;

    /// <summary>FX31: while a mechanic welds a vehicle's body or frame, sparks an hour at the weld and a flickering blue-white arc
    /// <see cref="weldArcSize"/> cells across.</summary>
    public float weldSparksPerHour = 1500f;
    public Color weldArc = new(0.75f, 0.85f, 1f, 0.9f);
    public float weldArcSize = 0.9f;
}

/// <summary>How a lamp burns (Framework 0.326.0).</summary>
public enum LampPattern
{
    /// <summary>Always while lit.</summary>
    Steady,
    /// <summary>A short flash once a period (a beacon, a strobe).</summary>
    Flash,
}

/// <summary>
/// A lamp of an electrical load (Framework 0.326.0, slice 3; docs/development/vehicle-effects.md): a glow drawn on the vehicle while its load
/// runs (headlights, navigation lights, a recovery beacon), turning with it. Its place is in shares of half the vehicle's length (ahead of
/// the middle) and half its width (to its right), of its footprint, or of its drawn picture where <see cref="drawn"/> (an aircraft's
/// wingtips reach past its footprint). The glow is the game's own fire glow, tinted; no picture of ours. Every figure is authored.
/// </summary>
public class LampSpec
{
    public float forward;
    public float right;
    public Color colour = Color.white;
    /// <summary>The glow's size across, cells.</summary>
    public float size = 0.6f;
    public LampPattern pattern = LampPattern.Steady;
    public float periodSeconds = 1f;
    /// <summary>How late in the period its flash comes, 0 to 1 (two lamps half a period apart take turns).</summary>
    public float phase;
    /// <summary>The share of each period a flash lasts.</summary>
    public float litShare = 0.2f;
    /// <summary>Places on the drawn picture rather than the footprint.</summary>
    public bool drawn;
    /// <summary>A brake lamp: also lit, brighter and larger, while the vehicle slows, whether or not its load runs (a tail lamp).</summary>
    public bool brake;
    /// <summary>An indicator (Framework 0.809.0, FX29): also flashes, by its own pattern, on the side the vehicle turns to (the side its
    /// <see cref="right"/> is on), whether or not its load runs, while the vehicle's electrics have power. The hazard lamps are the indicators.</summary>
    public bool indicator;
}
