using System.Collections.Concurrent;
using Verse;

namespace Phobos.Framework;

/// <summary>
/// Asks a thing for a comp only when its kind can have one (Framework 0.442.1). Asking the game for a comp a thing has not got costs far
/// more than finding one: on a thing with a few comps the game takes a lock, then looks at each comp in turn. Code that asks many things for
/// something few of them have asks here instead: whether a kind's Def lists such a comp is worked out once and kept.
/// <para>Only for comps that Defs list. One given to a single thing in play (<see cref="SessionComps"/>) is not in its Def, so it is not found
/// here. Until a game is being played the game itself is asked, as a mod may still be adding comps to Defs.</para>
/// </summary>
public static class DefComps
{
    static class Kinds<T> where T : ThingComp
    {
        internal static readonly ConcurrentDictionary<ThingDef, bool> Listed = new();
        internal static readonly System.Func<ThingDef, bool> Look = Lists<T>;
    }

    /// <summary>The thing's comp of this class, or null: what TryGetComp answers for a comp its Def lists.</summary>
    public static T? DefComp<T>(this Thing thing) where T : ThingComp
    {
        if (thing is not ThingWithComps holder) return null;
        if (Current.ProgramState == ProgramState.Playing && !Kinds<T>.Listed.GetOrAdd(holder.def, Kinds<T>.Look)) return null;
        return holder.GetComp<T>();
    }

    static bool Lists<T>(ThingDef def) where T : ThingComp
    {
        if (def.comps == null) return false;
        foreach (CompProperties props in def.comps)
        {
            if (props?.compClass != null && typeof(T).IsAssignableFrom(props.compClass)) return true;
        }
        return false;
    }
}
