using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Trade;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A good the colony's paper may ask for (GZ11, Radio 0.407.0): how much of it the colony should keep, a colonist and at least, counted by the game's own
/// resource counter: one thing, every thing of a category, or the food humans can eat by its nutrition. A caravan that brings it brings the thing, or
/// things of the category. Other modders add goods in XML.
/// </summary>
public class GazetteNeedDef : Def
{
    /// <summary>The thing counted and brought; with a category, the thing the page names when the category has no label of its own.</summary>
    public ThingDef? thing;
    /// <summary>Every thing of this category is counted and may be brought.</summary>
    public ThingCategoryDef? category;
    /// <summary>Counted by the nutrition of the food humans can eat, not by its number.</summary>
    public bool nutrition;
    /// <summary>How much the colony should keep for each of its people, and at least.</summary>
    public float perColonist, least;

    /// <summary>Whether a thing is one this good counts and a caravan may bring.</summary>
    public bool Covers(ThingDef def) => def == thing || category != null && def.IsWithinCategory(category);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (thing == null && category == null) yield return "a need names neither a thing nor a category";
    }
}

/// <summary>What one town knows of the colony's paper (GZ9 to GZ11): the newest issue it got, its subscription, and the copies it bought of the last few issues.</summary>
public sealed class GazetteReader
{
    public int town, known, paidThrough, paid, askAt;
    public bool subscribed;
    /// <summary>Copies bought, by issue, of the last few issues only.</summary>
    public readonly Dictionary<int, int> bought = new();

    const int BoughtKept = 5;

    public void Bought(int issue, int count)
    {
        bought[issue] = (bought.TryGetValue(issue, out int had) ? had : 0) + count;
        foreach (int old in bought.Keys.Where(k => k <= issue - BoughtKept).ToList()) bought.Remove(old);
    }

    public string ToLine() => town + ";" + known + ";" + paidThrough + ";" + paid + ";" + askAt + ";" + (subscribed ? 1 : 0) + ";"
        + string.Join(",", bought.Select(static b => b.Key + ":" + b.Value));

    public static GazetteReader? Parse(string line)
    {
        string[] f = line.Split(';');
        if (f.Length < 7 || !int.TryParse(f[0], out int town)) return null;
        var reader = new GazetteReader { town = town, known = GazetteRule.I(f[1]), paidThrough = GazetteRule.I(f[2]), paid = GazetteRule.I(f[3]), askAt = GazetteRule.I(f[4]), subscribed = f[5] == "1" };
        foreach (string each in f[6].Split(','))
            if (each.Split(':') is { Length: 2 } b) reader.bought[GazetteRule.I(b[0])] = GazetteRule.I(b[1]);
        return reader;
    }
}

/// <summary>How the player has set a good the paper may ask for (GZ11): asked for when short, always, or never.</summary>
public enum GazetteNeedMode
{
    IfShort,
    Always,
    Never,
}

/// <summary>
/// The towns and the colony's paper (Radio 0.407.0; docs/development/colony-gazette.md, slice 4b): the issue read on the evening air (GZ9), towns that
/// subscribe and the copies traders buy (GZ10), and what towns learn from it, the colony's needs and its goods for sale (GZ11). <b>Nothing is rolled</b>,
/// and nothing is made from nothing: what a caravan brings leaves its town's shop.
/// <para>Cost: nothing per tick. Once an issue, a read of each home's resource counter. Once a broadcast evening, the reach list (kept an hour, shared with
/// the station's tab) and a walk over the towns in it. In the trade window, a dictionary look per copy row, and per price a look at a set kept for the
/// session's trader. Once a trader caravan arrives, one look at its town's shop.</para>
/// </summary>
public static class GazetteTowns
{
    static GameComponent_PhobosGazette? Store => GameComponent_PhobosGazette.Current;

    /// <summary>A town's size from smallest (0) to largest (3), from D'thorga Framework's kinds of town; a town as the middle when unknown.</summary>
    public static int SizeOf(Settlement town) => (int)(TownKinds.Of(town)?.Size ?? TownSize.Town);

