using System;

namespace Phobos.Framework.Rules;

/// <summary>How much smoke a launch lays (Framework 0.634.0; docs/development/launch-kit.md, LK3; the owner's card of 12 Dec 2026: "Normal").</summary>
public enum LaunchSmoke { Low, Normal, High }

/// <summary>
/// The launch kit's sums (Framework 0.634.0; docs/development/launch-kit.md, LK1 to LK8): the smoke budget, the thrust and climb of a launch, and how a
/// backblast falls off. Game-free. Every figure is authored [authored], for the owner to revise.
/// </summary>
public static class LaunchRule
{
    /// <summary>The most puffs one launch lays in a tick: 3, 6 or 10.</summary>
    public static int PuffsPerTick(LaunchSmoke level) => level switch { LaunchSmoke.Low => 3, LaunchSmoke.High => 10, _ => 6 };

    /// <summary>How long a puff lives, against its look's figure: half, the same, or half again.</summary>
    public static float LifeFactor(LaunchSmoke level) => level switch { LaunchSmoke.Low => 0.5f, LaunchSmoke.High => 1.5f, _ => 1f };

    /// <summary>The most launch puffs alive on one map at once: 1,500, 3,000 or 5,000.</summary>
    public static int MapCap(LaunchSmoke level) => level switch { LaunchSmoke.Low => 1500, LaunchSmoke.High => 5000, _ => 3000 };

    /// <summary>
    /// How hard the map's budget presses now: 0 below 70 % of its cap; 1 from there (puffs live half as long and lie twice as far apart);
    /// 2 at the cap (one puff a launch a tick).
    /// </summary>
    public static int Pressure(int alive, LaunchSmoke level)
    {
        int cap = MapCap(level);
        if (alive >= cap) return 2;
        return alive >= cap * 0.7f ? 1 : 0;
    }

    /// <summary>The puffs one launch may lay this tick, under the budget.</summary>
    public static int PuffsNow(int alive, LaunchSmoke level) => Pressure(alive, level) == 2 ? 1 : PuffsPerTick(level);

    /// <summary>
    /// How many puffs a one-off burst (a ground cloud, a ring) lays: its look's count scaled as the setting scales a column (half at low,
    /// half again at high), and a quarter of that at the cap; never fewer than one for a burst that wants any.
    /// </summary>
    public static int BurstCount(int wanted, int alive, LaunchSmoke level)
    {
        if (wanted <= 0) return 0;
        int scaled = (int)Math.Round(wanted * LifeFactor(level));
        if (Pressure(alive, level) == 2) scaled /= 4;
        return Math.Max(1, scaled);
    }

    /// <summary>
    /// The thrust from 0 to 1 a tick after ignition: it climbs over <paramref name="rampTicks"/>; with a booster, it holds full for
    /// <paramref name="boosterTicks"/> and then falls to <paramref name="sustain"/> over 10 ticks. Before ignition (a negative tick) there is none.
    /// </summary>
    public static float Thrust(int ticksSinceIgnition, int rampTicks, int boosterTicks, float sustain)
    {
        if (ticksSinceIgnition < 0) return 0f;
        float thrust = rampTicks <= 0 ? 1f : Math.Min(1f, (ticksSinceIgnition + 1) / (float)rampTicks);
        if (boosterTicks <= 0 || ticksSinceIgnition < boosterTicks) return thrust;
        float after = Math.Min(1f, (ticksSinceIgnition - boosterTicks) / 10f);
        return thrust + (sustain - thrust) * after;
    }

    /// <summary>Whether a booster has burnt out and fallen away by this tick after ignition.</summary>
    public static bool BoosterGone(int ticksSinceIgnition, int boosterTicks) => boosterTicks > 0 && ticksSinceIgnition >= boosterTicks;

