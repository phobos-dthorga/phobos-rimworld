using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>
/// A kind of thing in orbit (D'thorga Framework 0.597.0, the satellite kit's SK6 and SK7 in docs/development/satellite-kit.md): its orbit's
/// height, whether it stays over one point of the equator, and what goes up. Code never tells kinds apart by name; it reads these fields.
/// <para>
/// <b>Parts</b> (SK7) are the game's own world object comps, on <see cref="worldObject"/>'s Def: a mod adds a part to another mod's kind by
/// patching that Def's <c>comps</c> list, and each part keeps its own Def data in its comp properties. A part ticks only if its comp does.
/// </para>
/// </summary>
public class PhobosSpaceKindDef : Def
{
    /// <summary>What goes up: a world object Def whose class derives from <see cref="WorldObject_PhobosSpaceThing"/>. Its comps are the kind's parts.</summary>
    public WorldObjectDef? worldObject;

    /// <summary>Its height above the ground, in metres; 0: the low orbit of the mod that launches it.</summary>
    public float heightMetres;

    /// <summary>Whether it stays over one point of the equator (geostationary).</summary>
    public bool geostationary;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (worldObject == null) yield return "a space kind needs the worldObject that goes up";
        else if (worldObject.worldObjectClass == null || !typeof(WorldObject_PhobosSpaceThing).IsAssignableFrom(worldObject.worldObjectClass))
            yield return $"worldObject {worldObject.defName}'s class must derive from {nameof(WorldObject_PhobosSpaceThing)}";
        if (heightMetres < 0f) yield return "heightMetres cannot be below 0";
    }
}
