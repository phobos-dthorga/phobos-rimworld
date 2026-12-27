using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// World industry's saved book (Radio 0.518.0; docs/development/world-industry.md, slice 1): each town's usual share met by family (IN13), its usual
/// share brought by its deals (slice 2, piece 6, Radio 0.520.0), and the deals in force with the shortages they pass on (IN16, IN22). Saved as one
/// readable line each; everything else is worked out again.
/// </summary>
public sealed class GameComponent_PhobosIndustry : GameComponent
{
    internal readonly IndustryWorld world = new();
    /// <summary>What the colony itself traded with towns, by family of goods (Radio 0.567.0, YD27 and YD29): the last sixty days.</summary>
    internal readonly ColonyTradeBook trade = new();
    List<string> tradeLines = new();
    /// <summary>The last closed quadrum the pass finished, and the one it is working through with its next step (1 to 4; 0 when idle).</summary>
    internal int doneFor = -1, passFor = -1, step;
    List<string> usualKeys = new(), usualLines = new(), dealLines = new(), pendingLines = new(), priceKeys = new(), priceLines = new(), broughtKeys = new(),
        broughtLines = new(), heardKeys = new(), heardLines = new();
    /// <summary>
    /// The towns that had halls in the last quadrum worked out, with the families those made and used (Radio 0.543.0): saved, so that with the mod that
    /// keeps halls removed, the next pass ends what hung on them without a slump. One line a town, "key=family;family".
    /// </summary>
    internal List<string> hallTowns = new();

    public GameComponent_PhobosIndustry(Game game)
    {
        // A new game or a load (Radio 0.524.1): what the last game heard and worked out goes now, not at this game's first hour, so the
        // Ledger's Industry page never shows another game's towns while this one is paused.
        WorldIndustry.NewGame();
    }

    /// <summary>What the save held of towns heard of, until it is read (<see cref="WorldIndustry.ReadHeard"/>); empty afterwards.</summary>
    internal List<string> HeardKeys => heardKeys;
    internal List<string> HeardLines => heardLines;

    public static GameComponent_PhobosIndustry? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosIndustry>();

    public override void ExposeData()
    {
        base.ExposeData();
        // Lines a load could not read yet are written again as they came, and stay waiting after the save.
        List<string> unreadKeys = heardKeys, unreadLines = heardLines;
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            usualKeys = world.Usual.Keys.ToList();
            usualLines = usualKeys.Select(key => world.Usual[key].ToLine()).ToList();
            dealLines = world.Deals.Deals.Select(IndustryDealLines.Line).ToList();
            pendingLines = world.Deals.Pending.Select(IndustryDealLines.Line).ToList();
            (priceKeys, priceLines) = world.Prices.ToLines();
            broughtKeys = world.BroughtUsual.Keys.ToList();
            broughtLines = broughtKeys.Select(key => world.BroughtUsual[key].ToLine()).ToList();
            (heardKeys, heardLines) = WorldIndustry.HeardLines(heardKeys, heardLines);
            tradeLines = trade.ToLines();
        }
        Scribe_Values.Look(ref doneFor, "PhobosIndustry_DoneFor", -1);
        Scribe_Values.Look(ref passFor, "PhobosIndustry_PassFor", -1);
        Scribe_Values.Look(ref step, "PhobosIndustry_Step");
        Scribe_Collections.Look(ref usualKeys!, "PhobosIndustry_UsualTowns", LookMode.Value);
        Scribe_Collections.Look(ref usualLines!, "PhobosIndustry_Usual", LookMode.Value);
        Scribe_Collections.Look(ref dealLines!, "PhobosIndustry_Deals", LookMode.Value);
        Scribe_Collections.Look(ref pendingLines!, "PhobosIndustry_Pending", LookMode.Value);
        // Slice 2, piece 1 (Radio 0.519.0): each town's price factors, one line a town. An older save has none: every town starts at 1.
        Scribe_Collections.Look(ref priceKeys!, "PhobosIndustry_PriceTowns", LookMode.Value);
        Scribe_Collections.Look(ref priceLines!, "PhobosIndustry_Prices", LookMode.Value);
        // Slice 2, piece 6 (Radio 0.520.0): each town's usual share brought by its deals. An older save has none: each town's first deals set it.
        Scribe_Collections.Look(ref broughtKeys!, "PhobosIndustry_BroughtTowns", LookMode.Value);
        Scribe_Collections.Look(ref broughtLines!, "PhobosIndustry_Brought", LookMode.Value);
        // Radio 0.525.0 (the owner's card rv-heard-saved, "Save it"): what the colony has heard of each town's goods, one line a town, so the
        // Ledger's Industry page reads the same after a load. An older save has none: the page fills again as towns are heard of.
        Scribe_Collections.Look(ref heardKeys!, "PhobosIndustry_HeardTowns", LookMode.Value);
        Scribe_Collections.Look(ref heardLines!, "PhobosIndustry_Heard", LookMode.Value);
        Scribe_Collections.Look(ref hallTowns!, "PhobosIndustry_HallTowns", LookMode.Value);
        // Radio 0.567.0: an older save has none, and starts with nothing traded.
        Scribe_Collections.Look(ref tradeLines!, "PhobosIndustry_ColonyTrade", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            hallTowns ??= new List<string>();
            trade.Restore(tradeLines);
            tradeLines = new List<string>();
            world.Usual.Clear();
            for (int i = 0; i < System.Math.Min(usualKeys?.Count ?? 0, usualLines?.Count ?? 0); i++)
                if (!string.IsNullOrEmpty(usualKeys![i])) world.Usual[usualKeys[i]] = GoodsUsual.FromLine(usualLines![i]);
            world.Deals.Restore((dealLines ?? new List<string>()).Select(IndustryDealLines.Deal).OfType<IndustryDeal>(),
                (pendingLines ?? new List<string>()).Select(IndustryDealLines.Shortfall).OfType<IndustryShortfall>());
            world.Prices.Restore(priceKeys, priceLines);
            world.BroughtUsual.Clear();
            for (int i = 0; i < System.Math.Min(broughtKeys?.Count ?? 0, broughtLines?.Count ?? 0); i++)
                if (!string.IsNullOrEmpty(broughtKeys![i])) world.BroughtUsual[broughtKeys[i]] = GoodsUsual.FromLine(broughtLines![i]);
            // Kept as read until the families are known (they are, but for a load before the game's own start-up has finished), then read once.
            (heardKeys, heardLines) = (heardKeys ?? new List<string>(), heardLines ?? new List<string>());
            WorldIndustry.ReadHeard(this);
        }
        if (Scribe.mode == LoadSaveMode.Saving) (heardKeys, heardLines) = (unreadKeys, unreadLines);
        if (Scribe.mode is LoadSaveMode.Saving or LoadSaveMode.PostLoadInit)
            (usualKeys, usualLines, dealLines, pendingLines, priceKeys, priceLines, broughtKeys, broughtLines) =
                (new List<string>(), new List<string>(), new List<string>(), new List<string>(), new List<string>(), new List<string>(), new List<string>(),
                    new List<string>());
    }
}