    static Settlement? TownOf(int id) => Find.WorldObjects.Settlements.FirstOrDefault(town => town.ID == id && !town.Destroyed);

    public static GazetteReader? ReaderOf(Settlement town) => Store?.towns.TryGetValue(town.ID, out GazetteReader? reader) == true ? reader : null;

    static GazetteReader ReaderFor(GameComponent_PhobosGazette store, Settlement town)
    {
        if (!store.towns.TryGetValue(town.ID, out GazetteReader? reader)) store.towns[town.ID] = reader = new GazetteReader { town = town.ID };
        return reader;
    }

    static GazetteIssue? IssueOf(int number) => Store?.issues.FirstOrDefault(i => i.number == number);

    /// <summary>
    /// The front page of the colony's own paper as a town would reprint it in its own (Radio 0.617.0, GZ30): of the newest issue it knows, while that is fresh, and only where it tells of the colony
    /// itself; what befell the world the town has from others. Null for nothing to reprint.
    /// </summary>
    internal static GazetteStory? FrontKnownTo(Settlement town) => Store is { } store && ReaderOf(town) is { } reader && !GazetteRule.IsOld(reader.known, store.lastNumber)
        && IssueOf(reader.known)?.Front is { Section: GazetteSection.Colony } front ? front : null;

    // ---- What an issue asks for and offers (GZ11) ----

    public static GazetteNeedMode ModeOf(GazetteNeedDef need) =>
        Store?.needModes.TryGetValue(need.defName, out int mode) == true ? (GazetteNeedMode)mode : GazetteNeedMode.IfShort;

    /// <summary>The player's setting for a good, in turn: if short, always, never.</summary>
    public static void Cycle(GazetteNeedDef need)
    {
        if (Store is not { } store) return;
        var next = (GazetteNeedMode)(((int)ModeOf(need) + 1) % 3);
        if (next == GazetteNeedMode.IfShort) store.needModes.Remove(need.defName);
        else store.needModes[need.defName] = (int)next;
        store.Changed();
    }

    /// <summary>The page's word for a good the paper asks for, or for a good it offers.</summary>
    public static string LabelOf(string key) =>
        DefDatabase<GazetteNeedDef>.GetNamedSilentFail(key) is { } need ? need.LabelCap.Resolve()
        : DefDatabase<ThingDef>.GetNamedSilentFail(key) is { } thing ? thing.LabelCap.Resolve() : key;

    /// <summary>
    /// Fills an issue's needs and its goods for sale from the colony's homes as they are now: what their resource counters hold against the colony's
    /// people (needs), and the stocks worth the most (for sale). Once an issue.
    /// </summary>
    internal static void Fill(GazetteIssue issue)
    {
        if (Store is not { } store) return;
        List<Map> homes = Find.Maps.Where(static m => m.IsPlayerHome).ToList();
        if (homes.Count == 0) return;
        int people = homes.Sum(static m => m.mapPawns.FreeColonistsCount);
        var counted = new Dictionary<ThingDef, int>();
        foreach (Map home in homes)
            foreach (KeyValuePair<ThingDef, int> each in home.resourceCounter.AllCountedAmounts)
                if (each.Value > 0) counted[each.Key] = (counted.TryGetValue(each.Key, out int had) ? had : 0) + each.Value;
        List<GazetteNeedDef> needs = DefDatabase<GazetteNeedDef>.AllDefsListForReading;
        var stock = needs.Select(need => (need.defName,
            need.nutrition ? homes.Sum(static m => (double)m.resourceCounter.TotalHumanEdibleNutrition) : counted.Where(c => need.Covers(c.Key)).Sum(static c => (double)c.Value),
            (double)Math.Max(need.least, need.perColonist * people))).ToList();
        var always = needs.Where(n => ModeOf(n) == GazetteNeedMode.Always).Select(static n => n.defName).ToList();
        var never = needs.Where(n => ModeOf(n) == GazetteNeedMode.Never).Select(static n => n.defName).ToList();
        issue.wanted.AddRange(GazetteRule.Needs(stock, always, never));
        List<GazetteNeedDef> asked = issue.wanted.Select(static key => DefDatabase<GazetteNeedDef>.GetNamedSilentFail(key)).OfType<GazetteNeedDef>().ToList();
        var worth = counted.Where(c => c.Key != ThingDefOf.Silver && c.Key.tradeability.PlayerCanSell() && !asked.Any(n => n.Covers(c.Key)))
            .Select(static c => (c.Key.defName, (double)(c.Value * c.Key.BaseMarketValue))).Where(static c => c.Item2 >= GazetteRule.PlentyLeastWorth);
        issue.plenty.AddRange(GazetteRule.Plenty(worth, Array.Empty<string>()));
        string variant = always.Count > 0 || never.Count > 0 ? "set" : "worked out";
        if (Seen.Wants("radio.gazette-needs", null, variant))
            Seen.Note("radio.gazette-needs", null, string.Join(", ", issue.wanted) + " / " + string.Join(", ", issue.plenty), variant, new[]
            {
                new KeyValuePair<string, double>("wanted", issue.wanted.Count), new KeyValuePair<string, double>("plenty", issue.plenty.Count),
            });
    }

