using System;

namespace Phobos.Framework.Rules;

/// <summary>Why a pilot is not shown what the aircraft's sensors see.</summary>
public enum PilotViewWhy
{
    None,
    /// <summary>No display is fitted.</summary>
    NoDisplay,
    /// <summary>It is fitted and does not work: damaged, off, or without power.</summary>
    DisplayOut,
    /// <summary>It works, and no sensor that sees in the dark is there to feed it.</summary>
    NoPicture,
    /// <summary>Nobody aboard is looking.</summary>
    Nobody,
}

/// <summary>What the pilot's view has to go by.</summary>
public struct PilotViewState
{
    /// <summary>The aircraft was made to be flown by a display: without one its pilot is shown nothing by night.</summary>
    public bool needed;
    public bool fitted, works;
    /// <summary>The heat warning, which looks every way, and the camera, which looks at one place; both see in the dark.</summary>
    public bool heatWarning, camera;
    /// <summary>Someone awake with eyes to see is aboard.</summary>
    public bool pilot;
}

/// <summary>
/// What a display shows an aircraft's pilot (docs/development/vehicle-f35b-signature-sensors.md, JS16): the ground all round by the heat warning, through
/// dark and cloud, and a line to attack along by night. Game-free, no roll. The least share is [authored].
/// </summary>
public static class PilotViewRule
{
    /// <summary>However thick the air, this much of its reach is left: close under the aircraft heat still shows.</summary>
    public const double LeastShare = 0.25;

    /// <summary>Why she is not shown the ground all round, or <see cref="PilotViewWhy.None"/>.</summary>
    public static PilotViewWhy AllRound(in PilotViewState state) =>
        !state.fitted ? PilotViewWhy.NoDisplay : !state.works ? PilotViewWhy.DisplayOut : !state.heatWarning ? PilotViewWhy.NoPicture
        : !state.pilot ? PilotViewWhy.Nobody : PilotViewWhy.None;

    /// <summary>Why she may not attack along a line now, or <see cref="PilotViewWhy.None"/>: only in the dark, and only one made to be flown by a display. The heat
    /// warning or the camera is picture enough. Whether anybody is there to fly her is asked elsewhere.</summary>
    public static PilotViewWhy NightRun(in PilotViewState state, bool dark) =>
        !dark || !state.needed ? PilotViewWhy.None : !state.fitted ? PilotViewWhy.NoDisplay : !state.works ? PilotViewWhy.DisplayOut
        : !state.heatWarning && !state.camera ? PilotViewWhy.NoPicture : PilotViewWhy.None;

    /// <summary>How far round her the ground is shown, cells: the display's own figure, less what the weather takes from heat
    /// (<paramref name="air"/>, 1 in clear air). Dark takes nothing.</summary>
    public static double ReachCells(double cells, double air) => cells * Math.Max(LeastShare, Math.Min(1.0, air));
}