/// <summary>
/// World industry's "watch only" pass (Radio 0.518.0; docs/development/world-industry.md, slice 1: IN10 to IN17, IN25 to IN27, IN47), on the living
/// economy's own quadrum pass. After each quadrum turn, one step an hour: (1) every town's goods made and lacked by family, from its output, people, size,
/// tech and ground (<see cref="GoodsTownRule"/>, <see cref="GoodsFamilies"/>, <see cref="GroundSheets"/>), set against its usual; (2) the partner lists,
/// rebuilt only when towns or relations change, with each pair's way of carriage asked only then; (3) the deals settled; (4) delivered, each broken deal
/// told once. The sums are the Framework's <see cref="IndustryWorld"/>, which the tuning replay runs too.
/// <para><b>Nothing here moves a price, stock or a trip</b> (tests/test_world_industry_watch_only.py holds it). <b>Verdicts move through one door</b>
/// since slice 2's piece 6 (Radio 0.520.0): step 4 hands what the deals did to each town to <see cref="LivingEconomy.Felt"/>, which the living economy
/// counts in the next output. What it finds is read by the Ledger's Industry page, for the towns the colony has heard of.</para>
/// <para>Cost: nothing per tick. Each game hour, the ground sheets of the 24th of towns whose hour it is, the first time only (one an hour while
/// [SR]Realistic Ore Generation is active, whose first answer is dear). Once a quadrum, four steps on four hours: 469 towns by 20 families; about
/// 110,000 distances only when the towns or relations changed (about 1.4 ms measured in a test); the settling and deliveries (about 3.4 ms together in a
/// test, on two hours here). To be recorded with perf.py on the owner's game.</para>
/// </summary>
public static class WorldIndustry
{
    static readonly Phobos.Logging.PhobosLog Logger = Phobos.Framework.Logging.Logs.For("D'thorga Signals and Society", "World industry");

    /// <summary>The most broken deals the radio log names in one quadrum; the rest are counted in one line [A].</summary>
    public const int BrokenLinesMost = 5;
    /// <summary>New ground sheets worked out an hour: the 24th of towns whose hour it is, or one while Realistic Ore Generation is active [A].</summary>
    public const int GroundPerHour = 24, GroundPerHourDear = 1;

