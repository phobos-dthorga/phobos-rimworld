using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>How a launch leaves its launcher (Framework 0.634.0, LK4 and LK5).</summary>
public enum LaunchStart
{
    /// <summary>The motor lights in the tube: full flame at once, a ground cloud, and a backblast where the launcher has one.</summary>
    Hot,
    /// <summary>Thrown out by gas, its base plate falling away, then lit above the ground: no backblast.</summary>
    Cold,
}

/// <summary>
/// What a launch looks and sounds like (Framework 0.634.0; docs/development/launch-kit.md, LK1; the owner, 12 Dec 2026, of DMS's launches: "I FUCKING
/// LOVE how their missiles launch", and by card, "Our own only"). Data, in our own fields: the flame, the thrust over time, the smoke column, the
/// one-off bursts, the light, the shakes and the sounds. Lengths are in cells, times in ticks, and every figure is authored [authored].
/// <para>Ideas learnt from Fortified Features Framework's launches (read 12 Dec 2026; it has no licence, so ideas only). The drawing is the game's own
/// flecks and a few meshes: see <see cref="LaunchPlay"/>.</para>
/// </summary>
public class PhobosLaunchLookDef : Def
{
    public LaunchStart start = LaunchStart.Hot;

    // ---- The flame ----
    /// <summary>The white-hot core's length at full thrust; the outer flame is <see cref="outerFactor"/> times as long.</summary>
    public float coreLength = 1.6f;
    public float outerFactor = 1.8f;
    /// <summary>The outer flame's width; the core is a third of it.</summary>
    public float flameWidth = 0.7f;
    public Color coreColour = new(1f, 0.97f, 0.85f, 1f);
    public Color flameColour = new(1f, 0.62f, 0.22f, 0.9f);

    /// <summary>
    /// What its motor burns (Framework 0.651.0); none: the colours here are used as they stand. When it names one, the flame's, the smoke's and the
    /// lit glow's colours are the propellant's, whatever the look sets, as is how the smoke takes humid air and the colour it starts with.
    /// </summary>
    public PhobosPropellantDef? propellant;

    // ---- Thrust and climb ----
    public int rampTicks = 4;
    /// <summary>How long a booster burns; 0: none. It then falls to <see cref="sustain"/> and drops away.</summary>
    public int boosterTicks;
    public float sustain = 0.8f;
    /// <summary>How fast it gains speed upwards, in cells a tick a tick.</summary>
    public float accel = 0.006f;
    /// <summary>How long the play lasts, from its start; it fades out over its last 20 ticks.</summary>
    public int playTicks = 240;
    /// <summary>The nozzle's place below the body's centre, in cells.</summary>
    public float nozzleBelow = 0.9f;
    /// <summary>The body's drawn size, in cells: a square picture, the body pointing up the screen within it.</summary>
    public Vector2 bodySize = new(2.4f, 2.4f);

    // ---- The smoke column ----
    /// <summary>A puff's size at full thrust as it leaves; it grows as its fleck grows (the kit's puff Def).</summary>
    public float puffSize = 1.2f;
    public Color puffColour = new(0.78f, 0.78f, 0.76f, 0.55f);
    /// <summary>A short-lived warm glow laid with each puff, so the smoke near the flame looks lit by it.</summary>
    public Color litColour = new(1f, 0.75f, 0.45f, 0.6f);
    public int puffLifeTicks = 480;
    /// <summary>How far apart puffs lie along the path, as a share of their size (0.25: each overlaps the last by three quarters).</summary>
    public float spacing = 0.25f;
    /// <summary>How fast the flame pushes a puff back from the nozzle, in cells a tick.</summary>
    public float exhaustSpeed = 0.05f;

    // ---- One-off bursts ----
    /// <summary>The flat cloud thrown out along the ground at a hot ignition (and, by <see cref="downwash"/>, at a cold one).</summary>
    public int groundCloud = 14;
    public FloatRange groundCloudSize = new(2.4f, 4.2f);
    public float groundCloudSpeed = 0.06f;
    public int groundCloudLifeTicks = 480;
    /// <summary>The flash at ignition, in cells; 0: none.</summary>
    public float flashSize = 5f;
    /// <summary>The glow lighting the ground round the launcher after ignition, in cells; 0: none.</summary>
    public float glowSize = 9f;
    /// <summary>
    /// The light its flame throws on the ground round the launcher at night, through the game's own light grid, in cells; 0: none (Framework
    /// 0.655.0). Its colour is the flame's, as bright as the flame is solid, so a hydrogen flame lights little. It lasts
    /// <see cref="groundLightTicks"/>, dimming once halfway.
    /// </summary>
    public float groundLight;
    public int groundLightTicks = 120;

