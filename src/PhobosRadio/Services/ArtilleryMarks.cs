using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What an artillery mod offers somebody who marks a target for its guns.</summary>
public interface IArtilleryMarks
{
    /// <summary>The picture of a mark, for the button that lays one.</summary>
    Texture2D Icon { get; }

    /// <summary>Whether a gun of the player's that stands on this map can fire at a tile, its own among them.</summary>
    bool Reaches(Map guns, PlanetTile tile);

    /// <summary>How well this person aims, for picking who marks.</summary>
    float Aim(Pawn marker);

    /// <summary>Lays a mark, or null where it could not. <paramref name="sharpness"/> is the sight's own; one that sees heat loses nothing to the dark.</summary>
    Thing? Mark(Map map, LocalTargetInfo target, Pawn marker, float sharpness, bool seesHeat);
}

/// <summary>
/// The seam between the vehicles tie-in and an artillery mod's (Radio 0.601.0; docs/development/potemkinvillager-updates-2026-12-29.md, "PV5 as a behaviour"):
/// the two load apart, each only with its own mod, so neither names the other. The Combat Extended tie-in registers itself; with nothing registered, no
/// aircraft offers to mark. Another artillery mod's tie-in would register the same way.
/// </summary>
public static class ArtilleryMarks
{
    /// <summary>The artillery to mark for, or null with no such mod.</summary>
    public static IArtilleryMarks? Current { get; private set; }

    /// <summary>Called once, at start-up.</summary>
    public static void Register(IArtilleryMarks marks) => Current = marks;
}