    static IndustryDealFigures DealFigures => RadioRulesDef.Current.industryDeals;
    static GoodsTownFigures TownFigures => RadioRulesDef.Current.industryTowns;

    /// <summary>Whether world industry runs: its own setting, on the living economy.</summary>
    public static bool Enabled => RadioMod.Settings.worldIndustry && RadioMod.Settings.livingEconomy;

    // Per session, never saved (derived): each town's ground factors and carriage facts, by town id, and what the colony has heard of each town's goods.
    static readonly Dictionary<int, double[]> ground = new();
    static readonly Dictionary<int, (bool Coast, bool Road, bool River)> ways = new();
    static readonly Dictionary<string, Faction> factions = new();
    static readonly Dictionary<(Faction, Faction), bool> hostile = new();
    static readonly Dictionary<string, Settlement> towns = new();
    static readonly Dictionary<string, IndustryHeard> heard = new();
    static World? session;
    // The tick this session's first hour came, and how many towns' ground the last sum knew: both worked out again after a load.
    static int sessionFrom, groundSummed;

    /// <summary>Raised when what the Ledger's Industry page shows changes, so it rebuilds only then.</summary>
    public static int Version { get; private set; }

    /// <summary>What the colony has heard of each town's goods, by town key: the figures of the last pass it heard of the town in, and that quadrum.</summary>
    public static IReadOnlyDictionary<string, IndustryHeard> Heard => heard;

    /// <summary>Forgets everything kept for the game before, as its store is made.</summary>
    internal static void NewGame()
    {
        session = null;
        groundSummed = 0;
        TownWorksNews.NewGame();
        ground.Clear();
        ways.Clear();
        factions.Clear();
        hostile.Clear();
        towns.Clear();
        heard.Clear();
        Version++;
    }

    /// <summary>
    /// What was heard as lines for a save, one a town (Radio 0.525.0): by family key, so a changed list of families reads rightly. Lines a load has
    /// not read yet (no families then) are saved again as they came.
    /// </summary>
    internal static (List<string> Keys, List<string> Lines) HeardLines(List<string> unreadKeys, List<string> unreadLines)
    {
        IReadOnlyList<GoodsFamilyFigures> families = GoodsFamilies.Figures;
        var keys = new List<string>(unreadKeys);
        var lines = new List<string>(unreadLines);
        foreach (KeyValuePair<string, IndustryHeard> each in heard.OrderBy(static pair => pair.Key, System.StringComparer.Ordinal))
        {
            keys.Add(each.Key);
            lines.Add(IndustryHeardLine.Line(each.Value.Quadrum, each.Value.Buys, each.Value.Sells, each.Value.Sums, each.Value.Prices, families));
        }
        return (keys, lines);
    }

    /// <summary>Reads what a save held of towns heard of, once the families are known; a town heard of again since keeps its newer figures.</summary>
    internal static void ReadHeard(GameComponent_PhobosIndustry store)
    {
        if (store.HeardKeys.Count == 0 || GoodsFamilies.Figures.Count == 0) return;
        IReadOnlyList<GoodsFamilyFigures> families = GoodsFamilies.Figures;
        for (int i = 0; i < System.Math.Min(store.HeardKeys.Count, store.HeardLines.Count); i++)
        {
            string key = store.HeardKeys[i];
            if (string.IsNullOrEmpty(key) || heard.ContainsKey(key)
                || !IndustryHeardLine.Read(store.HeardLines[i], families, out int quadrum, out int buys, out int sells, out IndustryTownSums sums, out double[]? prices)) continue;
            heard[key] = new IndustryHeard(quadrum, sums, buys, sells, prices);
        }
        store.HeardKeys.Clear();
        store.HeardLines.Clear();
        Version++;
    }

    /// <summary>One game hour, called from the living economy's own hourly pass after its turn.</summary>
    internal static void Hourly(GameComponent_PhobosEconomy economy)
    {
        if (GameComponent_PhobosIndustry.Current is not { } store) return;
        if (!Enabled)
        {
            // Turned off: the price table goes at once, so prices are the game's; turned on again, they enter a third of the way a quadrum.
            if (store.world.Prices.Count > 0) GoodsPrices.Clear(store);
            return;
        }
        if (GoodsFamilies.Figures.Count == 0) return;
        ReadHeard(store);
        if (session != Find.World)
        {
            session = Find.World;
            sessionFrom = Find.TickManager.TicksGame;
            ground.Clear();
            ways.Clear();
            // What was heard stays (Radio 0.525.0): it was emptied as the game's store was made, and a load has filled it from the save since.
            Version++;
        }
        int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour % GenDate.HoursPerDay;
        WarmGround(hour);
        int closed = economy.Quadrum - 1;
        if (store.step == 0 && closed > store.doneFor && closed >= 0) (store.passFor, store.step) = (closed, 1);
        if (store.step == 0) return;
        try
        {
            Step(store, economy);
        }
        catch (System.Exception e)
        {
            // Watch only: a fault costs this quadrum's figures and nothing else.
            Logger.Error($"World industry's pass for quadrum {store.passFor} stopped at step {store.step}; it waits for the next quadrum. Nothing else moves.", e);
            (store.doneFor, store.step) = (store.passFor, 0);
        }
    }

