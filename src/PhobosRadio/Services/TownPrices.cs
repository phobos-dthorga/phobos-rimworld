using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.Trade;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One thing on a town's list of prices. Saved.</summary>
public sealed class PriceLine : IExposable
{
    public ThingDef? thing;
    public float price;
    /// <summary>How many the town has of it, or how many the home had to sell when it asked.</summary>
    public int count;
    /// <summary>It comes in better and worse, and this is the least that is asked.</summary>
    public bool from;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref thing, "PhobosThing");
        Scribe_Values.Look(ref price, "PhobosPrice");
        Scribe_Values.Look(ref count, "PhobosCount");
        Scribe_Values.Look(ref from, "PhobosFrom");
    }
}

/// <summary>What a town sells and pays, as it wrote it. Saved: the last from each town.</summary>
public sealed class PriceSheet : IExposable
{
    public Settlement? town;
    /// <summary>When it came, and when the town has new stock, in ticks since the year nought.</summary>
    public long at, restockAt;
    /// <summary>The silver its trader has to buy with.</summary>
    public int silver;
    public List<PriceLine> sells = new(), pays = new();

    public List<PriceLine> Lines(bool buying) => buying ? sells : pays;

    public void ExposeData()
    {
        Scribe_References.Look(ref town, "PhobosTown");
        Scribe_Values.Look(ref at, "PhobosAt");
        Scribe_Values.Look(ref restockAt, "PhobosRestockAt");
        Scribe_Values.Look(ref silver, "PhobosSilver");
        Scribe_Collections.Look(ref sells, "PhobosSells", LookMode.Deep);
        Scribe_Collections.Look(ref pays, "PhobosPays", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        sells ??= new List<PriceLine>();
        pays ??= new List<PriceLine>();
        sells.RemoveAll(static line => line?.thing == null);
        pays.RemoveAll(static line => line?.thing == null);
    }
}

/// <summary>
/// Prices by mail (Radio 0.191.0; docs/development/radio-mail.md, ML23): what a town's trader has and asks, what it pays for what the home has to sell, and the silver it has to pay
/// with. The prices are the game's own, by its own two sums, for the home's best negotiator as they are now. They are written down as they were: the town's stock changes with trade,
/// and is another one altogether when its trader has been resupplied, so a sheet says how old it is.
/// <para>Cost: one sheet when an answer comes: the town's stock once, and at most <see cref="MostPriced"/> things the home has. Nothing after that.</para>
/// <para>What cannot be read is left out (Radio 0.572.2, as on the trade net): one broken item, of the town's or of the home's, costs only its own line, and a
/// town whose goods cannot be made has no list this time.</para>
/// </summary>
public static class TownPrices
{
    /// <summary>The most lines each way, and the most things of the home's that are asked about [authored].</summary>
    const int MostLines = 40, MostPriced = 70;

    static List<PriceSheet> sheets = new();
    /// <summary>Each town's earlier lists (Radio 0.216.0; docs/development/history-views.md, HV5), by its number with "s" for what it sells or "p" for what it pays.</summary>
    static Dictionary<string, PricePast> past = new();

    public static IReadOnlyList<PriceSheet> Sheets => sheets;
    public static int Version { get; private set; }

    public static void Clear()
    {
        sheets = new List<PriceSheet>();
        past = new Dictionary<string, PricePast>();
        Version++;
    }

