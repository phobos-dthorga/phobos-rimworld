using System.Runtime.CompilerServices;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// Rig for quiet, for a map (Framework 0.734.0; SF7 in docs/development/submarine-finding-and-depth.md, SP17 in
/// docs/development/strategic-submarine-plant.md): while a map is rigged, every machine of ours with a <c>quietRank</c> switches itself off,
/// and comes back when the order is lifted. A host sets it for its rooms (her decks, when they exist); the dev action sets it for a map in view.
/// <para>Held for the running game only [A], by the map itself in a weak table, so a map of an earlier game or one gone away is never matched
/// and takes its order with it; a host that rigs its rooms sets the order again after a load. Cost: a table lookup at each machine's look.</para>
/// <para>A loud machine that sets no draw of its own, a generator or a printing press, is held off by its power switch instead, by the host, which
/// knows what it leans on (a hull's rooms: Framework 0.906.0, slice sub-s14). The host says so here, so the machine's own line gives the reason.</para>
/// </summary>
public static class QuietOrders
{
    static readonly ConditionalWeakTable<Map, object> quiet = new();
    static readonly ConditionalWeakTable<Thing, object> heldOff = new();
    static readonly object On = new();

    /// <summary>Whether this map is rigged for quiet.</summary>
    public static bool IsQuiet(Map? map) => map != null && quiet.TryGetValue(map, out _);

    /// <summary>Rigs a map for quiet, or lifts the order. Each machine sees it at its next look.</summary>
    public static void Set(Map map, bool on)
    {
        quiet.Remove(map);
        if (on) quiet.Add(map, On);
    }

    /// <summary>Whether a host holds this machine's power switch off for quiet.</summary>
    public static bool IsHeldOff(Thing thing) => heldOff.TryGetValue(thing, out _);

    /// <summary>A host has switched this machine off for quiet, or let it go. Words only: the host moves the switch.</summary>
    public static void SetHeldOff(Thing thing, bool held)
    {
        heldOff.Remove(thing);
        if (held) heldOff.Add(thing, On);
    }
}