    /// <summary>
    /// How high above its start a launch stands, in cells (drawn up the screen as the game draws things rising): under its motor it gains
    /// speed at <paramref name="accel"/> cells a tick a tick. A cold launch is first thrown up at <paramref name="throwSpeed"/> cells a tick,
    /// slowing, until it lights at <paramref name="throwTicks"/>.
    /// </summary>
    public static float Height(int ticks, float accel, int throwTicks = 0, float throwSpeed = 0f)
    {
        if (ticks <= 0) return 0f;
        if (throwTicks <= 0) return 0.5f * accel * ticks * ticks;
        int thrown = Math.Min(ticks, throwTicks);
        // Thrown up, slowing to a third of its speed by ignition.
        float slowing = throwSpeed * 2f / 3f / throwTicks;
        float rise = throwSpeed * thrown - 0.5f * slowing * thrown * thrown;
        int lit = ticks - throwTicks;
        if (lit <= 0) return rise;
        float speedAtLight = throwSpeed - slowing * throwTicks;
        return rise + speedAtLight * lit + 0.5f * accel * lit * lit;
    }

    /// <summary>How hard a backblast hits at a distance from the launcher, from 1 at its edge to 0 at its radius.</summary>
    public static float BlastShare(float distanceCells, float radiusCells)
    {
        if (radiusCells <= 0f || distanceCells >= radiusCells) return 0f;
        return Math.Max(0f, 1f - distanceCells / radiusCells);
    }

    /// <summary>Whether a backblast sets light to flammable things at a distance: within the inner half of its radius, no roll.</summary>
    public static bool BlastLights(float distanceCells, float radiusCells) => radiusCells > 0f && distanceCells <= radiusCells * 0.5f;

    /// <summary>The spacing between puffs laid along a launch's path, in cells: a share of their size, doubled while the budget presses.</summary>
    public static float Spacing(float puffSize, float share, int pressure) => Math.Max(0.05f, puffSize * share * (pressure >= 1 ? 2f : 1f));

    /// <summary>The yearly rainfall taken as a fully humid climate, mm [authored]: a rainforest's.</summary>
    public const float HumidRainfallMm = 2500f;

    /// <summary>
    /// How humid the air is, 0 (dry) to 1 (saturated), for a launch's smoke (Framework 0.651.0): the game has no humidity, so this is a labelled
    /// approximation from what it has, the wettest of the climate (the tile's yearly rainfall against <see cref="HumidRainfallMm"/>), rain falling now
    /// (0.7, up to 1 in a downpour), and wet ground drying into the air (up to 0.8). Every figure is authored [authored].
    /// </summary>
    public static float Humidity(float rainfallMm, float rainRate, float groundWetness)
    {
        float climate = Clamp01(rainfallMm / HumidRainfallMm);
        float rain = rainRate > 0f ? 0.7f + 0.3f * Clamp01(rainRate) : 0f;
        return Math.Max(climate, Math.Max(rain, 0.8f * Clamp01(groundWetness)));
    }

    /// <summary>How much bigger a propellant's puffs are in this air: 1 in dry air, up to 1 + <paramref name="humidThickens"/> when saturated.</summary>
    public static float Thickening(float humidity, float humidThickens) => 1f + Math.Max(0f, humidThickens) * Clamp01(humidity);

    /// <summary>How much of an ignition's own colour a puff still takes: 1 at ignition, falling to 0 over <paramref name="ignitionTicks"/>.</summary>
    public static float IgnitionShare(int sinceIgnition, int ignitionTicks) =>
        ignitionTicks <= 0 || sinceIgnition >= ignitionTicks ? 0f : 1f - (float)Math.Max(0, sinceIgnition) / ignitionTicks;

    static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

    /// <summary>The air's temperature at and above which a trail lasts no longer for the cold, and the one at which the cold counts in full, °C [authored].</summary>
    public const float WarmTrailCelsius = 10f, ColdTrailCelsius = -20f;
    /// <summary>How much longer a trail of the wettest exhaust lasts in saturated air at <see cref="ColdTrailCelsius"/>, against a warm dry day [authored].</summary>
    public const float MostTrailPersistence = 1.5f;

    /// <summary>
    /// How much longer a launch's trail lasts in this air (Framework 0.657.0; the owner's card of 13 Dec 2026: "Cold, humid air: longer trails"): a
    /// motor's exhaust is full of water vapour, which condenses into cloud the colder and wetter the air, as breath does on a winter morning, so its
    /// trail lingers. 1 in warm or dry air, up to 1 + <see cref="MostTrailPersistence"/> times <paramref name="takesWater"/> (the propellant's
    /// <c>humidThickens</c>: a hydrogen engine's exhaust is nearly all water) in saturated air at <see cref="ColdTrailCelsius"/> or colder. A labelled
    /// simplification: high above, a contrail forms by the same rule (the Schmidt-Appleman criterion), but a launch's trail on the map is drawn near the
    /// ground, so the ground's air is read.
    /// </summary>
    public static float TrailPersistence(float celsius, float humidity, float takesWater)
    {
        float cold = Clamp01((WarmTrailCelsius - celsius) / (WarmTrailCelsius - ColdTrailCelsius));
        return 1f + MostTrailPersistence * Math.Max(0f, takesWater) * cold * Clamp01(humidity);
    }

