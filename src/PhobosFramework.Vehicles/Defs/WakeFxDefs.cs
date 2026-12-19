using Phobos.Framework.Defs;
using UnityEngine;

namespace Phobos.VehicleSystems;

/// <summary>How a boat's wake is drawn (Framework 0.807.0, FX16): the two looks to be tried on screen with the owner before one is chosen
/// (docs/development/more-effects.md, "The wake's picture").</summary>
public enum WakeLook
{
    /// <summary>Soft white lines laid along the two arms, the game's dust puff stretched thin, as ruts are (no picture of ours).</summary>
    Line,
    /// <summary>The game's own water ripples, laid along the two arms.</summary>
    Ripples,
}

/// <summary>
/// The figures of what boats and submarines leave on the water (Framework 0.807.0; slice fx-s3 of docs/development/more-effects.md, FX16 to
/// FX23). The wake's angle is physics (<c>WakeRule</c>); every other figure here is authored [A], a look to tune by eye, as the vehicles' are.
/// Speeds are cells a second, rates flecks a game hour.
/// </summary>
public class PhobosWakeFxRulesDef : PhobosRulesDef
{
    public static PhobosWakeFxRulesDef Rules => Current<PhobosWakeFxRulesDef>();

    /// <summary>Which look the wake takes; a dev action switches it for a session, to try both on screen.</summary>
    public WakeLook look = WakeLook.Line;

    // ---- FX16, the wake ----
    /// <summary>No wake below this speed; all of it from <see cref="fullSpeed"/>.</summary>
    public float leastSpeed = 0.3f;
    public float fullSpeed = 3f;
    /// <summary>How long the white water lasts behind her, in seconds: its length is what she covers in that time, at most <see cref="longestCells"/>
    /// behind her stern.</summary>
    public float lastsSeconds = 4f;
    public float longestCells = 18f;
    /// <summary>Segments laid along each arm each look (fewer at the Light setting), fading toward its end.</summary>
    public int segments = 4;
    public float lineWidth = 0.35f;
    public Color line = new(1f, 1f, 1f, 0.5f);
    /// <summary>The ripples' size, and how many ripples each arm has at full strength each hour.</summary>
    public float rippleScale = 1.4f;
    public float ripplesPerHour = 2400f;

    // ---- FX17, the bow wave ----
    public float bowPerHour = 700f;
    public float bowScale = 0.9f;
    public Color foam = new(1f, 1f, 1f, 0.6f);

    // ---- FX18, the churn at her stern ----
    /// <summary>The change of speed (cells a second, each second) and the rate of turn (degrees a second) that give all the churn there is.</summary>
    public float churnFullChange = 1.5f;
    public float churnFullTurn = 30f;
    public float churnPerHour = 1400f;
    public float churnScale = 1.2f;

    // ---- FX19, spray by the sea ----
    /// <summary>No spray in waves up to this height, in metres (the top of a slight sea); all of it from <see cref="sprayFullMetres"/> (a rough sea).</summary>
    public float sprayFromMetres = 1.25f;
    public float sprayFullMetres = 4f;
    /// <summary>The share of the spray a boat lying still takes; under way at full speed she takes it all.</summary>
    public float sprayStillShare = 0.3f;
    public float sprayPerHour = 900f;
    public float sprayScale = 0.7f;
    public Color spray = new(0.92f, 0.96f, 1f, 0.75f);

    // ---- FX20, a submarine dives ----
    /// <summary>Ballast vents along each side, spouting for the first <see cref="ventShare"/> of the dive from the surface; then foam closes over
    /// her deck to its end.</summary>
    public int ventsPerSide = 3;
    public float ventShare = 0.5f;
    public float ventPerHour = 2600f;
    public float ventScale = 0.9f;
    public float foamPerHour = 1800f;

    // ---- FX21, the feather ----
    /// <summary>A mast's feather: a small wake of its own, as long as what the mast covers in <see cref="featherLastsSeconds"/>, at most
    /// <see cref="featherLongestCells"/>.</summary>
    public float featherLastsSeconds = 1.5f;
    public float featherLongestCells = 4f;
    public float featherWidth = 0.18f;
    /// <summary>How far behind the periscope the snorkel stands, in cells.</summary>
    public float snorkelBehindCells = 0.6f;

    // ---- FX22, surfacing ----
    /// <summary>Water streams off her deck and casing for this long after she reaches the surface.</summary>
    public float streamSeconds = 6f;
    public float streamPerHour = 1600f;

    // ---- FX23, the snorkel's exhaust ----
    public float exhaustPerHour = 260f;
    public float exhaustScale = 0.8f;
    public Color exhaust = new(0.45f, 0.45f, 0.45f, 0.3f);
}
