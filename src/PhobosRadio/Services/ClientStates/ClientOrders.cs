using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Framework;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// An order that another mod gives a client's town (Radio 0.639.0; world industry IN68): it travels as every order does, is weighed as it is sent and again as it arrives, and is then carried out by the mod
/// that registered it (<see cref="ClientOrders.Register"/>). <paramref name="what"/> is that mod's own word for what is asked, and is saved with an order on its way.
/// </summary>
public interface IClientTownOrder
{
    /// <summary>Why it cannot be given now, as a sentence, or null.</summary>
    string? Refusal(ClientState client, Settlement town, string what);
    /// <summary>What it asks, in words that follow "the order".</summary>
    string Text(Settlement town, string what);
    /// <summary>It has arrived. True when it was carried out.</summary>
    bool Do(ClientState client, Settlement town, string what);
}

/// <summary>
/// Orders that travel (Radio 0.411.0; docs/development/client-states-wars-diplomacy.md, CS12, the owner's card of 12 Dec 2026: "All orders; a rider").
/// Every order to a client (an ask, a town handed on, a work, a governor called home, a carrier sent for what a town called for) reaches it by radio
/// where the colony's stations reach one of its towns, said by a colonist at a desk (the best one called there, as every desk feature does,
/// <see cref="RadioDeskCall"/>); else a rider of theirs carries it, at a rider's pace by the distance. It is weighed again when it arrives, since much
/// may change on the way. A carrier sent for a call goes only by radio (the owner's words: "for by radio only").
/// </summary>
public static class ClientOrders
{
    static GameComponent_PhobosClients? Store => ClientStates.Enabled ? GameComponent_PhobosClients.Current : null;
    static ClientFigures F => ClientStates.F;

    // By the word each mod registered. Not saved: they register at start-up.
    static readonly Dictionary<string, IClientTownOrder> townOrders = new();

    /// <summary>Registers a kind of order to a town under a word of the mod's own, which is saved with an order on its way: never rename it.</summary>
    public static void Register(string by, IClientTownOrder order) => townOrders[by] = order;

    /// <summary>Sends such an order to a client's town, by radio or by a rider. Returns why it could not be sent, or null.</summary>
    public static string? SendToTown(ClientState client, Settlement town, string by, string what) => Send(client, new ClientOrder { kind = ClientOrder.Town, town = town.ID, by = by, what = what });

    /// <summary>The same, asked before it is sent.</summary>
    public static string? TownRefusal(ClientState client, Settlement? town, string by, string what) => town is not { Destroyed: false } || town.Faction != client.faction || !townOrders.TryGetValue(by, out IClientTownOrder? order)
        ? "PhobosRadioClients_OrderGone".Translate().Resolve()
        : client.loyalty <= F.asksLoyaltyLeast ? "PhobosRadioClients_TooDisloyal".Translate(client.loyalty.ToString("0").Named("LOYALTY")).Resolve() : order.Refusal(client, town, what);

    /// <summary>Whether one of the colony's homes reaches one of the client's towns by radio now (the region's reach, kept for about an hour).</summary>
    public static bool Reached(ClientState client) => client.faction != null
        && Find.Maps.Any(map => map.IsPlayerHome && RadioDiplomacy.InReach(map).Any(link => link.Settlement.Faction == client.faction));

