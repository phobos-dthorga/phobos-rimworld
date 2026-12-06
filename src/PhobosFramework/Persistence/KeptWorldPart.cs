using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Persistence;

/// <summary>
/// A world component of one type, looked up once for each world loaded and then kept (Framework 0.497.1; the owner's recording of
/// 6 Dec 2026 showed <c>World.GetComponent</c> asked again on every call from the night drive's and the power lines' <c>Current</c>,
/// each a walk along the world's component list). Hold one in a static field and ask <see cref="Get"/> where the component is wanted.
/// <para>A lookup that finds nothing is asked again next time, so a component the game adds late in a load is still found. Never saved;
/// a new world (another game, or the same game loaded again) is looked up afresh. <b>Cost:</b> one comparison a call once found.</para>
/// </summary>
public sealed class KeptWorldPart<T> where T : WorldComponent
{
    World? world;
    T? part;

    /// <summary>The loaded world's component of this type, or null with no world loaded or none of this type in it.</summary>
    public T? Get()
    {
        World? now = Find.World;
        if (now == null) return null;
        if (now == world && part != null) return part;
        world = now;
        part = now.GetComponent<T>();
        return part;
    }
}
