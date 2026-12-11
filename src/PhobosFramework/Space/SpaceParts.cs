using System.Collections.Generic;
using RimWorld.Planet;

namespace Phobos.Framework.Space;

/// <summary>
/// A part of a thing in orbit that works once a look (D'thorga Framework 0.613.0; the satellite kit's answer to RS1 in
/// docs/development/recon-satellites.md, a recon satellite's camera): a comp on the thing's world object Def, as every part of a kind is. The
/// kit's base calls <see cref="Look"/> on each such part every <see cref="WorldObject_PhobosSpaceThing.LookTicks"/>, after the thing's own look
/// and before it walks to the tile beneath it, so a part needs no tick of its own.
/// <para>Another mod adds a part to a kind by patching its world object Def's <c>comps</c> list with a class derived from this one.</para>
/// <para>Cost: nothing a tick. Each look, a walk over the thing's comps the first time only (the parts are kept), then one call a part.</para>
/// </summary>
public abstract class WorldObjectComp_PhobosSpacePart : WorldObjectComp
{
    /// <summary>The thing in orbit it is part of.</summary>
    public WorldObject_PhobosSpaceThing Thing => (WorldObject_PhobosSpaceThing)parent;

    /// <summary>
    /// Work done once a look. The thing's <see cref="WorldObject_PhobosSpaceThing.Tile"/> is still the one beneath it at the last look, and its
    /// <see cref="WorldObject_PhobosSpaceThing.Direction"/> is where it is now. Keep it cheap: it runs for every such part in orbit.
    /// </summary>
    public virtual void Look() { }

    /// <summary>The parts of a thing in orbit that look, in its comps' order.</summary>
    internal static List<WorldObjectComp_PhobosSpacePart> Of(WorldObject thing)
    {
        var parts = new List<WorldObjectComp_PhobosSpacePart>();
        foreach (WorldObjectComp comp in thing.AllComps)
            if (comp is WorldObjectComp_PhobosSpacePart part) parts.Add(part);
        return parts;
    }
}
