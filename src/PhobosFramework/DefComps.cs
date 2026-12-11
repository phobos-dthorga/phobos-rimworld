using Verse;

namespace Phobos.Framework;

/// <summary>
/// Asks a thing for a comp only when its kind can have one (Framework 0.442.1). Asking the game for a comp a thing has not got costs far
/// more than finding one: on a thing with a few comps the game takes a lock, then looks at each comp in turn. Code that asks many things for
/// something few of them have asks here instead: whether a kind's Def lists such a comp is worked out once and kept.
/// <para>Only for comps that Defs list. One given to a single thing in play (<see cref="SessionComps"/>) is not in its Def, so it is not found
/// here. Until a game is being played the game itself is asked, as a mod may still be adding comps to Defs.</para>
/// <para>Since Framework 0.617.1 the answers are kept in an array by the Def's index, not a concurrent dictionary (the owner's recording of
/// 10 Dec 2026: 0.08 ms a tick, nearly all of it hashing). Safe from any thread: an answer is one byte, written the same by whoever works it
/// out, and an array grown by one thread while another reads an older one only costs the other a second look.</para>
/// </summary>
public static class DefComps
{
    /// <summary>Not yet worked out; listed; not listed.</summary>
    const sbyte Unknown = 0, Yes = 1, No = -1;

    static class Kinds<T> where T : ThingComp
    {
        internal static sbyte[] answers = System.Array.Empty<sbyte>();
    }

    /// <summary>The thing's comp of this class, or null: what TryGetComp answers for a comp its Def lists.</summary>
    public static T? DefComp<T>(this Thing thing) where T : ThingComp
    {
        if (thing is not ThingWithComps holder) return null;
        if (Current.ProgramState == ProgramState.Playing && !Listed<T>(holder.def)) return null;
        return holder.GetComp<T>();
    }

    static bool Listed<T>(ThingDef def) where T : ThingComp
    {
        int index = def.index;
        // A Def not yet in the database has no index of its own: ask it each time.
        if (index >= ushort.MaxValue) return Lists<T>(def);
        sbyte[] answers = Kinds<T>.answers;
        if (index < answers.Length && answers[index] != Unknown) return answers[index] == Yes;
        bool listed = Lists<T>(def);
        if (index >= answers.Length)
        {
            var grown = new sbyte[System.Math.Max(index + 1, DefDatabase<ThingDef>.DefCount)];
            System.Array.Copy(answers, grown, answers.Length);
            Kinds<T>.answers = answers = grown;
        }
        answers[index] = listed ? Yes : No;
        return listed;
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
