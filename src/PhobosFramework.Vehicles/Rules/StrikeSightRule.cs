namespace Phobos.Framework.Rules;

/// <summary>What saw a place, best first.</summary>
public enum StrikeSeenBy
{
    Nobody,
    /// <summary>The aircraft's own camera, by day or by its heat at night.</summary>
    Camera,
    /// <summary>Her crew, looking out or through a night sight.</summary>
    Crew,
    /// <summary>Our own people standing near enough with a clear view.</summary>
    People,
}

/// <summary>Why a place was not seen.</summary>
public enum StrikeUnseen
{
    None,
    /// <summary>Smoke lies over it, or between it and the sky.</summary>
    Smoke,
    /// <summary>Fog, or snow falling hard.</summary>
    Weather,
    /// <summary>Too dark for eyes.</summary>
    Dark,
    /// <summary>Too far from everyone, or the aircraft has left.</summary>
    Far,
    /// <summary>Nobody is aboard to look, and she carries no camera.</summary>
    NoCrew,
    /// <summary>The camera is kept on something else, and nothing else saw it.</summary>
    CameraElsewhere,
}

/// <summary>What the one who looks has to go by.</summary>
public struct StrikeView
{
    /// <summary>The place itself.</summary>
    public bool smoke, weather;
    /// <summary>How light it is there, 0 to 1; a fire lights its own surroundings.</summary>
    public double glow;
    /// <summary>The aircraft: whether it is over the map still, and how far off, cells.</summary>
    public bool overMap;
    public double cells;
    /// <summary>Its camera's reach, 0 without one that works; and whether it is kept on another place.</summary>
    public double cameraReach;
    public bool cameraElsewhere;
    /// <summary>Whether someone awake is aboard, and whether they have a night sight that works.</summary>
    public bool crew, nightSight;
    /// <summary>One of our people is near with a clear view of the place.</summary>
    public bool peopleNear;
}

/// <summary>
/// Who saw what a strike did (docs/development/vehicle-f35b-signature-sensors.md, JS15): the report says what was seen, never what happened. Game-free, no
/// roll. The distances are [authored].
/// </summary>
public static class StrikeSightRule
{
    /// <summary>How far off a crew make out what a bomb left, cells; their own people on the ground see less far, past trees and walls.</summary>
    public const double CrewCells = 80, PeopleCells = 40;

    /// <summary>Darker than this, eyes alone see nothing (the game calls a place dark below 0.3).</summary>
    public const double LeastGlow = 0.3;

    /// <summary>
    /// Smoke and thick weather hide a place from everyone. Past those, a camera sees by day and by night as far as it reaches, unless it is kept on something
    /// else; a crew see what is light enough, or anything with a night sight, as far as eyes make it out; and people near by see what is light enough.
    /// </summary>
    public static (StrikeSeenBy By, StrikeUnseen Why) Sees(in StrikeView view)
    {
        if (view.smoke) return (StrikeSeenBy.Nobody, StrikeUnseen.Smoke);
        if (view.weather) return (StrikeSeenBy.Nobody, StrikeUnseen.Weather);
        if (view.overMap && view.cameraReach > 0 && !view.cameraElsewhere && view.cells <= view.cameraReach) return (StrikeSeenBy.Camera, StrikeUnseen.None);
        bool light = view.glow >= LeastGlow, inReach = view.overMap && view.cells <= CrewCells;
        if (view.crew && inReach && (light || view.nightSight)) return (StrikeSeenBy.Crew, StrikeUnseen.None);
        if (view.peopleNear && light) return (StrikeSeenBy.People, StrikeUnseen.None);
        // The reason nearest to having seen it, so the player knows what would have.
        if (view.overMap && view.cameraReach > 0 && view.cameraElsewhere && view.cells <= view.cameraReach) return (StrikeSeenBy.Nobody, StrikeUnseen.CameraElsewhere);
        if ((view.crew && inReach || view.peopleNear) && !light) return (StrikeSeenBy.Nobody, StrikeUnseen.Dark);
        if (view.overMap && !view.crew && view.cameraReach <= 0) return (StrikeSeenBy.Nobody, StrikeUnseen.NoCrew);
        return (StrikeSeenBy.Nobody, StrikeUnseen.Far);
    }

    /// <summary>The better of two looks: the one that saw anything, and of two that did, the camera's before the crew's before the people's.</summary>
    public static StrikeSeenBy Better(StrikeSeenBy a, StrikeSeenBy b) =>
        a == StrikeSeenBy.Nobody ? b : b == StrikeSeenBy.Nobody ? a : a < b ? a : b;
}
