using UnityEngine;

namespace Phobos.Framework.Launch;

/// <summary>
/// Something flying over a map that carries the launch kit's flame and smoke with it (Framework 0.639.0; docs/development/launch-kit.md, LK9; the
/// owner's card of 13 Dec 2026: "A moving play"). The flying thing keeps its own flight, drawing and saving; the kit only reads where it is and
/// which way it points, draws the flame behind it, and lays the trail along the way it has flown. Played with <see cref="LaunchKit.Follow"/>.
/// </summary>
public interface IPhobosLaunchCarrier
{
    /// <summary>Where its body's centre is now, on the map's plane (the height is ignored).</summary>
    Vector3 FlightPos { get; }

    /// <summary>Which way it flies now: a flat vector of length 1.</summary>
    Vector3 FlightHeading { get; }

    /// <summary>Whether it still flies; once false, the play ends and its flame goes out.</summary>
    bool InFlight { get; }
}
