using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>
/// The world's trade on the air (Radio 0.608.0; docs/development/signals-intelligence-ledger.md; the owner's card si-ledger-deals of 29 Dec 2026: "Read from the deals already kept"). A deal
/// between two towns is talked over three times in the quadrum it is struck and once in each later one it runs, at hours worked out from the deal itself, so nothing is saved twice. It is
/// what makes a town's usual: a great trading town is loud every day.
/// <para>Cost: once a quadrum, and once after a load, a walk of the deals (5,253 in the owner's game) and a sort, kept in memory. A look at some hours then finds its place by halving the list.</para>
/// </summary>
public static class TrafficDeals
{
    static readonly List<(int Tick, IndustryDeal Deal, int Number)> calls = new();
    /// <summary>What became of each call, by its place in the list, once somebody asked (Radio 0.609.0): nothing carried it, or when and on which band it went. The ears ask every few minutes.</summary>
    static readonly Dictionary<int, (int Tick, BandDef Band)?> settled = new();
    static (Game? Game, int DoneFor, int Quadrum, int Deals) madeFor;

    /// <summary>Whether there is any trade to hear: world industry is on and has settled its first deals. Without it no town has a usual.</summary>
    public static bool Kept => WorldIndustry.Book() != null;

    static void Make(IndustryWorld book, int quadrum)
    {
        var now = (Verse.Current.Game, GameComponent_PhobosIndustry.Current?.doneFor ?? -1, quadrum, book.Deals.Deals.Count);
        if (now == madeFor) return;
        madeFor = now;
        calls.Clear();
        settled.Clear();
        PhobosTrafficRulesDef figures = PhobosTrafficRulesDef.Current;
        int begins = (int)((long)quadrum * GenDate.TicksPerQuadrum - Find.TickManager.gameStartAbsTick);
        foreach (IndustryDeal deal in book.Deals.Deals)
        {
            // The book counts a deal from the quadrum just closed as it was settled, so it is struck, and first talked over, in the one after.
            int struck = deal.from + 1;
            if (quadrum < struck || quadrum > deal.until) continue;
            int number = TrafficRule.DealNumber(deal.buyer, deal.seller, deal.family, deal.from);
            foreach (int tick in TrafficRule.DealTimes(number, quadrum, begins, quadrum == struck ? figures.dealCallsStruck : figures.dealCallsRunning, GenDate.TicksPerQuadrum))
                calls.Add((tick, deal, number));
        }
        calls.Sort(static (a, b) => a.Tick != b.Tick ? a.Tick.CompareTo(b.Tick) : a.Number.CompareTo(b.Number));
    }

    static int FirstFrom(int tick)
    {
        int low = 0, high = calls.Count;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (calls[middle].Tick < tick) low = middle + 1;
            else high = middle;
        }
        return low;
    }

    /// <summary>Adds the deals' calls sent within these ticks to a list. Only this quadrum's are known: a look back past its start finds none of the last one's.</summary>
    internal static void Between(int from, int to, List<TrafficMessage> found)
    {
        if (WorldIndustry.Book() is not { } book) return;
        Make(book, LivingEconomyQuadrum);
        int waits = PhobosTrafficRulesDef.Current.waitHours * GenDate.TicksPerHour;
        for (int i = FirstFrom(from - waits); i < calls.Count && calls[i].Tick < to; i++)
        {
            // One known to have gone at another hour, or not at all, costs nothing more.
            if (settled.TryGetValue(i, out (int Tick, BandDef Band)? known) && (known is not { } went || went.Tick < from || went.Tick >= to)) continue;
            if (Sent(i, from, to) is { } message) found.Add(message);
        }
    }

    /// <summary>How many calls a town's deals make this quadrum, buying and selling: its usual, for whoever compares.</summary>
    public static int CallsOf(Settlement town)
    {
        if (WorldIndustry.Book() is not { } book) return 0;
        Make(book, LivingEconomyQuadrum);
        string key = LivingEconomy.KeyOf(town);
        int count = 0;
        foreach ((int _, IndustryDeal deal, int _) in calls)
            if (deal.buyer == key || deal.seller == key) count++;
        return count;
    }

    static int LivingEconomyQuadrum => (int)(Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum);

    static TrafficMessage? Sent(int index, int from, int to)
    {
        (int Tick, IndustryDeal Deal, int Number) call = calls[index];
        // Either end may call the other: which one does comes from the call's own tick, so it is the same after a load.
        bool buyer = (call.Tick & 1) == 0;
        if (WorldIndustry.SettlementOf(call.Deal.buyer) is not { } buys || WorldIndustry.SettlementOf(call.Deal.seller) is not { } sells) return null;
        Settlement speaks = buyer ? buys : sells, hears = buyer ? sells : buys;
        if (SettlementRadios.EndOf(speaks) is not { } end || SettlementRadios.EndOf(hears) is not { } other) return null;
        PhobosTrafficKindDef kind = TrafficDefOf.PhobosTraffic_TradeCall;
        if (!settled.TryGetValue(index, out (int Tick, BandDef Band)? went)) settled[index] = went = TrafficNets.Carry(kind, end, other, call.Tick);
        if (went is not { } sent || sent.Tick < from || sent.Tick >= to) return null;
        return new TrafficMessage(kind, sent.Tick, sent.Band, end, TrafficLedger.Party(speaks), TrafficLedger.Party(hears), -1,
            PhobosTrafficProtectionDef.For(kind, speaks.Faction.def.techLevel), kind.seconds, TrafficEvent.Deal, call.Number, call.Deal.family);
    }
}