    // ---- A cold launch ----
    /// <summary>How long it is thrown before it lights.</summary>
    public int throwTicks = 24;
    /// <summary>How fast it leaves the tube, in cells a tick.</summary>
    public float throwSpeed = 0.09f;
    /// <summary>Puffs of gas thrown up from the mouth and round it along the ground as it is thrown.</summary>
    public int gasPuffs = 14;
    public Color gasColour = new(0.95f, 0.92f, 0.85f, 0.5f);
    /// <summary>The plate that sealed its base, falling back beside the launcher just before it lights; empty: none.</summary>
    [NoTranslate] public string plateTexPath = "";
    public float plateSize = 0.7f;
    /// <summary>The thin ring of puffs thrown out flat at a cold ignition.</summary>
    public int shockRing = 12;
    /// <summary>The share of a hot launch's ground cloud the low flame of a cold one kicks up.</summary>
    public float downwash = 0.6f;

    // ---- Staging (Framework 0.647.0): the booster falls away when it burns out (boosterTicks) ----
    /// <summary>The body's picture once its booster has dropped, at the body's own size and place; empty: no staging.</summary>
    [NoTranslate] public string stageTexPath = "";
    /// <summary>The nozzle's place below the body's centre once staged (the joint where the booster was), in cells.</summary>
    public float stageNozzleBelow = 0.6f;
    /// <summary>The falling booster's picture, pointing up the screen as it was on the body.</summary>
    [NoTranslate] public string boosterTexPath = "";
    public Vector2 boosterSize = new(2f, 0.8f);
    /// <summary>The booster picture's centre below the body's centre as it drops, in cells.</summary>
    public float boosterBelow = 1.1f;
    /// <summary>How long the booster is seen falling, in ticks, fading as it goes.</summary>
    public int boosterFallTicks = 90;

    // ---- Side jets (Framework 0.645.0): puffs at nose and tail while a followed thing turns ----
    /// <summary>A side jet's puff size in cells; 0: none.</summary>
    public float sideJetSize;
    /// <summary>The least turn a tick, in degrees, that fires them.</summary>
    public float sideJetTurnDegrees = 2f;
    /// <summary>How often they pulse while it turns, in ticks.</summary>
    public int sideJetEveryTicks = 3;
    public Color sideJetColour = new(0.96f, 0.96f, 0.96f, 0.7f);

    // ---- At its end (Framework 0.644.0): the burst where a missile hits or self-destructs, played by LaunchKit.Burst ----
    /// <summary>The burst's size in cells (its flash twice this, its glow half again); 0: no burst of the kit's.</summary>
    public float burstSize;
    public int burstFireballs = 3;
    public int burstSmoke = 5;
    public int burstSparks = 3;
    /// <summary>How long the burst's smoke balls live, before the setting's factor.</summary>
    public int burstLifeTicks = 300;
    public Color burstFireColour = new(1f, 0.6f, 0.2f, 0.9f);
    public Color burstSmokeColour = new(0.36f, 0.34f, 0.32f, 0.7f);

    // ---- Shakes and sounds ----
    public float throwShake;
    public float ignitionShake = 0.6f;
    public SoundDef? throwSound;
    public SoundDef? ignitionSound;
    public SoundDef? climbSound;

    public override void ResolveReferences()
    {
        base.ResolveReferences();
        if (propellant == null) return;
        coreColour = propellant.coreColour;
        flameColour = propellant.flameColour;
        puffColour = propellant.puffColour;
        litColour = propellant.litColour;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (playTicks <= 20) yield return "playTicks must be above 20";
        if (start == LaunchStart.Cold && throwTicks <= 0) yield return "a cold launch needs throwTicks above 0";
        if (accel <= 0f) yield return "accel must be above 0";
        if (spacing <= 0f) yield return "spacing must be above 0";
        if (!stageTexPath.NullOrEmpty() && boosterTicks <= 0) yield return "a stageTexPath needs boosterTicks above 0: the booster drops when it burns out";
    }
}
