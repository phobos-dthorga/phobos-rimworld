using Phobos.Factory.Rules;
using RimWorld;
using Verse;

namespace Phobos.Factory;

/// <summary>
/// How many storage buildings this mod's belt rules could touch, counted as they spawn, despawn and switch (0.17.1, the owner's
/// recording of 6 Dec 2026: the pull's prefix took 0.2 ms a tick, nearly all of it finding that the building beside a belt was
/// another belt or a hopper left on). While no hopper is switched off and none obeys its filter, the pull's prefix has nothing to do
/// anywhere and returns at once; while no ordinary storage is switched on, neither does its postfix, nor a machine's input cell.
/// <para>Counted per game: the first count in a new game starts from nothing, and a count from an earlier game reads as none.</para>
/// <para>Cost: two static reads and a compare per pull while nothing is counted; a few comp reads per building as it spawns or switches.</para>
/// </summary>
public static class BeltGate
{
    private static Game? countedFor;
    private static int prefixActs;
    private static int switchedOn;

    /// <summary>Whether any hopper is switched off or obeys its filter (<see cref="BeltRule.PrefixActs"/>).</summary>
    public static bool PrefixMatters => prefixActs > 0 && countedFor == Current.Game;

    /// <summary>Whether any ordinary storage is switched on (<see cref="BeltRule.IsSwitchedOn"/>).</summary>
    public static bool PullMatters => switchedOn > 0 && countedFor == Current.Game;

    /// <summary>Counts a spawned building's switch in (<paramref name="sign"/> 1) or out (−1).</summary>
    internal static void Count(CompBeltAccess access, int sign)
    {
        if (access.parent is not Building_Storage storage) return;
        if (countedFor != Current.Game)
        {
            countedFor = Current.Game;
            prefixActs = switchedOn = 0;
        }
        bool mayTake = access.BeltsMayTake, startsOn = access.Props.startsOn;
        if (BeltRule.PrefixActs(mayTake, startsOn, BeltAccess.ObeysFilter(storage))) prefixActs = System.Math.Max(0, prefixActs + sign);
        if (BeltRule.IsSwitchedOn(mayTake, startsOn)) switchedOn = System.Math.Max(0, switchedOn + sign);
    }
}