    // ---- Halls inside towns (slice 3, piece 4; Radio 0.543.0), and places on their land (slice 4, piece 5; Radio 0.560.0) ----

    /// <summary>
    /// Which towns' halls and places the next pass must know of, in case the mod that keeps them is gone by then, each with the families its halls made and
    /// used and its places gave.
    /// </summary>
    static void KeepHallTowns(GameComponent_PhobosIndustry store)
    {
        store.hallTowns.Clear();
        IReadOnlyList<GoodsFamilyFigures> families = GoodsFamilies.Figures;
        foreach (KeyValuePair<string, IndustryTownSums> each in store.world.Sums)
        {
            IEnumerable<string> touched = each.Value.Places.Where(static run => run.Moved > 0.0).Select(static run => run.Family);
            if (each.Value.Halls is { } halls) touched = touched.Concat(families.Where((_, i) => halls.Wants[i] > 0.0 || halls.Made[i] > 0.0).Select(static f => f.Key));
            string all = string.Join(";", touched.Distinct());
            if (all.Length > 0 || each.Value.Halls != null) store.hallTowns.Add(each.Key + "=" + all);
        }
    }

    /// <summary>
    /// Halls and places gone all at once because the mod that kept them is (IN13): the deals that hung on them end as nobody's fault, and their towns take this
    /// quadrum as their usual, so taking the mod out brings no hard times.
    /// </summary>
    static void ForgetHalls(GameComponent_PhobosIndustry store)
    {
        if (IndustryHalls.Kept || IndustryPlaces.Kept || store.hallTowns.Count == 0) return;
        var touched = new Dictionary<string, HashSet<string>>(System.StringComparer.Ordinal);
        foreach (string line in store.hallTowns)
            if (line.IndexOf('=') is > 0 and int at) touched[line.Substring(0, at)] = new HashSet<string>(line.Substring(at + 1).Split(';'), System.StringComparer.Ordinal);
        int ended = store.world.ForgetHalls(touched).Count;
        store.hallTowns.Clear();
        Logger.Info($"No mod keeps towns' halls and places any more: {touched.Count} towns take this quadrum as their usual, and {ended} deals that hung on them ended.");
        if (Seen.Wants("radio.halls-forgotten", null))
            Seen.Note("radio.halls-forgotten", null, touched.Count + " towns", null, new[] { new KeyValuePair<string, double>("deals", ended) });
    }

    /// <summary>What each town's halls did, handed to the mod that keeps them, once the quadrum's deals are delivered.</summary>
    static void HallsRan(GameComponent_PhobosIndustry store)
    {
        if (!IndustryHalls.Kept && !IndustryPlaces.Kept) return;
        store.world.SellHalls(GoodsFamilies.Figures, GoodsFamilies.WorthPerKg);
        TownWorksNews.Quadrum();
        PlacesRan(store);
        if (!IndustryHalls.Kept) return;
        var runs = new Dictionary<int, HallsRun>();
        foreach (KeyValuePair<string, IndustryTownSums> each in store.world.Sums)
            if (each.Value.Halls is { } halls && towns.TryGetValue(each.Key, out Settlement? town)) runs[town.ID] = halls;
        IndustryHalls.Ran(store.passFor, runs);
    }

    /// <summary>
    /// The promise places are built on, read back from the sums (IN24; the owner, card wi4-output): a town with a place makes in all what its output is worth,
    /// and what its halls made. More or less would be silver from nothing. Worked out only with the seen-in-play setting on.
    /// </summary>
    static void NotePlaces(GameComponent_PhobosIndustry store)
    {
        if (!Seen.On) return;
        double worst = 0.0, gave = 0.0;
        int count = 0;
        foreach (IndustryTownSums sums in store.world.Sums.Values)
        {
            if (!sums.Places.Any(static run => run.Moved > 0.0)) continue;
            count++;
            gave += sums.Places.Sum(static run => run.Moved);
            worst = System.Math.Max(worst, System.Math.Abs(sums.Makes.Sum() - (sums.Halls?.Made.Sum() ?? 0.0) - sums.Output));
        }
        bool held = worst < 1.0;
        if (count == 0 || !Seen.WantsResult("radio.place-sums", held)) return;
        Seen.Result("radio.place-sums", held, null, count + " towns", null, new[]
        {
            new KeyValuePair<string, double>("towns", count), new KeyValuePair<string, double>("gave", gave), new KeyValuePair<string, double>("off", worst),
        });
    }