    /// <summary>The colony's way to a client by radio: the home whose stations reach it, the colonist who would speak and the desk; or why not.</summary>
    public static (Map? Home, Pawn? Caller, Thing? Desk, string? Refused) ByRadio(ClientState client)
    {
        Map? reached = null;
        string? why = null;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || client.faction == null || !RadioDiplomacy.InReach(map).Any(link => link.Settlement.Faction == client.faction)) continue;
            reached ??= map;
            (Pawn? caller, Thing? desk, string? none) = RadioDeskCall.Choose(map, RadioCallNeeds.FactionCall);
            if (caller != null) return (map, caller, desk, null);
            why ??= none;
        }
        return reached == null ? (null, null, null, "PhobosRadioClients_OutOfRadio".Translate(client.Name.Named("CLIENT")).Resolve()) : (reached, null, null, why);
    }

    /// <summary>How long a rider takes between the colony's home and the client's town nearest it, in ticks: faster on its roads (CS9).</summary>
    public static int RiderTicks(ClientState client)
    {
        Map? home = ClientStates.HomeMap(PlanetTile.Invalid);
        return home == null || ClientStates.NearestTown(client, home.Tile) is not { } town ? 0 : RiderTicks(town, home);
    }

    /// <summary>How long a rider takes between one town and the colony's home, in ticks.</summary>
    public static int RiderTicks(Settlement town, Map home) =>
        ClientStateRule.RiderTicks(SpacePath.Apart(town.Tile, home.Tile), ClientWorks.TravelFactor(town), F);

    static Settlement? TownOf(int id) => id < 0 ? null : Find.WorldObjects.Settlements.FirstOrDefault(s => s.ID == id);

    /// <summary>Why an order cannot be given now, or null; weighed when it is sent and again when it arrives.</summary>
    public static string? Refusal(ClientState client, ClientOrder order) => order.kind switch
    {
        ClientOrder.Ask => ClientStates.AskRefusal(client, order.goods >= 1.0),
        ClientOrder.HandOn => TownOf(order.town) is { } town && ClientStates.Of(order.to) is { } to ? ClientStates.HandOnRefusal(town, to) : "PhobosRadioClients_OrderGone".Translate().Resolve(),
        ClientOrder.Work => ClientWorks.Refusal(client, TownOf(order.town), order.work),
        ClientOrder.Recall => ClientStates.RecallRefusal(client),
        ClientOrder.Pickup => ClientCalls.PickupRefusal(client, order.call),
        ClientOrder.War => ClientWars.OrderRefusal(client, order.to),
        ClientOrder.Town => TownRefusal(client, TownOf(order.town), order.by, order.what),
        _ => null,
    };

    /// <summary>What an order says, in words.</summary>
    public static string What(ClientOrder order) => order.kind switch
    {
        ClientOrder.Ask => ClientStates.AskText(new ClientAsk { goods = order.goods, people = order.people }),
        ClientOrder.HandOn => "PhobosRadioClients_OrderHandOn".Translate((TownOf(order.town)?.LabelCap ?? "?").Named("TOWN"), (order.to?.Name ?? "?").Named("TO")).Resolve(),
        ClientOrder.Work => "PhobosRadioClients_OrderWork".Translate((order.work?.label ?? "?").Named("WORK"), (TownOf(order.town)?.LabelCap ?? "?").Named("TOWN")).Resolve(),
        ClientOrder.Recall => "PhobosRadioClients_OrderRecall".Translate().Resolve(),
        ClientOrder.War => "PhobosRadioClients_OrderWar".Translate((order.to?.Name ?? "?").Named("FOE")).Resolve(),
        ClientOrder.Town => TownOf(order.town) is { } at && townOrders.TryGetValue(order.by, out IClientTownOrder? asked) ? asked.Text(at, order.what) : "?",
        _ => "PhobosRadioClients_OrderPickup".Translate().Resolve(),
    };

    /// <summary>The orders to a client still on their way.</summary>
    public static IEnumerable<ClientOrder> OnTheWay(ClientState client) => Store is { } store
        ? store.Orders.Where(o => o.client == client.faction) : Enumerable.Empty<ClientOrder>();

    /// <summary>
    /// Sends an order: by radio, from the desk once the one calling sits there (at once on an open call), else by rider. Returns why it could not be sent,
    /// or null. A carrier for a call goes by radio or not at all.
    /// </summary>
    public static string? Send(ClientState client, ClientOrder order)
    {
        if (Store is not { } store || client.faction == null) return "PhobosRadioClients_Off".Translate().Resolve();
        order.client = client.faction;
        if (Refusal(client, order) is { } no) return no;
        (Map? home, Pawn? caller, Thing? desk, string? refused) = ByRadio(client);
        if (caller != null && home != null)
        {
            order.byRadio = true;
            if (desk != null) return RadioDeskCall.Send(caller, desk, new ClientOrderErrand { order = order });
            Deliver(order, caller);
            return null;
        }
        if (order.kind == ClientOrder.Pickup) return refused;
        int now = Find.TickManager.TicksGame;
        (order.sent, order.arrives) = (now, now + RiderTicks(client));
        store.Orders.Add(order);
        store.Changed();
        Messages.Message("PhobosRadioClients_RiderGoes".Translate(client.Name.Named("CLIENT"), What(order).Named("WHAT"),
            ((order.arrives - now) / (float)GenDate.TicksPerDay).ToString("0.#").Named("DAYS")), MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.client-order", null, "rider"))
            Seen.Note("radio.client-order", null, client.Name + ": " + What(order), "rider", new[] { new KeyValuePair<string, double>("hours", (order.arrives - now) / (double)GenDate.TicksPerHour) });
        return null;
    }

    /// <summary>The order reaches the client and is carried out, if it still may be; else the colony is told why not.</summary>
    internal static void Deliver(ClientOrder order, Pawn? speaker)
    {
        if (ClientStates.Of(order.client) is not { } client) return;
        if (Refusal(client, order) is { } no)
        {
            Messages.Message("PhobosRadioClients_OrderCouldNot".Translate(client.Name.Named("CLIENT"), What(order).Named("WHAT"), no.Named("REASON")), MessageTypeDefOf.NeutralEvent);
            return;
        }
        bool done = order.kind switch
        {
            ClientOrder.Ask => ClientStates.Ask(client, order.goods, order.people, order.bring),
            ClientOrder.HandOn => TownOf(order.town) is { } town && ClientStates.Of(order.to) is { } to && ClientStates.HandOn(town, to),
            ClientOrder.Work => TownOf(order.town) is { } at && order.work != null && ClientWorks.Start(client, at, order.work),
            ClientOrder.Recall => ClientStates.Recall(client),
            ClientOrder.Pickup => ClientCalls.SendPickup(client, order.call),
            ClientOrder.War => order.to != null && ClientWars.Declare(client, order.to),
            ClientOrder.Town => TownOf(order.town) is { } there && townOrders.TryGetValue(order.by, out IClientTownOrder? asked) && asked.Do(client, there, order.what),
            _ => false,
        };
        string how = order.byRadio ? "radio" : "rider";
        if (done && Seen.Wants("radio.client-order", speaker, how + "-given")) Seen.Note("radio.client-order", speaker, client.Name + ": " + What(order), how + "-given");
    }

    /// <summary>Once an hour: the riders that arrive give their word.</summary>
    internal static void Hourly(GameComponent_PhobosClients store)
    {
        int now = Find.TickManager.TicksGame;
        for (int i = store.Orders.Count - 1; i >= 0; i--)
        {
            ClientOrder order = store.Orders[i];
            if (order.arrives > now) continue;
            store.Orders.RemoveAt(i);
            store.Changed();
            Deliver(order, null);
        }
    }
}

/// <summary>An order said over the radio once the colonist calling sits at the desk (CS12).</summary>
public class ClientOrderErrand : DeskErrand
{
    public ClientOrder? order;

    public override string? Run(Pawn pawn, Thing desk)
    {
        if (order == null) return Interrupted(pawn);
        if (Seen.Wants("radio.desk-call", pawn, "client-order")) Seen.Note("radio.desk-call", pawn, (order.client?.Name ?? "?") + " from " + desk.LabelShort, "client-order");
        ClientOrders.Deliver(order, pawn);
        return null;
    }

    public override string Going(Pawn pawn) =>
        "PhobosRadioClients_GoingToDesk".Translate(pawn.LabelShort.Named("PAWN"), (order?.client?.Name ?? "?").Named("CLIENT")).Resolve();

    public override string Interrupted(Pawn pawn) =>
        "PhobosRadioClients_DeskInterrupted".Translate(pawn.LabelShort.Named("PAWN"), (order?.client?.Name ?? "?").Named("CLIENT")).Resolve();

    public override void ExposeData()
    {
        Scribe_Deep.Look(ref order, "PhobosRadio_ClientOrder");
    }
}
