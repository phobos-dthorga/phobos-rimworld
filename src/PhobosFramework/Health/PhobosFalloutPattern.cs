using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// How a weapon's fallout lies on the ground, in cells (Framework 0.390.0; docs/development/ground-fallout.md, slice 1): written in XML as
/// <c>falloutPattern</c> on a <see cref="PhobosRadiationBurst"/> or D'thorga Patches' strike rules, every field optional. Every figure is
/// authored, after the real shape of a fallout plume squeezed onto a map (<see cref="FalloutPatternRule"/>).
/// </summary>
public class PhobosFalloutPattern
{
    /// <summary>The heavy ground round ground zero: its rate falls to about a third at this many cells. 0: the burst's own edge.</summary>
    public float groundZeroRadius;
    /// <summary>Along the plume, the rate falls to about a third every this many cells downwind.</summary>
    public float plumeLength = 100f;
    /// <summary>The plume's half-width where it leaves ground zero, in cells (to about a third of its middle's rate).</summary>
    public float plumeWidth = 12f;
    /// <summary>How much wider the plume grows each cell downwind.</summary>
    public float plumeSpread = 0.3f;
    /// <summary>How patchy it lies: hot and cold patches from 1 - this to 1 + this times the rate around them.</summary>
    public float patchiness = 0.4f;
    /// <summary>About how wide a patch is, in cells.</summary>
    public float patchSize = 14f;
    /// <summary>The share of the rate that settles on every cell of the map, upwind too (shifting winds, dust raised again).</summary>
    public float everywhere = 0.03f;

    public static readonly PhobosFalloutPattern Default = new();

    /// <summary>The pattern laid at a centre, drifting on a heading (degrees clockwise from north), with <paramref name="edge"/> standing in
    /// for a ground-zero radius of 0, and none at all when <paramref name="groundZero"/> is false (fallout drifting in from another map).</summary>
    public FalloutShape Shape(IntVec3 centre, float heading, float edge, int seed, bool groundZero = true, float widthFactor = 1f) => new(
        centre.x + 0.5, centre.z + 0.5, heading,
        groundZero ? (groundZeroRadius > 0f ? groundZeroRadius : edge) : 0,
        plumeLength, plumeWidth * widthFactor, plumeSpread, patchiness, patchSize, everywhere, seed);
}
