using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// Who notices a boat bought whole (D'thorga Submarines 0.46.0; docs/development/strategic-submarine-order.md, SO17 to SO21): her makers, who know her and her sound; their
/// friends, who are told of her; whoever listens to the news; and her makers' trust, for a contract paid to its end.
/// <para>Cost: nothing between events. A hand-over asks each faction once.</para>
/// </summary>
public static class VesselNotice
{
    /// <summary>
    /// She is handed over, whichever way it was done: her makers know what they built, their friends are told, and the town's radio tells of it. The paragraphs her letter
    /// ends with.
    /// </summary>
    internal static string HandedOver(VesselOrder order, VehiclePawn boat)
    {
        // They built her, so they know how many tubes of hers count, and that they are empty (SO17).
        KnownArms.Learn(order.seller, boat, VesselSaleDefOf.PhobosSubmarines_WayBuiltHer, told: true, KnownArms.Counted(boat), LoadsKnown.None);
        string words = "";
        if (HullRooms.Of(boat)?.KnowsHerSound == order.seller) words += "\n\n" + "PhobosVesselNotice_Sound".Translate(VesselSales.Seller(order)).Resolve();
        List<Faction> friends = TellFriends(order, boat);
        if (friends.Count > 0)
            words += "\n\n" + "PhobosVesselNotice_Friends".Translate(VesselSales.Seller(order), friends.Select(static f => f.Name).ToCommaList(useAnd: true).Named("FRIENDS")).Resolve();
        // Once a boat: one handed over at a quay and left behind there is handed over again, to a caravan.
        if (!order.toldHanded)
            News(order, "handed-over", "PhobosVesselNotice_LogHanded".Translate(VesselSales.Name(order), VesselSales.Seller(order), VesselSales.Town(order)),
                "PhobosVesselNotice_PaperHanded".Translate(VesselSales.Name(order), VesselSales.Seller(order), VesselSales.Town(order)));
        order.toldHanded = true;
        // Finished and paid for since the last hourly look, and fetched before the next: the letter that would have said so never went.
        if (VesselOrders.ReadyUntold(order))
        {
            order.toldStage = order.def.stages.Count;
            words += ContractKept(order);
        }
        return words;
    }

    /// <summary>
    /// The seller's friends hear from it that the colony has her (SO18), and what it knows of her: how many tubes of hers count, and that they left empty. Never where she is. The colony
    /// is told that they were. A few looks at each faction, once; nothing from a seller that is no more.
    /// </summary>
    static List<Faction> TellFriends(VesselOrder order, VehiclePawn boat)
    {
        var told = new List<Faction>();
        if (order.seller.defeated) return told;
        foreach (Faction friend in Find.FactionManager.AllFactionsVisible)
        {
            if (friend == order.seller || friend.IsPlayer || friend.defeated || !Friends(order.seller, friend)) continue;
            KnownArms.Learn(friend, boat, VesselSaleDefOf.PhobosSubmarines_WayToldByMakers, told: true, KnownArms.Counted(boat), LoadsKnown.None);
            if (KnownArms.Knows(friend, boat)) told.Add(friend);
        }
        if (Seen.Wants("submarines.makers-friends", boat, told.Count > 0 ? "told" : "none"))
            Seen.Note("submarines.makers-friends", boat, order.seller.Name, told.Count > 0 ? "told" : "none", new List<KeyValuePair<string, double>>
            {
                new("friends", told.Count), new("know", told.Count(f => KnownArms.Knows(f, boat))),
                new("knowWhere", told.Count(f => KnownArms.KnowsWhere(f, boat))), new("makersKnow", KnownArms.Knows(order.seller, boat) ? 1 : 0),
            });
        return told;
    }

    /// <summary>Whether two factions are friends: allies, or on one side of a World War that is still fought.</summary>
    internal static bool Friends(Faction one, Faction other)
    {
        if (one.RelationWith(other, allowNull: true)?.kind == FactionRelationKind.Ally) return true;
        return GameComponent_PhobosWars.Current?.WorldWar is { Fought: true } war && war.SideOf(one) != 0 && war.SideOf(one) == war.SideOf(other);
    }

    /// <summary>A yard has taken the colony's order (SO20): the town tells of it, if it has a radio to tell it by.</summary>
    internal static void Ordered(VesselOrder order) => News(order, "ordered",
        "PhobosVesselNotice_LogOrdered".Translate(VesselSales.Name(order), VesselSales.Seller(order), VesselSales.Town(order)),
        "PhobosVesselNotice_PaperOrdered".Translate(VesselSales.Name(order), VesselSales.Seller(order), VesselSales.Town(order), order.price.ToString("N0").Named("SILVER")));

    static void News(VesselOrder order, string what, string log, string paper)
    {
        Settlement? town = VesselSales.TownOf(order.town, order.seller);
        bool told = BoatNews.Tell(town, order.def.Vessel.label, log, paper, order.price);
        string how = told ? what : "no radio";
        if (Seen.Wants("submarines.boat-news", null, how)) Seen.Note("submarines.boat-news", null, $"{order.seller.Name} at {order.townName}", how);
    }

    /// <summary>
    /// A boat built to order is finished and all of her price is paid (SO21): her makers trust the colony more, as for a treaty kept to its end. Once an order. The sentence her
    /// letter says it in, or empty where nothing was booked.
    /// </summary>
    internal static string ContractKept(VesselOrder order)
    {
        float before = Trust.Of(order.seller, TrustSide.Theirs);
        Trust.Book(order.seller, TrustSide.Theirs, TrustDeed.ContractKept, order.townName);
        float after = Trust.Of(order.seller, TrustSide.Theirs);
        if (Seen.Wants("submarines.contract-kept"))
            Seen.Note("submarines.contract-kept", null, order.seller.Name, null, new List<KeyValuePair<string, double>>
            {
                new("before", before), new("after", after), new("rose", after > before ? 1 : 0), new("weight", Trust.WeightOf(TrustDeed.ContractKept)),
            });
        return after > before ? "\n\n" + "PhobosVesselNotice_Contract".Translate(VesselSales.Seller(order)).Resolve() : "";
    }
}