    /// <summary>What each town's places gave, handed to the mod that keeps them (slice 4, piece 5).</summary>
    static void PlacesRan(GameComponent_PhobosIndustry store)
    {
        if (!IndustryPlaces.Kept) return;
        var runs = new Dictionary<int, IReadOnlyList<PlaceRun>>();
        foreach (KeyValuePair<string, IndustryTownSums> each in store.world.Sums)
            if (each.Value.Places.Count > 0 && towns.TryGetValue(each.Key, out Settlement? town)) runs[town.ID] = each.Value.Places;
        IndustryPlaces.Ran(store.passFor, runs);
        NotePlaces(store);
    }

    /// <summary>
    /// The book settled and whole, for a town to weigh a hall by: every town's sums with its ground, and the partner lists; null while they are not at
    /// hand, as on the first day after a load, while the ground sheets are worked out again (with Realistic Ore Generation, whose sheets come one an hour,
    /// that day is all it waits: a town's ground not yet known counts as ordinary). Asked once a day; after a load it sums the towns again once more,
    /// learning nothing.
    /// </summary>
    public static IndustryWorld? Settled()
    {
        if (GameComponent_PhobosIndustry.Current is not { step: 0 } store || Book() is not { } world) return null;
        int known = 0;
        bool cold = false;
        foreach (Settlement town in towns.Values)
            if (ground.ContainsKey(town.ID)) known++;
            else cold = true;
        if (cold && (!RealisticOres.Active || Find.TickManager.TicksGame - sessionFrom < GenDate.TicksPerDay)) return null;
        if (known > groundSummed) Sum(store, learn: false);
        world.UpdatePartners(Hostile, Way, Relations(), DealFigures);
        return world;
    }

    /// <summary>A town's ground factors by family, as its sums use them, or null while they are not known.</summary>
    public static IReadOnlyList<double>? GroundOf(Settlement town) => ground.TryGetValue(town.ID, out double[]? factors) ? factors : null;

    /// <summary>The deals' figures (the rules Def's <c>industryDeals</c>), for what weighs the book as the settling does.</summary>
    public static IndustryDealFigures DealRules => DealFigures;

    /// <summary>The seller whose deal of a family with a town broke last quadrum, or null: why a hall there is short of it.</summary>
    public static Settlement? BrokeWith(Settlement town, string family)
    {
        if (GameComponent_PhobosIndustry.Current is not { } store) return null;
        string key = LivingEconomy.KeyOf(town);
        foreach ((IndustryDeal deal, DealBreak _) in BrokenLately(store.world))
            if (deal.buyer == key && deal.family == family && SettlementOf(deal.seller) is { } seller) return seller;
        return null;
    }

    /// <summary>What a selected town's pane says of its works (the owner, card wi3-reasons-shown): only for a town the colony has heard from.</summary>
    internal static string? MapLine(Settlement town) =>
        IndustryHalls.Kept && Enabled && LivingEconomy.Counts(town) && LivingEconomy.Known(town) ? IndustryHalls.MapLine(town) : null;

    static void Step(GameComponent_PhobosIndustry store, GameComponent_PhobosEconomy economy)
    {
        IndustryWorld world = store.world;
        // After a load part-way through, the towns of step 1 are gone with the session: summed again, learning nothing a second time.
        if (store.step > 1 && world.Towns.Count == 0) Sum(store, learn: false);
        switch (store.step)
        {
            case 1:
                ForgetHalls(store);
                Sum(store, learn: true);
                KeepHallTowns(store);
                store.step = 2;
                break;
            case 2:
                world.UpdatePartners(Hostile, Way, Relations(), DealFigures);
                store.step = 3;
                break;
            case 3:
                (IndustrySettled settled, List<IndustryDeal> ended) = world.Settle(GoodsFamilies.WorthPerKg, store.passFor, DealFigures,
                    RadioMod.Settings.worldIndustryReach, NearYou());
                TellOutOfReach(ended);
                if (Logger.DebugEnabled)
                    Logger.Debug($"Quadrum {store.passFor}: {settled.made.Count} deals made from {settled.offers} offers, {settled.expired.Count} ran out their year; unpriced: {string.Join(", ", settled.unpriced)}.");
                store.step = 4;
                break;
            default:
                IndustryDelivered delivered = world.Deliver(Hostile, Embargo, store.passFor, LivingEconomy.F, DealFigures);
                TellBroken(delivered);
                HallsRan(store);
                GoodsPrices.Build(store);
                // Slice 2, piece 6 (Radio 0.520.0): what the deals did to each town, felt in its next output, through the economy's one door.
                LivingEconomy.Felt(economy, world.Felt(GoodsFamilies.Figures, GoodsFamilies.WorthPerKg, TownFigures));
                Listen(store, economy);
                (store.doneFor, store.step) = (store.passFor, 0);
                if (Seen.Wants("radio.industry-quadrum", null))
                    Seen.Note("radio.industry-quadrum", null, store.passFor.ToString(), null, new[]
                    {
                        new KeyValuePair<string, double>("towns", world.Towns.Count), new KeyValuePair<string, double>("deals", world.Deals.Deals.Count),
                    });
                break;
        }
    }

