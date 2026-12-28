using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Trade;

/// <summary>
/// A place on the world map a caravan of the player's can trade at (Framework 0.738.0; the owner's report of 17 Dec 2026, the C-17 landed at
/// Vanilla Factions Expanded - Medieval 2's Merchant's Guild with "a few gizmos" missing): another faction's town, or a place of another
/// faction's on the map that is itself a trader and no town, such as the guild's travelling caravan (a Vanilla Expanded Framework
/// <c>MovingBase</c>, which is a <see cref="MapParent"/> and an <see cref="ITrader"/>). Our convoy buttons ask this rather than for a town, so
/// a trader of any mod's that has that shape gets them, with no reference to the mod.
/// <para>A trader place is visited as the guild itself decides it: the caravan stands still on its tile (Vanilla Expanded Framework's
/// <c>MovingBase.BaseVisitedNow</c>, read from its assembly as installed).</para>
/// <para><b>Cost:</b> a look over the few world objects on one tile, while a caravan there is selected.</para>
/// </summary>
public static class TradePlaces
{
    /// <summary>The place a caravan of the player's stands at to trade now: the town (as the game says), else a trader place on its tile.</summary>
    public static MapParent? VisitedNow(Caravan caravan)
    {
        if (CaravanVisitUtility.SettlementVisitedNow(caravan) is { } town) return town;
        return caravan is { Spawned: true } && !caravan.pather.Moving ? TraderAt(caravan.Tile) : null;
    }

    /// <summary>The town on this tile, else another faction's trader place on it, or null.</summary>
    public static MapParent? At(PlanetTile tile) => Find.WorldObjects.SettlementAt(tile) ?? TraderAt(tile);

    /// <summary>Another faction's place on this tile that is a trader and no town, or null.</summary>
    public static MapParent? TraderAt(PlanetTile tile)
    {
        foreach (WorldObject each in Find.WorldObjects.ObjectsAt(tile))
            if (IsTraderPlace(each)) return (MapParent)each;
        return null;
    }

    /// <summary>Whether this is a place of another faction's that trades by itself, not a town (whose trading is the game's own).</summary>
    public static bool IsTraderPlace(WorldObject? place) =>
        place is MapParent and ITrader and not Settlement && place.Faction is { IsPlayer: false };

    /// <summary>Whether a place of another faction's may be traded with or asked for help: not hostile now.</summary>
    public static bool Friendly(MapParent? place) =>
        place is { Faction: { } faction } && faction != Faction.OfPlayer && !faction.HostileTo(Faction.OfPlayer);

    /// <summary>Who sells there, as the game's trade window takes it: the town itself (its own trader), or the trader place.</summary>
    public static ITrader? Trader(MapParent? place) => place as ITrader;

    /// <summary>What the place has for sale now, people and animals among it: the town's trader's stock, or the trader place's goods.</summary>
    public static IEnumerable<Thing> Stock(MapParent place) => place switch
    {
        Settlement town => town.trader?.StockListForReading ?? Enumerable.Empty<Thing>(),
        ITrader trader => trader.Goods,
        _ => Enumerable.Empty<Thing>(),
    };

    /// <summary>The silver the place's own trade stock holds: all it can pay.</summary>
    public static int Silver(MapParent place) => Stock(place).Where(static thing => thing.def == ThingDefOf.Silver).Sum(static thing => thing.stackCount);

    /// <summary>
    /// Takes up to this much silver from the place's stock (split off), for a payment; what was taken, which may be less. Copies the list
    /// first, since a whole stack leaves the stock as it is taken.
    /// </summary>
    public static List<Thing> TakeSilver(MapParent place, int most)
    {
        var taken = new List<Thing>();
        foreach (Thing stack in Stock(place).Where(static thing => thing.def == ThingDefOf.Silver).ToList())
        {
            if (most <= 0) break;
            Thing paid = stack.SplitOff(Mathf.Min(most, stack.stackCount));
            most -= paid.stackCount;
            taken.Add(paid);
        }
        return taken;
    }
}
