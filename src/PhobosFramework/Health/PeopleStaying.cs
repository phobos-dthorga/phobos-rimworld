using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// Who is with the colony only for a while, though the game counts them among its own people: somebody staying for a quest, and anyone
/// a mod of ours says so of (the people a client state lent). They go home one day with whatever was fitted in them, so what is given
/// to colonists for good should ask here first (Framework 0.1030.0). Nothing is saved; mods register at start-up.
/// </summary>
public static class PeopleStaying
{
    static readonly List<Func<Pawn, bool>> staying = new();

    /// <summary>Adds a mod's own answer: true for somebody who will go home. Asked for a colonist only, while they are looked at.</summary>
    public static void Register(Func<Pawn, bool> isStaying)
    {
        if (!staying.Contains(isStaying)) staying.Add(isStaying);
    }

    /// <summary>Whether this person will leave the colony again by an agreement already made.</summary>
    public static bool ForAWhile(Pawn pawn)
    {
        if (pawn.IsQuestLodger()) return true;
        for (int i = 0; i < staying.Count; i++)
        {
            if (staying[i](pawn)) return true;
        }
        return false;
    }
}