    /// <summary>
    /// The book as the last pass left it, for what reads it between passes (slice 2, pieces 4 and 5: a party's load, and which trips set out); null with
    /// world industry off or before its first pass. After a load the towns of the last pass are gone with the session, so they are summed again once,
    /// learning nothing a second time, as a pass resumed part-way does. Cost: that sum once a session; nothing after.
    /// </summary>
    internal static IndustryWorld? Book()
    {
        if (!Enabled || GameComponent_PhobosIndustry.Current is not { doneFor: >= 0 } store || GoodsFamilies.Figures.Count == 0) return null;
        if (store.world.Towns.Count == 0 && store.step == 0) Sum(store, learn: false);
        return store.world;
    }

    /// <summary>A summed town of the book by its key, or null (slice 2, piece 4).</summary>
    internal static IndustryTown? TownOf(IndustryWorld world, string key) => world.Towns.Find(town => town.key == key);

    /// <summary>The town a key of the book names, as the last sum found it (slice 2, piece 5: which towns a deal's trip goes between), or null.</summary>
    public static Settlement? SettlementOf(string key) => towns.TryGetValue(key, out Settlement? town) && !town.Destroyed ? town : null;

    /// <summary>The deals the last two quadrums' deliveries broke (slice 2, piece 5: a weekly run ends with its deal, and says why).</summary>
    internal static IEnumerable<(IndustryDeal Deal, DealBreak Reason)> BrokenLately(IndustryWorld world) => world.BrokenLast.Concat(world.BrokenBefore);