    /// <summary>The sky's light under which a launch lights the ground, 0 (night) to 1 (noon) [authored]: dusk and darker.</summary>
    public const float DarkSkyGlow = 0.5f;

    /// <summary>Whether the sky is dark enough for a launch's light on the ground to be worth lighting (Framework 0.655.0).</summary>
    public static bool DarkEnough(float skyGlow) => skyGlow < DarkSkyGlow;

    /// <summary>The share of a look's ground light that is lit, by ticks since ignition: all of it for the first half, 0.6 for the second, then
    /// none [authored]. Two steps, as each change relights the ground around it.</summary>
    public static float LightShare(int sinceIgnition, int lightTicks)
    {
        if (lightTicks <= 0 || sinceIgnition < 0 || sinceIgnition >= lightTicks) return 0f;
        return sinceIgnition < lightTicks / 2 ? 1f : 0.6f;
    }

    /// <summary>
    /// How long a launch stays held after the last lightning, in minutes: the US Eastern Range's lightning launch commit criteria hold a launch for 30
    /// minutes after lightning within 10 nautical miles of its path [S: 45th Weather Squadron, launch commit criteria]. A map is well inside 10
    /// nautical miles, so any lightning over it counts.
    /// </summary>
    public const double LightningHoldMinutes = 30.0;

    /// <summary>
    /// What holds a launch in this weather, first by danger (Framework 0.663.0; docs/development/launch-kit.md, "Launch weather"; the owner's card of 13 Dec
    /// 2026, "Launch weather rules"): lightning (a rocket's plume can trigger a strike), then wind at the pad over the launcher's limit, then air
    /// colder than its propellant's. A limit of 0 or less for the wind, or <paramref name="holdsForLightning"/> false, never holds.
    /// </summary>
    public static LaunchHold Hold(bool holdsForLightning, double minutesSinceLightning, double windKnots, double windLimitKnots, double celsius, double coldestCelsius)
    {
        if (holdsForLightning && minutesSinceLightning < LightningHoldMinutes) return LaunchHold.Lightning;
        if (windLimitKnots > 0.0 && windKnots > windLimitKnots) return LaunchHold.Wind;
        if (celsius < coldestCelsius) return LaunchHold.Cold;
        return LaunchHold.None;
    }

    /// <summary>How long the game lets no rain fall once a flashstorm ends, in ticks [the game: GameCondition_Flashstorm.End].</summary>
    public const int DryAfterFlashstormTicks = 30000;

    /// <summary>
    /// Game minutes since the last flashstorm ended (Framework 0.914.3), worked back from the tick until which the game lets no rain fall: it sets that as
    /// a flashstorm ends and keeps it in the save, so nothing of ours is saved. Infinite with none, or where something else holds the rain off for longer.
    /// </summary>
    public static double MinutesSinceFlashstorm(int now, int rainFrom, int ticksPerHour)
    {
        if (rainFrom <= 0 || ticksPerHour <= 0) return double.PositiveInfinity;
        long since = (long)now - rainFrom + DryAfterFlashstormTicks;
        return since < 0 ? double.PositiveInfinity : since * 60.0 / ticksPerHour;
    }

    /// <summary>Minutes still to wait after lightning, rounded up: at least 1 while held.</summary>
    public static int LightningMinutesLeft(double minutesSinceLightning) =>
        minutesSinceLightning >= LightningHoldMinutes ? 0 : Math.Max(1, (int)Math.Ceiling(LightningHoldMinutes - Math.Max(0.0, minutesSinceLightning)));
}

/// <summary>What holds a launch for the weather (Framework 0.663.0).</summary>
public enum LaunchHold { None, Lightning, Wind, Cold }
