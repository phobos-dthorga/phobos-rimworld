using Phobos.Framework.Rules;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What an aircraft's crew looks through to mark a target for the guns, the best last.</summary>
public enum SpotSight
{
    None,
    /// <summary>The full weapon sight: it needs light on the target.</summary>
    WeaponSight,
    /// <summary>The night sight, which sees heat.</summary>
    NightSight,
    /// <summary>The targeting camera, by day and, by heat, at night.</summary>
    Camera,
}

/// <summary>How the aircraft's radio reaches the guns, the worst first.</summary>
public enum SpotLink
{
    NoRadio,
    Jammed,
    OutOfTouch,
    Faint,
    InTouch,
}

/// <summary>Why an aircraft cannot mark: first the aircraft herself, then her crew, the guns and the radio, then the place.</summary>
public enum SpotWhy
{
    None,
    OnTheGround,
    SightOut,
    NobodyAboard,
    HandsFull,
    NoGuns,
    NoRadio,
    Jammed,
    OutOfTouch,
    TooFar,
    UnderRoof,
    Smoke,
    Weather,
    Dark,
    CameraElsewhere,
}

/// <summary>What an aircraft has to mark with, before any place is picked.</summary>
public struct SpotReady
{
    public bool airborne;
    /// <summary>The sights that work now.</summary>
    public bool weaponSight, nightSight, camera;
    /// <summary>Whether anybody aboard could work a sight at all, and whether one of them neither flies her nor fires a gun.</summary>
    public bool aboard, free;
    /// <summary>Whether a gun of ours can fire at this map, and how the radio reaches it.</summary>
    public bool guns;
    public SpotLink link;
}

/// <summary>The place to be marked, as it lies from the aircraft.</summary>
public struct SpotPlace
{
    public double cells;
    public double cameraReach;
    /// <summary>The camera is kept on another place, by the player's order.</summary>
    public bool cameraElsewhere;
    public bool roof, smoke, weather;
    /// <summary>How light it is there, 0 to 1.</summary>
    public double glow;
}

/// <summary>
/// An aircraft marks a target for the guns (docs/development/potemkinvillager-updates-2026-12-29.md, "PV5 as a behaviour"): what she needs for it, what hides a
/// place from her, and how sharp each sight's mark is. Game-free, nothing rolled. Every figure is [authored]; Combat Extended's own binoculars are the
/// yardstick: 100 cells, 5.8 seconds to lay, a sharpness of 1.6.
/// </summary>
public static class AirSpotRule
{
    /// <summary>How far a weapon sight or a night sight marks, cells: as far as the binoculars. A camera has a reach of its own.</summary>
    public const double SightCells = 100;

    /// <summary>How long the sight is laid on a new target before the mark stands, seconds: steadier than binoculars held in the hand.</summary>
    public const double LaySeconds = 4;

    /// <summary>How long a mark stands before a kept one is laid anew, seconds: well inside the 30 that Combat Extended gives it.</summary>
    public const double RenewSeconds = 20;

    /// <summary>Darker than this a weapon sight sees nothing, as eyes do.</summary>
    public const double LeastGlow = StrikeSightRule.LeastGlow;

    /// <summary>How sharp the mark is: Combat Extended's "sights efficiency". Mounted and steadied, so better than the binoculars' 1.6.</summary>
    public static double Sharpness(SpotSight sight) => sight switch
    {
        SpotSight.Camera => 2.5,
        SpotSight.NightSight => 2.0,
        SpotSight.WeaponSight => 2.0,
        _ => 0.0,
    };

    /// <summary>Whether this sight sees heat, so that the dark takes nothing from the mark.</summary>
    public static bool SeesHeat(SpotSight sight) => sight is SpotSight.NightSight or SpotSight.Camera;

    /// <summary>Whether a link carries a call for fire: a faint one does, said again until it is heard.</summary>
    public static bool Carries(SpotLink link) => link >= SpotLink.Faint;

    /// <summary>Why she cannot mark anything now, or <see cref="SpotWhy.None"/>. The aircraft first, then her crew, then the guns and the radio.</summary>
    public static SpotWhy Ready(in SpotReady state) =>
        !state.airborne ? SpotWhy.OnTheGround
        : !(state.weaponSight || state.nightSight || state.camera) ? SpotWhy.SightOut
        : !state.aboard ? SpotWhy.NobodyAboard
        : !state.free ? SpotWhy.HandsFull
        : !state.guns ? SpotWhy.NoGuns
        : Carries(state.link) ? SpotWhy.None
        : state.link switch
        {
            SpotLink.NoRadio => SpotWhy.NoRadio,
            SpotLink.Jammed => SpotWhy.Jammed,
            _ => SpotWhy.OutOfTouch,
        };

    /// <summary>
    /// The best working sight that sees this place, or none with the reason. What hides a place from every sight comes first (a roof, smoke, weather no look gets
    /// through); then the camera, the night sight and the weapon sight are tried. Where none sees it, the reason is that of the one that came nearest to it:
    /// light would have done, then the camera turned back, then flying closer.
    /// </summary>
    public static (SpotSight Sight, SpotWhy Why) Sees(in SpotReady state, in SpotPlace place)
    {
        if (place.roof) return (SpotSight.None, SpotWhy.UnderRoof);
        if (place.smoke) return (SpotSight.None, SpotWhy.Smoke);
        if (place.weather) return (SpotSight.None, SpotWhy.Weather);
        bool near = place.cells <= SightCells, light = place.glow >= LeastGlow, inPicture = state.camera && place.cells <= place.cameraReach;
        if (inPicture && !place.cameraElsewhere) return (SpotSight.Camera, SpotWhy.None);
        if (state.nightSight && near) return (SpotSight.NightSight, SpotWhy.None);
        if (state.weaponSight && near && light) return (SpotSight.WeaponSight, SpotWhy.None);
        return (SpotSight.None, state.weaponSight && near ? SpotWhy.Dark : inPicture ? SpotWhy.CameraElsewhere : SpotWhy.TooFar);
    }

    /// <summary>
    /// How many of a seat's people are free for the sight: all of them in a seat that neither flies nor fires; those beyond what flying needs in a seat that
    /// flies, so a co-pilot is free and a lone pilot is not; none in a seat whose gun has a target.
    /// </summary>
    public static int Free(int able, bool flies, int needed, bool firing) => firing ? 0 : flies ? System.Math.Max(0, able - needed) : able;

    /// <summary>Whether a new mark is due: the sight has been on the target long enough, and none stands or the one that does is old.</summary>
    public static bool Due(double laidSeconds, bool stands, double markSeconds) => laidSeconds >= LaySeconds && (!stands || markSeconds >= RenewSeconds);
}
