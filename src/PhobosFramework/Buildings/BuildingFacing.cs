using UnityEngine;
using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>
/// Where a piece drawn on a building lies once the building turns (Framework 0.753.1; docs/development/buildings-turn-2026-12-17.md). The game turns a
/// building's own picture by its facing, but not what our code draws on it: an offset measured on the picture facing north is a place on that picture, and
/// turns with it. An aim (a dish on a satellite, a radar's sweep) is the piece's own and is never turned by this.
/// </summary>
public static class BuildingFacing
{
    /// <summary>How far the thing's picture is turned, in degrees: the way it is drawn where the game turns its picture (an upright one is drawn north
    /// when it faces south), else none, as a picture drawn for each side is not turned.</summary>
    public static float Angle(Thing thing) => thing.Graphic is { ShouldDrawRotated: true } ? Graphic_PhobosUpright.ShownFor(thing).AsAngle : 0f;

    /// <summary>An offset measured on the picture facing north, turned with the thing's picture.</summary>
    public static Vector3 Place(Thing thing, Vector3 offset) => Place(offset, Angle(thing));

    /// <summary>An offset turned by an angle already worked out, for a piece drawn many times a frame.</summary>
    public static Vector3 Place(Vector3 offset, float angle) => angle == 0f ? offset : offset.RotatedBy(angle);
}