    /// <summary>Step 1: each counted town's facts, handed to the Framework's sums.</summary>
    static void Sum(GameComponent_PhobosIndustry store, bool learn)
    {
        towns.Clear();
        factions.Clear();
        hostile.Clear();
        var facts = new List<IndustryTownFacts>();
        float size = Find.WorldGrid.AverageTileSize;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (!LivingEconomy.Counts(town) || LivingEconomy.Of(town) is not { outputs.Count: >= 1 } place) continue;
            Faction holder = TownHolders.OfOthers(town) ?? town.Faction;
            string key = LivingEconomy.KeyOf(town), faction = LivingEconomy.KeyOf(holder);
            towns[key] = town;
            factions[faction] = holder;
            Vector3 at = Find.WorldGrid.GetTileCenter(town.Tile) / System.Math.Max(0.0001f, size);
            facts.Add(new IndustryTownFacts
            {
                Key = key, Faction = faction, X = at.x, Y = at.y, Z = at.z, Output = place.Output, People = LivingEconomy.PeopleOf(town),
                // A town of no known kind counts as a town, the middle of the sizes [A].
                Place = (int)(TownKinds.Of(town)?.Size ?? TownSize.Town), Tech = (int)town.Faction.def.techLevel,
                Ground = ground.TryGetValue(town.ID, out double[]? factors) ? factors : null, Halls = IndustryHalls.At(town.ID),
                Places = IndustryPlaces.Of(town.ID),
            });
        }
        groundSummed = facts.Count(static town => town.Ground != null);
        store.world.SumTowns(facts, GoodsFamilies.Figures, GoodsFamilies.WorthPerKg, store.passFor, TownFigures, learn, IndustryPlaces.Figures);
    }

    /// <summary>The ground sheets of the towns whose hour it is, the first time only, mapped onto the families by their Defs' ground yields.</summary>
    static void WarmGround(int hour)
    {
        int most = RealisticOres.Active ? GroundPerHourDear : GroundPerHour, done = 0;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (done >= most) return;
            if (town.ID % GenDate.HoursPerDay != hour && !RealisticOres.Active || ground.ContainsKey(town.ID) || !LivingEconomy.Counts(town)) continue;
            GroundSheet? sheet = GroundSheets.Of(town.Tile);
            done++;
            var yields = new Dictionary<string, double>(System.StringComparer.Ordinal);
            foreach (GroundYield yield in sheet?.Yields ?? System.Array.Empty<GroundYield>())
                yields[yield.Yield] = System.Math.Max(yields.TryGetValue(yield.Yield, out double had) ? had : 0.0, yield.Share);
            ground[town.ID] = GoodsTownRule.GroundFactors(GoodsFamilies.Figures, yields, TownFigures);
            var surface = Find.WorldGrid[town.Tile] as SurfaceTile;
            ways[town.ID] = (Find.World.CoastDirectionAt(town.Tile).IsValid || yields.ContainsKey(HarbourYield), surface?.Roads is { Count: > 0 },
                surface?.Rivers is { Count: > 0 });
        }
    }

    /// <summary>
    /// "Near you only" (IN18, Radio 0.519.0): whether a town, by key, lies within the deals' reach of a home of the player's, asked once a quadrum in
    /// step 3 with the homes found once.
    /// </summary>
    static System.Func<string, bool> NearYou()
    {
        List<PlanetTile> homes = Find.Maps.Where(static map => map.IsPlayerHome).Select(static map => map.Tile).ToList();
        float reach = (float)DealFigures.reachTiles;
        return key => towns.TryGetValue(key, out Settlement? town) && homes.Any(home => WorldPlaces.TilesApart(home, town.Tile) <= reach);
    }

    /// <summary>Deals ended by a lowered reach, told once in one line of the radio log, not as a fault (IN18).</summary>
    static void TellOutOfReach(List<IndustryDeal> ended)
    {
        if (ended.Count == 0) return;
        RadioLog.Add(RadioLogKind.World, (RadioMod.Settings.worldIndustryReach == IndustryReach.Off ? "PhobosIndustry_ReachOffEnded" : "PhobosIndustry_ReachNearEnded")
            .Translate(ended.Count.Named("COUNT")).Resolve());
    }

    /// <summary>The ground sheet's yield for a harbour (Odyssey's feature): it counts as a coast for carriage.</summary>
    const string HarbourYield = "Harbour";

    /// <summary>Whether two factions, by key, are hostile or at war: kept for the pass.</summary>
    static bool Hostile(string a, string b)
    {
        if (a == b || !factions.TryGetValue(a, out Faction? x) || !factions.TryGetValue(b, out Faction? y)) return false;
        if (hostile.TryGetValue((x, y), out bool known)) return known;
        bool is_ = x.HostileTo(y) || FactionWars.Listed && FactionWars.AtWar(x, y);
        hostile[(x, y)] = hostile[(y, x)] = is_;
        return is_;
    }

    /// <summary>Whether a treaty forbids trade between two factions, by key (<see cref="TreatyBinds.Embargo"/>).</summary>
    static bool Embargo(string a, string b) => a != b && factions.TryGetValue(a, out Faction? x) && factions.TryGetValue(b, out Faction? y)
        && GameComponent_PhobosWars.Current?.BindsEitherWay(x, y, TreatyBinds.Embargo) == true;

    /// <summary>
    /// The factions' relations as one number, so the partner lists are rebuilt when any pair turns hostile or friendly: every pair's hostility, and every
    /// embargo, mixed in key order.
    /// </summary>
    static int Relations()
    {
        List<string> keys = factions.Keys.OrderBy(static key => key, System.StringComparer.Ordinal).ToList();
        unchecked
        {
            int h = 17;
            for (int i = 0; i < keys.Count; i++)
                for (int j = i + 1; j < keys.Count; j++)
                    h = h * 31 + (Hostile(keys[i], keys[j]) ? 1 : 0) + (Embargo(keys[i], keys[j]) ? 2 : 0);
            return h;
        }
    }

    /// <summary>
    /// How goods go between two towns (IN20), asked only when the partner lists are rebuilt: the cheapest way both ends have, harbour to harbour, river to
    /// river, road to road, else overland. An approximation by the two ends, labelled so: no route between them is walked.
    /// </summary>
    static CarriageWay Way(string a, string b)
    {
        if (!towns.TryGetValue(a, out Settlement? x) || !towns.TryGetValue(b, out Settlement? y)
            || !ways.TryGetValue(x.ID, out var p) || !ways.TryGetValue(y.ID, out var q)) return CarriageWay.Overland;
        if (p.Coast && q.Coast) return CarriageWay.Harbour;
        if (p.River && q.River) return CarriageWay.River;
        return p.Road && q.Road ? CarriageWay.Road : CarriageWay.Overland;
    }

    /// <summary>Each broken deal told once (IN21), in the radio log's world news, where the colony knows a town of it; the rest counted in one line.</summary>
    static void TellBroken(IndustryDelivered delivered)
    {
        var told = new HashSet<(string, string, DealBreak)>();
        int lines = 0, more = 0;
        foreach ((IndustryDeal deal, DealBreak reason) in delivered.broken)
        {
            if (!told.Add((deal.buyer, deal.seller, reason))) continue;
            towns.TryGetValue(deal.buyer, out Settlement? buyer);
            towns.TryGetValue(deal.seller, out Settlement? seller);
            if (!(buyer != null && LivingEconomy.Known(buyer)) && !(seller != null && LivingEconomy.Known(seller))) continue;
            if (lines >= BrokenLinesMost) { more++; continue; }
            lines++;
            string families = string.Join(", ", delivered.broken.Where(b => b.Deal.buyer == deal.buyer && b.Deal.seller == deal.seller && b.Reason == reason)
                .Select(b => FamilyLabel(b.Deal.family)).Distinct());
            RadioLog.Add(RadioLogKind.World, "PhobosIndustry_DealBroken".Translate((buyer?.LabelCap ?? "?").Named("BUYER"), (seller?.LabelCap ?? "?").Named("SELLER"),
                families.Named("GOODS"), ReasonText(reason).Named("REASON")).Resolve());
        }
        if (more > 0) RadioLog.Add(RadioLogKind.World, "PhobosIndustry_DealsBrokenMore".Translate(more.Named("COUNT")).Resolve());
        if (lines > 0 && Seen.Wants("radio.industry-broken", null)) Seen.Note("radio.industry-broken", null, delivered.broken[0].Reason.ToString());
    }

    public static string ReasonText(DealBreak reason) => reason switch
    {
        DealBreak.War => "PhobosIndustry_BreakWar".Translate().Resolve(),
        DealBreak.Embargo => "PhobosIndustry_BreakEmbargo".Translate().Resolve(),
        DealBreak.Fallen => "PhobosIndustry_BreakFallen".Translate().Resolve(),
        DealBreak.Occupied => "PhobosIndustry_BreakOccupied".Translate().Resolve(),
        DealBreak.OutOfReach => "PhobosIndustry_BreakOutOfReach".Translate().Resolve(),
        _ => "PhobosIndustry_BreakFailed".Translate().Resolve(),
    };

    /// <summary>A family's label, by its Def's name.</summary>
    public static string FamilyLabel(string family) => DefDatabase<PhobosGoodsFamilyDef>.GetNamedSilentFail(family)?.label ?? family;

    /// <summary>
    /// What the colony heard (IN47, as EC6): a town's figures from this pass are kept for the page when the colony has heard of the town this quadrum or
    /// since (or every town by the economy's setting); a town not heard keeps the figures of the last pass it was, so a far town's figures are old.
    /// </summary>
    static void Listen(GameComponent_PhobosIndustry store, GameComponent_PhobosEconomy economy)
    {
        IndustryWorld world = store.world;
        var buys = new Dictionary<string, int>();
        var sells = new Dictionary<string, int>();
        foreach (IndustryDeal deal in world.Deals.Deals)
        {
            buys[deal.buyer] = (buys.TryGetValue(deal.buyer, out int b) ? b : 0) + 1;
            sells[deal.seller] = (sells.TryGetValue(deal.seller, out int s) ? s : 0) + 1;
        }
        foreach (string gone in heard.Keys.Where(key => !towns.ContainsKey(key)).ToList()) heard.Remove(gone);
        foreach (KeyValuePair<string, IndustryTownSums> each in world.Sums)
        {
            if (!towns.TryGetValue(each.Key, out Settlement? town) || LivingEconomy.Of(town) is not { } place) continue;
            if (!RadioMod.Settings.economyAllKnown && place.heardTo < store.passFor) continue;
            double[]? prices = GoodsPrices.Of(each.Key);
            heard[each.Key] = new IndustryHeard(store.passFor, each.Value, buys.TryGetValue(each.Key, out int b) ? b : 0, sells.TryGetValue(each.Key, out int s) ? s : 0,
                prices == null ? null : (double[])prices.Clone());
        }
        Version++;
    }
}

/// <summary>
/// A town's goods as the colony last heard of them (IN47): the quadrum, its sums, how many deals it buys and sells by, and its price factors by family as
/// heard (slice 2, piece 1, Radio 0.519.0; none where the table had none).
/// </summary>
public sealed record IndustryHeard(int Quadrum, IndustryTownSums Sums, int Buys, int Sells, double[]? Prices = null);
