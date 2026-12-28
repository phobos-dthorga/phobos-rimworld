using System;
using System.Collections.Generic;
using RimWorld;

namespace Phobos.Framework.Skies;

/// <summary>
/// Which sides keep the colony's aircraft on their own flight lists, so their air defences know them without a call (Framework 0.704.0; the owner's yes of
/// 15 Dec 2026 to "client states and allies know your aircraft", after a client town fired at the Osprey that had just left it). An ally does, by the
/// game's own relation; a mod adds others, such as its client states, with <see cref="Register"/>. A flight plan filed by the colony itself, town by
/// town, is not built: this stands in for it among the sides closest to the colony [agent's simplification].
/// <para>Cost: a relation read, then each registered answer, only for a site in reach that is no enemy.</para>
/// </summary>
public static class FlightLists
{
    static readonly List<Func<Faction, bool>> keepers = new();

    /// <summary>A mod's way to say a side keeps the colony's flights on its lists. Registered once at start-up; one that throws is dropped.</summary>
    public static void Register(Func<Faction, bool> keeps) => keepers.Add(keeps);

    /// <summary>Whether this side keeps the colony's aircraft on its flight lists: the colony itself, an ally, or a side a mod names.</summary>
    public static bool KeepsColonys(Faction? faction)
    {
        if (faction == null) return false;
        if (faction.IsPlayer) return true;
        if (!faction.HostileTo(Faction.OfPlayer) && faction.PlayerRelationKind == FactionRelationKind.Ally) return true;
        for (int i = keepers.Count - 1; i >= 0; i--)
        {
            try
            {
                if (keepers[i](faction)) return true;
            }
            catch (Exception e)
            {
                FrameworkMod.Logger.Warn("A flight-list answer threw and is dropped: " + e.Message);
                keepers.RemoveAt(i);
            }
        }
        return false;
    }
}
