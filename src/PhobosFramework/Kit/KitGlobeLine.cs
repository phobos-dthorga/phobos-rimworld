using Phobos.Framework.Rules;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>What sort of line a <see cref="KitGlobeLine"/> is.</summary>
public enum KitLineKind
{
    /// <summary>Along the ground, the shortest way.</summary>
    Arc,
    /// <summary>Straight from one point to the other, through space on the globe (up to a satellite, say); on a flat map one straight stroke.</summary>
    Straight,
    /// <summary>A ring on the ground round a point.</summary>
    Ring,
}

/// <summary>
/// A line described once, for both maps (Framework 0.844.0; LC41 in docs/development/launch-control.md): <see cref="KitGlobe.Draw(KitGlobeLine)"/>
/// draws it on the game's globe, and <see cref="KitMap.Lines"/> draws the same on a flat map. On trial until launch control uses it
/// (docs/modding/stability.md).
/// </summary>
/// <param name="Kind">An arc, a straight line or a ring.</param>
/// <param name="From">Where it starts, or a ring's middle: a point on the globe, as <c>WorldObject.DrawPos</c> or a tile's centre is.</param>
/// <param name="To">Where it ends; not read for a ring.</param>
/// <param name="Degrees">A ring's distance from its middle, in degrees of the globe.</param>
/// <param name="Colour">Its colour. One of a few you keep: the globe makes a material for each colour it is given.</param>
/// <param name="Width">Its width as the globe takes it (0.25 is thin, 0.6 plain, 1.2 bold); a flat map draws it <see cref="PixelsPerWidth"/> times
/// as many pixels wide.</param>
public readonly record struct KitGlobeLine(KitLineKind Kind, Vector3 From, Vector3 To, float Degrees, Color Colour, float Width)
{
    /// <summary>How many pixels wide a line of width 1 is on a flat map (authored): a plain line there is as wide as the mail's.</summary>
    public const float PixelsPerWidth = 2.4f;

    /// <summary>The width a line has unless told otherwise.</summary>
    public const float PlainWidth = 0.6f;

    public static KitGlobeLine Arc(Vector3 from, Vector3 to, Color colour, float width = PlainWidth) => new(KitLineKind.Arc, from, to, 0f, colour, width);
    public static KitGlobeLine Arc(PlanetTile from, PlanetTile to, Color colour, float width = PlainWidth) => Arc(PointOf(from), PointOf(to), colour, width);

    public static KitGlobeLine Straight(Vector3 from, Vector3 to, Color colour, float width = PlainWidth) => new(KitLineKind.Straight, from, to, 0f, colour, width);
    public static KitGlobeLine Straight(PlanetTile from, PlanetTile to, Color colour, float width = PlainWidth) => Straight(PointOf(from), PointOf(to), colour, width);

    /// <param name="degrees">How far from its middle it runs, in degrees of the globe, 90 at most.</param>
    public static KitGlobeLine Ring(Vector3 centre, float degrees, Color colour, float width = PlainWidth) => new(KitLineKind.Ring, centre, centre, degrees, colour, width);
    public static KitGlobeLine Ring(PlanetTile centre, float degrees, Color colour, float width = PlainWidth) => Ring(PointOf(centre), degrees, colour, width);

    /// <summary>A tile's middle on the globe.</summary>
    static Vector3 PointOf(PlanetTile tile) => Find.WorldGrid.GetTileCenter(tile);

    /// <summary>A point on the globe as a direction from the planet's middle.</summary>
    internal static Globe3 DirectionOf(Vector3 point) => new Globe3(point.x, point.y, point.z).Unit;
}
