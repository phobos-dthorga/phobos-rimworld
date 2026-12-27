using System;
using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The trade net (Radio 0.122.0; docs/development/radio-life-on-the-air.md, RN26): once a day at the rules' hour, the settlements a home
/// map's stations reach call out what they have plenty of and what they are short of. Whoever is listening logs it, so the player sees who
/// has what without the comms console, and the standing order to ask a trader in prefers a faction heard on that day's net.
/// <para>Plenty: the trade stock's costliest stacks, silver left out. Short of: goods from the rules' list the settlement's trader deals in
/// and holds none of. The stock is the game's own: reading it makes it when first asked, as a visit would, and the game keeps it its usual
/// 30 days.</para>
/// <para>Cost (the record's, stated before building): once a game day a home map: the reach list (kept an hour); for each settlement in
/// reach, one walk over its stock and the rules' goods against its trader kind. Nothing is saved: after a load the net is next heard at its
/// hour.</para>
/// <para>What cannot be read is left out (Radio 0.571.1; test row 916's fault of 27 Dec 2026): a town's goods can be any mod's, and an empty
/// crate among them once threw as the stock was made, which silenced every town and skipped the rest of that hour's radio work. A stack that
/// throws is passed over, and a town that throws is left out of the day's net. The first of each in a session is logged in full.</para>
/// </summary>
public static class RadioTradeNet
{
    /// <summary>When each map last heard the net, and the factions heard on it. Never saved.</summary>
    private static readonly Dictionary<Map, (int Tick, HashSet<Faction> Factions)> heard = new();

    public static void Clear() => heard.Clear();

    /// <summary>Once a game hour: at each home map's hour from the rules, the net.</summary>
    public static void Hourly()
    {
        int hour = RadioRulesDef.Current.tradeNetHour;
        if (hour < 0) return;
        foreach (Map map in Find.Maps)
        {
            if (WorldPlaces.PlayersPlace(map) && GenLocalDate.HourOfDay(map) == hour && RadioNet.For(map).Stations.Count > 0) Hear(map);
        }
    }

    /// <summary>Whether this faction was heard on the map's trade net within the last game day.</summary>
    public static bool HeardToday(Map map, Faction faction) =>
        heard.TryGetValue(map, out var held) && Find.TickManager.TicksGame - held.Tick < GenDate.TicksPerDay && held.Factions.Contains(faction);

    /// <summary>The net on this map now: why nothing was heard, in the player's words, or null when it was.</summary>
    public static string? Hear(Map map)
    {
        var rules = RadioRulesDef.Current;
        var calls = new List<(Faction Faction, Settlement Settlement, string Plenty, string Short)>();
        foreach (FactionDoctorLink link in RadioDiplomacy.InReach(map))
        {
            if (CallOut(link.Settlement, rules) is { } call) calls.Add((link.Faction, link.Settlement, call.Plenty, call.Short));
        }
        if (calls.Count == 0) return "PhobosRadioTrade_NoneInReach".Translate().Resolve();
        string caller = "PhobosRadioTrade_Caller".Translate().Resolve();
        // Every call needs a listener (RN4): nobody listening, the net goes by, and the Log says so.
        if (RadioWatch.Hear(map, caller, "PhobosRadioTrade_What".Translate().Resolve(), "trade net") is not { } listener)
            return "PhobosRadioTrade_Missed".Translate().Resolve();
        var factions = new HashSet<Faction>();
        foreach (var call in calls)
        {
            factions.Add(call.Faction);
            RadioLog.Add(RadioLogKind.World, "PhobosRadioTrade_Line".Translate(call.Faction.Name.Named("FACTION"), call.Settlement.LabelCap.Named("SETTLEMENT"),
                call.Plenty.Named("PLENTY"), call.Short.Named("SHORT")).Resolve());
        }
        heard[map] = (Find.TickManager.TicksGame, factions);
        if (heard.Count > Find.Maps.Count + 2) heard.RemoveAll(pair => !Find.Maps.Contains(pair.Key));
        Messages.Message("PhobosRadioTrade_Heard".Translate(listener.LabelShort.Named("LISTENER"), calls.Count.Named("COUNT")).Resolve(), new LookTargets(listener),
            MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("radio.trade-net", listener))
            Seen.Note("radio.trade-net", listener, string.Join(", ", calls.Select(c => c.Settlement.LabelCap.ToString())), null,
                new[] { new KeyValuePair<string, double>("settlements", calls.Count) });
        return null;
    }