    // ---- The evening air (GZ9) and subscriptions (GZ10) ----

    /// <summary>
    /// A broadcast evening heard long enough has ended on <paramref name="map"/>: the newest issue was read on it. The colony hears it (its front-page pride),
    /// the towns its stations reach learn it, subscribers in reach get it and pay, and the nearest town not yet asked may write to subscribe.
    /// </summary>
    internal static void OnAir(Pawn reader, Map map)
    {
        if (Store is not { } store || store.Newest is not { } issue) return;
        Gazette.Pride(issue.number);
        var heard = new List<Settlement>();
        foreach (FactionDoctorLink link in RadioDiplomacy.InReach(map))
            if (link.Settlement is { Destroyed: false } town && !town.Faction.HostileTo(Faction.OfPlayer)) heard.Add(town);
        heard.SortBy(town => WorldPlaces.TilesApart(map.Tile, town.Tile));
        var paidBy = new List<string>();
        int silver = 0;
        Settlement? asks = null;
        foreach (Settlement town in heard)
        {
            GazetteReader known = ReaderFor(store, town);
            known.known = Math.Max(known.known, issue.number);
            if (known.subscribed)
            {
                if (known.paidThrough >= issue.number) continue;
                // Radio 0.617.0 (GZ29): papers are swapped, as editors have always swapped theirs.
                TownPapers.Swap(town);
                int fee = GazetteRule.Subscription(SizeOf(town));
                known.paidThrough = issue.number;
                known.paid++;
                paidBy.Add("PhobosGazette_PaidBy".Translate(town.LabelCap.Named("TOWN"), SupplyContracts.Pay(town, fee).Named("PAID")).Resolve());
                silver += fee;
                if (Seen.Wants("radio.gazette-subscription-paid", null))
                    Seen.Note("radio.gazette-subscription-paid", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("silver", fee) });
                if (known.paid % GazetteRule.GoodwillEvery == 0)
                {
                    town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, 1, canSendMessage: false, canSendHostilityLetter: false);
                    Messages.Message("PhobosGazette_Regular".Translate(town.LabelCap.Named("TOWN"), known.paid.Named("ISSUES")).Resolve(), town, MessageTypeDefOf.PositiveEvent);
                    if (Seen.Wants("radio.gazette-goodwill", null)) Seen.Note("radio.gazette-goodwill", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("issues", known.paid) });
                }
            }
            else if (asks == null && known.askAt <= issue.number)
            {
                asks = town;
                known.askAt = issue.number + GazetteRule.AskAgainAfter;
            }
        }
        store.Changed();
        string text = "PhobosGazette_OnAir".Translate(RadioOperators.Name(reader).Named("NAME"), Gazette.Name.Named("PAPER"), issue.number.Named("NUMBER"),
            heard.Count.Named("TOWNS")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        if (paidBy.Count > 0)
        {
            string paid = "PhobosGazette_SubscribersPaid".Translate(issue.number.Named("NUMBER"), silver.Named("SILVER"), paidBy.ToLineList("  - ").Named("TOWNS")).Resolve();
            Messages.Message(paid.Split('\n')[0], MessageTypeDefOf.PositiveEvent, historical: false);
            RadioLog.Add(RadioLogKind.Diplomacy, paid);
        }
        if (Seen.Wants("radio.gazette-air", reader, heard.Count > 0 ? "heard" : "nobody"))
            Seen.Note("radio.gazette-air", reader, Gazette.Name + " #" + issue.number, heard.Count > 0 ? "heard" : "nobody", new[] { new KeyValuePair<string, double>("towns", heard.Count) });
        if (asks != null) Ask(asks);
    }

    static void Ask(Settlement town)
    {
        int fee = GazetteRule.Subscription(SizeOf(town));
        var letter = (ChoiceLetter_PhobosGazetteSubscribe)LetterMaker.MakeLetter(GazetteTownsDefOf.PhobosRadio_GazetteSubscribe);
        letter.Set(town, "PhobosGazette_AskLabel".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            "PhobosGazette_AskText".Translate(town.LabelCap.Named("TOWN"), Gazette.Name.Named("PAPER"), fee.Named("FEE"), GazetteRule.GoodwillEvery.Named("ISSUES")).Resolve());
        letter.EndsAt(Find.TickManager.TicksGame + GenDate.TicksPerDay * GazetteRule.IssueDays);
        Find.LetterStack.ReceiveLetter(letter);
        if (Seen.Wants("radio.gazette-asked", null)) Seen.Note("radio.gazette-asked", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("fee", fee) });
    }

    /// <summary>Why the colony cannot take a town on now, or null.</summary>
    public static string? SubscribeRefusal(Settlement? town) =>
        town is not { Destroyed: false } ? "PhobosGazette_TownGone".Translate().Resolve()
        : town.Faction.HostileTo(Faction.OfPlayer) ? "PhobosGazette_TownHostile".Translate(town.LabelCap.Named("TOWN")).Resolve()
        : ReaderOf(town) is { subscribed: true } ? "PhobosGazette_Already".Translate(town.LabelCap.Named("TOWN")).Resolve()
        : null;

    /// <summary>The colony says yes: the town gets each issue read on the evening air while it is in reach, and pays for each.</summary>
    public static void Subscribe(Settlement town)
    {
        if (SubscribeRefusal(town) != null || Store is not { } store) return;
        ReaderFor(store, town).subscribed = true;
        store.Changed();
        string text = "PhobosGazette_Subscribed".Translate(town.LabelCap.Named("TOWN"), GazetteRule.Subscription(SizeOf(town)).Named("FEE")).Resolve();
        Messages.Message(text, town, MessageTypeDefOf.PositiveEvent);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.gazette-subscribed", null)) Seen.Note("radio.gazette-subscribed", null, town.LabelCap);
    }

    /// <summary>The colony says not now: the town asks again <see cref="GazetteRule.AskAgainAfter"/> issues later.</summary>
    public static void Decline(Settlement town) =>
        Messages.Message("PhobosGazette_Declined".Translate(town.LabelCap.Named("TOWN"), GazetteRule.AskAgainAfter.Named("ISSUES")).Resolve(), town, MessageTypeDefOf.NeutralEvent, historical: false);

    /// <summary>The colony stops sending the paper to a town.</summary>
    public static void End(Settlement town)
    {
        if (Store is not { } store || ReaderOf(town) is not { subscribed: true } reader) return;
        reader.subscribed = false;
        reader.askAt = Gazette.NewestNumber + GazetteRule.AskAgainAfter;
        store.Changed();
        string text = "PhobosGazette_Ended".Translate(town.LabelCap.Named("TOWN")).Resolve();
        Messages.Message(text, town, MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
    }

    /// <summary>The towns that take the paper, nearest name first.</summary>
    public static List<Settlement> Subscribers() => Store?.towns.Values.Where(static r => r.subscribed).Select(static r => TownOf(r.town)).OfType<Settlement>()
        .OrderBy(static t => t.LabelCap.ToString(), StringComparer.CurrentCulture).ToList() ?? new List<Settlement>();

    // ---- Copies to traders (GZ10) ----

    static ITrader? lastTrader;
    static Settlement? lastTown;

    /// <summary>The town a trader speaks for: the town itself, or for a caravan on a map, its faction's town nearest the map. Kept for the trader.</summary>
    public static Settlement? TownOfTrader(ITrader? trader)
    {
        if (trader == null) return null;
        if (ReferenceEquals(trader, lastTrader)) return lastTown;
        lastTrader = trader;
        lastTown = trader switch
        {
            Settlement town => town,
            Pawn { Faction: { } faction, MapHeld: { } map } => Nearest(faction, map.Tile),
            _ => null,
        };
        return lastTown;
    }

    static Settlement? Nearest(Faction faction, PlanetTile tile) => Find.WorldObjects.Settlements.Where(s => s.Faction == faction && !s.Destroyed)
        .OrderBy(s => WorldPlaces.TilesApart(tile, s.Tile)).FirstOrDefault();

    /// <summary>How many more copies of this row's issue the session's town would buy, or -1 for a row that is no copy (no limit).</summary>
    public static int CopiesLeft(Tradeable row)
    {
        if (row.AnyThing is not GazetteCopy copy || TownOfTrader(TradeSession.trader) is not { } town) return -1;
        int bought = ReaderOf(town)?.bought.TryGetValue(copy.Number, out int had) == true ? had : 0;
        return Math.Max(0, GazetteRule.TownCopies(SizeOf(town)) - bought);
    }

    /// <summary>A row has changed hands: copies sold count towards their town's few of that issue, and the town learns the issue.</summary>
    internal static void Sold(Tradeable row)
    {
        // Radio 0.617.0 (GZ31): a town's own paper bought is a paper come.
        if (row.ActionToDo == TradeAction.PlayerBuys && row.AnyThing is TownPaperCopy { Issue: { } bought }) TownPapers.Came(bought, whole: true, PaperWay.Bought);
        if (row.ActionToDo != TradeAction.PlayerSells || row.AnyThing is not GazetteCopy copy || Store is not { } store || TownOfTrader(TradeSession.trader) is not { } town) return;
        int count = Math.Abs(row.CountToTransfer);
        if (count == 0) return;
        GazetteReader reader = ReaderFor(store, town);
        reader.Bought(copy.Number, count);
        reader.known = Math.Max(reader.known, copy.Number);
        store.Changed();
        if (Seen.Wants("radio.gazette-copies-sold", null, copy.Old ? "old" : "fresh"))
            Seen.Note("radio.gazette-copies-sold", null, town.LabelCap + ", #" + copy.Number, copy.Old ? "old" : "fresh", new[] { new KeyValuePair<string, double>("copies", count) });
    }

    // ---- What a town that read it pays and brings (GZ11) ----

    static Settlement? plentyTown;
    static int plentyAt = -1;
    static HashSet<ThingDef> plentyGoods = new();

    /// <summary>
    /// What a town's trader pays more for a good of the colony's: <see cref="GazetteRule.PlentyFactor"/> where the newest issue the town knows, if fresh,
    /// printed it for sale; else 1. Kept for the session's trader a short while, as the trade window asks every frame.
    /// </summary>
    public static float PlentyFactor(ThingDef def)
    {
        if (Store is not { towns.Count: > 0 } store || TownOfTrader(TradeSession.trader) is not { } town) return 1f;
        int now = Find.TickManager.TicksGame;
        if (town != plentyTown || now - plentyAt > GenTicks.TickRareInterval || plentyAt < 0)
        {
            plentyTown = town;
            plentyAt = now;
            plentyGoods = ReaderOf(town) is { } reader && GazetteRule.Fresh(reader.known, store.lastNumber) && IssueOf(reader.known) is { } issue
                ? issue.plenty.Select(static key => DefDatabase<ThingDef>.GetNamedSilentFail(key)).OfType<ThingDef>().ToHashSet() : new HashSet<ThingDef>();
        }
        return plentyGoods.Contains(def) ? GazetteRule.PlentyFactor : 1f;
    }

    /// <summary>
    /// A trader caravan has come in (<paramref name="pawns"/> as the game made them): where its town knows a fresh issue, it brings for each good asked for
    /// a quarter of what its town's shop holds of it, taken out of the shop, and the message says what it brought.
    /// <para>Where the shop's goods cannot be read it brings nothing more and says nothing (Radio 0.572.2). An error must not get out of here: the game would
    /// take the caravan as not come, and send a queued one again at the next tick, and the next.</para>
    /// </summary>
    internal static void CaravanCame(IncidentParms parms, List<Pawn> pawns)
    {
        if (Store is not { towns.Count: > 0 } store || parms.target is not Map map || parms.faction is not { } faction || pawns.Count == 0) return;
        if (Nearest(faction, map.Tile) is not { } town || ReaderOf(town) is not { } reader || !GazetteRule.Fresh(reader.known, store.lastNumber)) return;
        if (IssueOf(reader.known) is not { wanted.Count: > 0 } issue) return;
        Pawn? carrier = pawns.FirstOrDefault(static p => p.GetTraderCaravanRole() == TraderCaravanRole.Carrier && p.inventory != null)
            ?? pawns.FirstOrDefault(static p => p.GetTraderCaravanRole() == TraderCaravanRole.Trader && p.inventory != null);
        if (carrier == null) return;
        SellerGoods.Ask(town.trader, RadioMod.Logger, Asker, stock => Bring(issue, faction, town, carrier, TownGoods.Items(stock)));
    }

    /// <summary>Who asks, as the log names it.</summary>
    const string Asker = "The colony's paper";

    /// <summary>Loads what the issue asks for out of the shop, and says so; how many things were brought.</summary>
    static int Bring(GazetteIssue issue, Faction faction, Settlement town, Pawn carrier, List<Thing> shop)
    {
        var brought = new List<string>();
        var none = new List<string>();
        int total = 0;
        foreach (string key in issue.wanted)
        {
            if (DefDatabase<GazetteNeedDef>.GetNamedSilentFail(key) is not { } need) continue;
            int moved = 0;
            foreach (IGrouping<ThingDef, Thing> kind in shop.Where(t => need.Covers(t.def)).GroupBy(static t => t.def).ToList())
            {
                int left = GazetteRule.Brings(kind.Sum(static t => t.stackCount));
                int Take(Thing stack)
                {
                    int took = left > 0 ? Load(stack, Math.Min(left, stack.stackCount), carrier) : 0;
                    left -= took;
                    return took;
                }
                moved += ReadEachRule.Of(kind, Take, (stack, fault) => SellerGoods.PassedOver(RadioMod.Logger, Asker, town, stack, fault)).Sum(static each => each.Read);
            }
            (moved > 0 ? brought : none).Add(need.label);
            total += moved;
        }
        string text = brought.Count > 0
            ? "PhobosGazette_CaravanBrought".Translate(faction.Name.Named("FACTION"), town.LabelCap.Named("TOWN"), brought.ToCommaList(true).Named("GOODS")).Resolve()
            : "PhobosGazette_CaravanHadNone".Translate(faction.Name.Named("FACTION"), town.LabelCap.Named("TOWN"), none.ToCommaList(true).Named("GOODS")).Resolve();
        Messages.Message(text, new LookTargets(carrier), brought.Count > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.gazette-needs-brought", carrier, brought.Count > 0 ? "brought" : "none"))
            Seen.Note("radio.gazette-needs-brought", carrier, town.LabelCap, brought.Count > 0 ? "brought" : "none", new[] { new KeyValuePair<string, double>("count", total) });
        return total;
    }

    /// <summary>Takes so many off a stack in the shop into the carrier's packs. What the packs do not take, or throw at, is gone: it has left the shop.</summary>
    static int Load(Thing stack, int count, Pawn carrier)
    {
        Thing part = stack.SplitOff(count);
        int took = part.stackCount;
        bool packed = false;
        try { packed = carrier.inventory.innerContainer.TryAdd(part); }
        finally
        {
            if (!packed && !part.Destroyed) part.Destroy();
        }
        return took;
    }

    /// <summary>A plenty sale for the test list: a better price was paid for a good the issue printed for sale.</summary>
    internal static void NotePlenty(Tradeable row)
    {
        if (row.ActionToDo == TradeAction.PlayerSells && row.ThingDef is { } def && PlentyFactor(def) > 1f && Seen.Wants("radio.gazette-plenty-sold", null))
            Seen.Note("radio.gazette-plenty-sold", null, def.defName);
    }
}

/// <summary>A town that heard the paper on the evening air asks for it (GZ10): subscribe, for its fee an issue, or not now.</summary>
public class ChoiceLetter_PhobosGazetteSubscribe : ChoiceLetter_PhobosOffer
{
    Settlement? town;

    public void Set(Settlement from, string label, string text)
    {
        town = from;
        relatedFaction = from.Faction;
        lookTargets = new LookTargets(new GlobalTargetInfo(from));
        Label = label;
        Text = text;
    }

    protected override bool StillOpen => town is { Destroyed: false } && GazetteTowns.ReaderOf(town) is not { subscribed: true };

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            yield return Answer("PhobosGazette_AskYes".Translate(), () => GazetteTowns.Subscribe(town!), GazetteTowns.SubscribeRefusal(town));
            yield return Answer("PhobosGazette_AskNo".Translate(), () => GazetteTowns.Decline(town!));
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref town, "PhobosGazetteAskTown");
    }
}

