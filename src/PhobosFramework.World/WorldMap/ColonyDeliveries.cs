using System;
using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Goods the colony hands to a town outside the game's own trade and gift windows (Framework 0.984.0; SO6 of docs/development/strategic-submarine-order.md,
/// after YD27): a mod that takes goods at a town says so here, and whatever follows the colony's trade with towns listens. The first to tell is a boat's
/// price paid partly in goods (D'thorga Submarines); the first to listen is the living economy (D'thorga Signals and Society), which counts them as brought
/// to that town. <b>With no listener nothing happens</b>, and nothing is saved.
/// <para>Cost: nothing until something is handed over; then one call to each listener.</para>
/// </summary>
public static class ColonyDeliveries
{
    // Who listens. Not saved: each registers at start-up.
    static readonly List<Action<Settlement, IReadOnlyList<(ThingDef Thing, int Count, float Worth)>>> listeners = new();

    /// <summary>Registers a listener, once, at start-up: it is told the town and each good handed over, with how many and what one is worth.</summary>
    public static void Listen(Action<Settlement, IReadOnlyList<(ThingDef Thing, int Count, float Worth)>> listener) => listeners.Add(listener);

    /// <summary>The colony handed these goods to this town. A listener that throws is named in the log and the others still hear.</summary>
    public static void Brought(Settlement town, IReadOnlyList<(ThingDef Thing, int Count, float Worth)> goods)
    {
        if (town == null || goods == null || goods.Count == 0) return;
        foreach (Action<Settlement, IReadOnlyList<(ThingDef Thing, int Count, float Worth)>> listener in listeners)
        {
            try
            {
                listener(town, goods);
            }
            catch (Exception e)
            {
                FrameworkMod.Logger.Error($"colony deliveries: a listener failed for {town.Label}: {e}");
            }
        }
    }
}