    /// <summary>
    /// What a settlement calls out: its costliest stacks and what it is short of, or null with no trader or nothing to say, or where its goods
    /// cannot be read. It never throws, so whoever asks town after town goes on to the next.
    /// </summary>
    public static (string Plenty, string Short)? CallOut(Settlement settlement, RadioRulesDef rules)
    {
        try
        {
            return WhatItSays(settlement, rules);
        }
        catch (Exception fault)
        {
            // Mostly the game making the stock, which it does when first asked. It throws a half-made stock away by itself, and makes another when next asked.
            RadioMod.Logger.ErrorOnce("Trade net: what " + settlement.Label + " has for sale could not be read, so it is left out and the other towns are still heard: " + fault);
            return null;
        }
    }

    static (string Plenty, string Short)? WhatItSays(Settlement settlement, RadioRulesDef rules)
    {
        if (settlement.trader is not { CanTradeNow: true } trader || trader.TraderKind is null) return null;
        List<string> plenty = TradeNetRule.Costliest(
            trader.StockListForReading.Where(static thing => thing?.def is { category: ThingCategory.Item } def && def != ThingDefOf.Silver), rules.tradeNetPlenty,
            static thing => thing.MarketValue * thing.stackCount,
            static thing => "PhobosRadioTrade_Stack".Translate(thing.LabelNoCount.Named("THING"), thing.stackCount.Named("COUNT")).Resolve(),
            (thing, fault) => RadioMod.Logger.ErrorOnce("Trade net: " + thing.ThingID + " (" + (thing.def.modContentPack?.Name ?? "no mod named") + ") in the goods of "
                + settlement.Label + " could not be read, so it is passed over: " + fault));
        List<string> shortOf = ShortOf(settlement, rules).ConvertAll(static good => good.label);
        if (plenty.Count == 0 && shortOf.Count == 0) return null;
        string nothing = "PhobosRadioTrade_Nothing".Translate().Resolve();
        return (plenty.Count > 0 ? string.Join(", ", plenty) : nothing, shortOf.Count > 0 ? string.Join(", ", shortOf) : nothing);
    }

    /// <summary>
    /// What a settlement is short of (Radio 0.267.0, from the call-out above): goods of the rules' list its trader deals in and has none of, at most the rules' number. None with
    /// no trader. The news letter keeps them, so a reply can offer to send them.
    /// </summary>
    public static List<ThingDef> ShortOf(Settlement settlement, RadioRulesDef rules)
    {
        var shortOf = new List<ThingDef>();
        if (settlement.trader is not { CanTradeNow: true } trader || trader.TraderKind is not { } kind || rules.tradeNetGoods == null) return shortOf;
        List<Thing> stock = trader.StockListForReading;
        // Radio 0.345.0 (MD17 #4): what the colony's orders have left it short of comes first, whatever the rules' list.
        foreach (ThingDef good in MarketMemory.ShortAt(settlement))
        {
            if (shortOf.Count >= rules.tradeNetShort) break;
            shortOf.Add(good);
        }
        foreach (ThingDef good in rules.tradeNetGoods)
        {
            if (shortOf.Contains(good)) continue;
            if (shortOf.Count >= rules.tradeNetShort) break;
            if (!kind.WillTrade(good) || stock.Any(thing => thing?.def == good)) continue;
            shortOf.Add(good);
        }
        return shortOf;
    }
}
