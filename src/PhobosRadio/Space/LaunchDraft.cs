using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The new launch being planned in launch control's steps, and every answer given there so far (Radio 0.550.0; LC78 in docs/development/launch-control.md).
/// It outlives the panel: closed and opened again, the steps stand as they were left. <b>Never saved</b>: <see cref="WorldComponent_PhobosSatellitePlans"/>
/// holds it, so it goes with the game it was begun in and never reaches another.
/// <para>Cost: one small object. Once a rare tick it lets go of a launch whose home or boat is gone, so a map that was left is not kept in memory for it.</para>
/// </summary>
public sealed class LaunchDraft
{
    /// <summary>What kind of mission the steps plan; null for a satellite, the first of the strip.</summary>
    public PhobosMissionKindDef? Kind;

    /// <summary>The satellite being tried; null until one is chosen.</summary>
    public TrialSatellite? Trial;
    /// <summary>The strike being planned; null until its steps are opened.</summary>
    public StrikeTrial? Strike;
    /// <summary>A mission of another kind being planned (LC84), or null.</summary>
    public MissionPlanning? Other;

    /// <summary>The step shown, from 0.</summary>
    public int Step;
    /// <summary>The place chosen in the first step, and its name.</summary>
    public PlanetTile Place = PlanetTile.Invalid;
    public string PlaceLabel = "";
    /// <summary>How long it may wait past its time, in hours, and whether it launches by itself.</summary>
    public int HoldHours = MissionRule.DefaultHoldHours;
    public bool Order = true;

    /// <summary>Whether the player has moved the launch's time away from the best time (LC67); until then a new launch takes the best time by itself.</summary>
    public bool TimeMoved;
    /// <summary>The trial's version after its time alone was last set, so the best times are not worked out again for it: they do not depend on it.</summary>
    public int TimeOnlyVersion = -1;
    /// <summary>The searches for the best times and the best heading, the place the first was for, and the search whose best time was last taken.</summary>
    public SpaceWindowSearch? Search, HeadingSearch, TakenFrom;
    public PlanetTile SearchedFor = PlanetTile.Invalid;
    /// <summary>Where the last search found the trial never in view: the nearest slot that would be, or null.</summary>
    public float? SlotInView;

    /// <summary>What was planned last and its version then, for "Planned. It is above." until it is changed again (LC61).</summary>
    public object? PlannedOf;
    public int PlannedVersion = -1;

    /// <summary>Whether anything has been chosen to launch.</summary>
    public bool Begun => Trial != null || Strike != null || Other != null;

    /// <summary>Lets go of what can no longer launch: its home, boat or silo is gone.</summary>
    public void DropGone()
    {
        if (Trial is { Gone: true }) (Trial, Search, HeadingSearch, TakenFrom) = (null, null, null, null);
        if (Strike is { Gone: true }) Strike = null;
        if (Other is { Gone: true }) Other = null;
        if (PlannedOf != Trial && PlannedOf != Strike && PlannedOf != Other) PlannedOf = null;
    }
}