    public static void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) sheets.RemoveAll(static sheet => sheet.town is not { Destroyed: false });
        Scribe_Collections.Look(ref sheets, "PhobosRadioPriceSheets", LookMode.Deep);
        PastExposeData();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        sheets ??= new List<PriceSheet>();
        sheets.RemoveAll(static sheet => sheet?.town == null);
        // A save from before has the last list of each town, and that is a beginning.
        foreach (PriceSheet sheet in sheets)
            if (PastOf(sheet.town!, buying: true) == null) Remember(sheet);
    }

    public static PriceAge AgeOf(PriceSheet sheet) => AskedRule.AgeOf(sheet.restockAt, Find.TickManager.TicksAbs);

    /// <summary>Why a town could send none, or null.</summary>
    public static string? Refusal(Settlement town) => town.trader is { CanTradeNow: true, TraderKind: not null } ? null : "PhobosRadioAsk_NoTrader".Translate(town.LabelCap.Named("TOWN")).Resolve();

    // ---- The answer ----

    internal static void Answered(SatelliteMailItem item, Map home, Settlement town, string words)
    {
        if (Read(home, town) is not { } sheet)
        {
            PhobosMail.Deliver(RadioMail.Brought(item, RadioMailDefOf.PhobosRadio_Letter, town, home.Parent, item.ReplyBits, "PhobosRadioAsk_PricesSubject".Translate().Resolve(),
                "PhobosRadioAsk_PricesNone".Translate(town.LabelCap.Named("TOWN")).Resolve()));
            return;
        }
        Keep(sheet);
        PhobosMessage message = RadioMail.Brought(item, AskedDefOf.PhobosRadio_Prices, town, home.Parent, item.ReplyBits, "PhobosRadioAsk_PricesSubject".Translate().Resolve(), words);
        message.data = Text(sheet);
        message.note = (sheet.restockAt > 0 ? "PhobosRadioAsk_PricesNote" : "PhobosRadioAsk_PricesNoteNoDate").Translate(town.LabelCap.Named("TOWN"), sheet.silver.Named("SILVER"),
            Mathf.Max(0, (int)(sheet.restockAt - sheet.at)).ToStringTicksToPeriod().Named("TIME")).Resolve();
        PhobosMail.Deliver(message);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioAsk_PricesLog".Translate(town.Label.Named("TOWN")).Resolve());
        if (Seen.Wants("radio.mail-prices"))
            Seen.Note("radio.mail-prices", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("sells", sheet.sells.Count), new KeyValuePair<string, double>("pays", sheet.pays.Count) });
    }

    static string KeyOf(Settlement town, bool buying) => town.ID + (buying ? "s" : "p");

    /// <summary>A town's earlier lists of what it sells, or of what it pays; null where it never sent one.</summary>
    public static PricePast? PastOf(Settlement town, bool buying) => past.TryGetValue(KeyOf(town, buying), out PricePast? held) ? held : null;

    static void Remember(PriceSheet sheet)
    {
        foreach (bool buying in new[] { true, false })
        {
            string key = KeyOf(sheet.town!, buying);
            if (!past.TryGetValue(key, out PricePast? held)) past[key] = held = new PricePast();
            held.Add((int)(sheet.at / RimWorld.GenDate.TicksPerHour), sheet.silver, sheet.Lines(buying).Select(static line => (line.thing!.defName, (double)line.price, line.count)));
        }
    }

    static void PastExposeData()
    {
        Dictionary<string, string>? texts = null;
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            var there = new HashSet<string>(sheets.SelectMany(static sheet => new[] { KeyOf(sheet.town!, true), KeyOf(sheet.town!, false) }));
            foreach (string gone in past.Keys.Where(key => !there.Contains(key)).ToList()) past.Remove(gone);
            texts = past.ToDictionary(static each => each.Key, static each => each.Value.Write());
        }
        Scribe_Collections.Look(ref texts, "PhobosRadioPricePast", LookMode.Value, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.LoadingVars) return;
        past = texts == null ? new Dictionary<string, PricePast>() : texts.ToDictionary(static each => each.Key, static each => PricePast.Read(each.Value));
    }

    /// <summary>For testing: earlier lists for every town that sent one, made up from its last.</summary>
    internal static int MakeUpPast()
    {
        foreach (PriceSheet sheet in sheets)
        {
            long at = sheet.at;
            foreach (bool buying in new[] { true, false }) past.Remove(KeyOf(sheet.town!, buying));
            for (int i = 8; i >= 1; i--)
            {
                PriceLine Earlier(PriceLine line) => new() { thing = line.thing, from = line.from, price = line.price * Rand.Range(0.85f, 1.15f), count = Mathf.RoundToInt(line.count * Rand.Range(0.2f, 1.8f)) };
                Remember(new PriceSheet { town = sheet.town, at = at - i * 12L * RimWorld.GenDate.TicksPerDay, silver = Mathf.RoundToInt(sheet.silver * Rand.Range(0.3f, 1.7f)),
                    sells = sheet.sells.Where(static _ => Rand.Chance(0.7f)).Select(Earlier).ToList(), pays = sheet.pays.Select(Earlier).ToList() });
            }
            Remember(sheet);
        }
        Version++;
        return sheets.Count;
    }

    internal static void Keep(PriceSheet sheet)
    {
        Remember(sheet);
        sheets.RemoveAll(other => other.town == sheet.town);
        sheets.Add(sheet);
        Version++;
    }

    /// <summary>A town's prices have come to the colony by some other letter (Radio 0.196.0: one that was not for it). False where its trader has nothing to say.</summary>
    public static bool Learn(Map home, Settlement town)
    {
        if (Read(home, town) is not { } sheet) return false;
        Keep(sheet);
        return true;
    }

    /// <summary>Whoever of a home's people trades best: whom a price is for.</summary>
    /// <remarks>From a copy (Radio 0.220.1): the game fills that one list afresh whenever anybody asks for it, and working out a stat may ask.</remarks>
    static Pawn? Negotiator(Map home) => home.mapPawns.FreeColonistsSpawned.ToList().Where(static pawn => !pawn.Downed && !pawn.WorkTagIsDisabled(WorkTags.Social))
        .OrderByDescending(static pawn => pawn.GetStatValue(StatDefOf.TradePriceImprovement)).FirstOrDefault();

    /// <summary>Who asks, as the log names it.</summary>
    const string Asker = "Prices by mail";

    /// <summary>
    /// A town's prices now, or null where its trader has nothing to say or its goods cannot be read. It never throws, so whoever asks town after town goes
    /// on to the next.
    /// </summary>
    internal static PriceSheet? Read(Map home, Settlement town) =>
        SellerGoods.Ask(town.trader, RadioMod.Logger, Asker, stock => Sheet(home, town, town.trader!, town.trader!.TraderKind, stock), SellerGoods.Trading);

    static PriceSheet? Sheet(Map home, Settlement town, Settlement_TraderTracker trader, TraderKindDef kind, List<Thing> stock)
    {
        Pawn? negotiator = Negotiator(home);
        float better = negotiator?.GetStatValue(StatDefOf.TradePriceImprovement) ?? 0f, ours = town.TradePriceImprovementOffsetForPlayer;
        long now = Find.TickManager.TicksAbs;
        int restock = trader.NextRestockTick;
        var sheet = new PriceSheet { town = town, at = now, restockAt = restock > 0 ? now + restock - Find.TickManager.TicksGame : 0, silver = stock.Where(static thing => thing?.def == ThingDefOf.Silver).Sum(static thing => thing.stackCount) };

        float Asks(Thing thing) => TradeUtility.GetPricePlayerBuy(thing, kind.PriceTypeFor(thing.def, TradeAction.PlayerBuys).PriceMultiplier(), 1f, better, ours);
        sheet.sells = PriceListRule.Sells(TownGoods.Items(stock).Where(static thing => thing.def.tradeability.TraderCanSell()), MostLines, SellerGoods.GoodOf, Asks,
                static thing => thing.stackCount, (thing, fault) => SellerGoods.PassedOver(RadioMod.Logger, Asker, town, thing, fault))
            .ConvertAll(static line => new PriceLine { thing = line.Good, price = line.Price, count = line.Count, from = Varies(line.Good) });

        // What the home has most of by worth, with whatever it and the trade net ask about.
        Dictionary<ThingDef, int> have = home.resourceCounter.AllCountedAmounts.Where(static each => each.Value > 0).ToDictionary(static each => each.Key, static each => each.Value);
        foreach (ThingDef good in RadioRulesDef.Current.storesWatched.Select(static watched => watched.thing).Concat(RadioRulesDef.Current.tradeNetGoods ?? Enumerable.Empty<ThingDef>()).OfType<ThingDef>())
            have.TryAdd(good, 0);
        PriceLine? Pays(ThingDef thing, int count)
        {
            Thing sample = home.listerThings.ThingsOfDef(thing).FirstOrDefault() ?? ThingMaker.MakeThing(thing, GenStuff.DefaultStuffFor(thing));
            float drugs = negotiator != null && thing.IsNonMedicalDrug ? negotiator.GetStatValue(StatDefOf.DrugSellPriceImprovement) : 0f;
            float animals = negotiator != null && ModsConfig.IdeologyActive && (thing.IsLeather || thing.IsMeat || thing.IsWool) ? negotiator.GetStatValue(StatDefOf.AnimalProductsSellImprovement) : 0f;
            float price = TradeUtility.GetPricePlayerSell(sample, kind.PriceTypeFor(thing, TradeAction.PlayerSells).PriceMultiplier(), 1f, better, ours, drugs, animals);
            // As the game has it: nobody pays more for a thing than they ask.
            return price > 0.01f ? new PriceLine { thing = thing, price = Mathf.Min(price, Asks(sample)), count = count, from = Varies(thing) } : null;
        }
        sheet.pays = ReadEachRule.Of(have.Where(each => each.Key != ThingDefOf.Silver && each.Key.tradeability.PlayerCanSell() && kind.WillTrade(each.Key))
                    .OrderByDescending(static each => each.Key.BaseMarketValue * Math.Max(1, each.Value)).Take(MostPriced), each => Pays(each.Key, each.Value),
                (each, fault) => SellerGoods.PassedOver(RadioMod.Logger, Asker, "what " + town.Label + " would pay for " + each.Key.defName, each.Key, fault))
            .Select(static each => each.Read).OfType<PriceLine>().OrderByDescending(static line => line.price * Math.Max(1, line.count)).Take(MostLines).ToList();
        return sheet.sells.Count + sheet.pays.Count == 0 ? null : sheet;
    }

    static bool Varies(ThingDef thing) => thing.MadeFromStuff || thing.HasComp(typeof(CompQuality));

    // ---- In a letter ----

    /// <summary>The most lines of each sort that stand in the letter itself.</summary>
    public const int InLetter = 8;

    /// <summary>The first lines of a sheet as a letter keeps them: what it says stays as it was, whatever comes after.</summary>
    static string Text(PriceSheet sheet)
    {
        static string Of(IEnumerable<PriceLine> lines) => string.Join(";", lines.Take(InLetter).Select(static line => line.thing!.defName + ":" + line.price.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + ":" + line.count + (line.from ? ":+" : "")));
        return Of(sheet.sells) + "|" + Of(sheet.pays.Where(static line => line.count > 0).Concat(sheet.pays.Where(static line => line.count == 0)));
    }

    /// <summary>The same read back; a thing whose mod is gone is left out.</summary>
    public static (List<PriceLine> Sells, List<PriceLine> Pays) Of(PhobosMessage message)
    {
        static List<PriceLine> Lines(string text)
        {
            var lines = new List<PriceLine>();
            foreach (string each in text.Split(';'))
                if (each.Split(':') is [{ } name, { } price, { } count, ..] parts && DefDatabase<ThingDef>.GetNamedSilentFail(name) is { } thing
                    && float.TryParse(price, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float silver) && int.TryParse(count, out int many))
                    lines.Add(new PriceLine { thing = thing, price = silver, count = many, from = parts.Length > 3 });
            return lines;
        }
        string[] both = message.data.Split('|');
        return both.Length == 2 ? (Lines(both[0]), Lines(both[1])) : (new List<PriceLine>(), new List<PriceLine>());
    }

    /// <summary>A price as the trade window would have it.</summary>
    public static string Text(float price) => price >= 10f ? price.ToString("N0") : price.ToString("0.##");
}