/// <summary>
/// A trader caravan's pawns, caught as the game makes them (GZ11): the game fills <see cref="IncidentParms.storeGeneratedNeutralPawns"/> when it is given
/// a list, as the traders' calls already ask (<see cref="TraderCalls"/>). A prefix that never skips, and a postfix that hands the caravan to the paper.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_TraderCaravanArrival), "TryExecuteWorker")]
internal static class Patch_TraderCaravanArrival_GazetteNeeds
{
    static void Prefix(IncidentParms parms, out List<Pawn> __state) => __state = parms.storeGeneratedNeutralPawns ??= new List<Pawn>();

    static void Postfix(bool __result, IncidentParms parms, List<Pawn> __state)
    {
        if (__result) GazetteTowns.CaravanCame(parms, __state);
    }
}

/// <summary>
/// The trade window's row of copies of one issue stops at the copies its town would still buy (GZ10). Which bound is the colony's side follows the row's
/// direction, as the game's own <see cref="Tradeable.GetMinimumToTransfer"/> and <see cref="Tradeable.GetMaximumToTransfer"/> do.
/// </summary>
[HarmonyPatch(typeof(Tradeable), nameof(Tradeable.GetMinimumToTransfer))]
internal static class Patch_Tradeable_GetMinimumToTransfer_Gazette
{
    static void Postfix(Tradeable __instance, ref int __result)
    {
        if (__instance.PositiveCountDirection != TransferablePositiveCountDirection.Destination && GazetteTowns.CopiesLeft(__instance) is >= 0 and var left)
            __result = Math.Max(__result, -left);
    }
}

[HarmonyPatch(typeof(Tradeable), nameof(Tradeable.GetMaximumToTransfer))]
internal static class Patch_Tradeable_GetMaximumToTransfer_Gazette
{
    static void Postfix(Tradeable __instance, ref int __result)
    {
        if (__instance.PositiveCountDirection == TransferablePositiveCountDirection.Destination && GazetteTowns.CopiesLeft(__instance) is >= 0 and var left)
            __result = Math.Min(__result, left);
    }
}

[DefOf]
public static class GazetteTownsDefOf
{
    public static LetterDef PhobosRadio_GazetteSubscribe = null!;

    static GazetteTownsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GazetteTownsDefOf));
}
