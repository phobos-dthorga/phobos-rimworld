using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One stake in a pool: the colony's own, or a colonist's slip where <see cref="by"/> is set.</summary>
public sealed class BetStake : IExposable
{
    public bool yes;
    public int silver, account;
    public Pawn? by;
    /// <summary>Who they are, whatever body they live in by the time it is settled.</summary>
    public int person;
    /// <summary>Their name, for the slip once they are gone.</summary>
    public string who = "";
    /// <summary>Whether it is a colonist's, kept apart from <see cref="by"/> so a slip stays one after its owner is gone.</summary>
    public bool slip;

    public void ExposeData()
    {
        Scribe_Values.Look(ref yes, "PhobosYes");
        Scribe_Values.Look(ref silver, "PhobosSilver");
        Scribe_Values.Look(ref account, "PhobosAccount");
        Scribe_Values.Look(ref slip, "PhobosSlip");
        Scribe_Values.Look(ref who, "PhobosWho", "");
        Scribe_Values.Look(ref person, "PhobosPerson");
        // Somebody the game has let go of can't be found again on loading.
        if (Scribe.mode == LoadSaveMode.Saving && by is { Discarded: true }) by = null;
        Scribe_References.Look(ref by, "PhobosBy", saveDestroyedThings: true);
    }
}

/// <summary>One question in one exchange's book (SX26 to SX31): asked as a quadrum turns, settled by the world as the next one does.</summary>
public sealed class BetQuestion : IExposable
{
    public int id, quadrum;
    public BetKind kind;
    /// <summary>The town it is about; the two factions of a peace; who had the town when it was asked.</summary>
    public Settlement? town;
    public Faction? a, b, holder;
    public string name = "", other = "";
    /// <summary>The town whose exchange keeps the book.</summary>
    public Settlement? exchange;
    public string exchangeName = "";
    /// <summary>How often it came true before, of how many times: what the towns' people judge by.</summary>
    public int happened, of;
    /// <summary>-1 while open or closed and waiting, 0 no, 1 yes, 2 nobody can say (stakes given back).</summary>
    public int result = -1;
    public List<BetStake> stakes = new();
    string crowdLine = "";
    /// <summary>Read from the line above when first asked; not saved.</summary>
    [Unsaved] List<CrowdStake>? crowd;

    public List<CrowdStake> Crowd
    {
        get => crowd ??= BetRule.Crowd(crowdLine);
        internal set => (crowd, crowdLine) = (value, BetRule.Line(value));
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosId");
        Scribe_Values.Look(ref quadrum, "PhobosQuadrum");
        Scribe_Values.Look(ref kind, "PhobosKind");
        Scribe_References.Look(ref town, "PhobosTown");
        Scribe_References.Look(ref a, "PhobosA");
        Scribe_References.Look(ref b, "PhobosB");
        Scribe_References.Look(ref holder, "PhobosHolder");
        Scribe_Values.Look(ref name, "PhobosName", "");
        Scribe_Values.Look(ref other, "PhobosOther", "");
        Scribe_References.Look(ref exchange, "PhobosExchange");
        Scribe_Values.Look(ref exchangeName, "PhobosExchangeName", "");
        Scribe_Values.Look(ref happened, "PhobosHappened");
        Scribe_Values.Look(ref of, "PhobosOf");
        Scribe_Values.Look(ref result, "PhobosResult", -1);
        Scribe_Values.Look(ref crowdLine, "PhobosCrowd", "");
        Scribe_Collections.Look(ref stakes!, "PhobosStakes", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        stakes ??= new List<BetStake>();
        stakes.RemoveAll(static each => each == null || each.silver <= 0);
    }
}

/// <summary>
/// The bets (Radio 0.631.0; docs/development/world/stock-market.md, slices sx-s8 and sx-s9): this quadrum's questions at each exchange the colony has an account with, last
/// quadrum's answers, what each person may bet, and those who bet.
/// <para>Cost: nothing per tick. Once an hour a count; once a day the few who bet; once a quadrum up to six questions an exchange. Saved: about 400 bytes a question and 100 a person.</para>
/// </summary>
public sealed class GameComponent_PhobosBetting : GameComponent
{
    public List<BetQuestion> questions = new();
    public List<Bettor> people = new();
    /// <summary>Silver a person may bet in a quadrum; -1 until the player picks, the rules' own.</summary>
    public int allowance = -1;
    /// <summary>All the colony and its people ever staked, and all that came back.</summary>
    public int staked, cameBack;
    int nextId = 1;

    public int Version { get; private set; }

    public GameComponent_PhobosBetting(Game game)
    {
    }

    public static GameComponent_PhobosBetting? Current => RememberedPart.Of<GameComponent_PhobosBetting>(Verse.Current.Game);

    internal int NextId() => nextId++;

    internal void Changed() => Version++;

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        // Three quarters into the hour: after the economy's turn and the market's own look.
        if (now % GenDate.TicksPerHour != GenDate.TicksPerHour / 4 * 3) return;
        Betting.Hourly(this, now / GenDate.TicksPerHour % GenDate.HoursPerDay == 0);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving) foreach (Bettor each in people) if (each.pawn is { Discarded: true }) each.pawn = null;
        Scribe_Collections.Look(ref questions!, "PhobosBetting_Questions", LookMode.Deep);
        Scribe_Collections.Look(ref people!, "PhobosBetting_People", LookMode.Deep);
        Scribe_Values.Look(ref allowance, "PhobosBetting_Allowance", -1);
        Scribe_Values.Look(ref staked, "PhobosBetting_Staked");
        Scribe_Values.Look(ref cameBack, "PhobosBetting_CameBack");
        Scribe_Values.Look(ref nextId, "PhobosBetting_NextId", 1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        questions ??= new List<BetQuestion>();
        questions.RemoveAll(static each => each == null);
        people ??= new List<Bettor>();
        people.RemoveAll(static each => each == null);
        Changed();
    }
}

/// <summary>
/// Betting on what happens (SX26 to SX31). <b>No dice</b>: the towns' people bet by what happened before, and the world settles it. The questions, the pools and the settling
/// are here; the colony's people and the habit are in BettingPeople.cs.
/// </summary>
public static partial class Betting
{
    internal static BetFigures F => RadioRulesDef.Current.bets;

    static EconomyFigures Economy => RadioRulesDef.Current.economy;

    public static bool On => RadioMod.Settings.betting && RadioMod.Settings.livingEconomy && RadioMod.Settings.creditUnions;

    internal static GameComponent_PhobosBetting? Store => GameComponent_PhobosBetting.Current;

    public static IReadOnlyList<BetQuestion> Questions => Store?.questions ?? (IReadOnlyList<BetQuestion>)Array.Empty<BetQuestion>();

    /// <summary>The colony's accounts at towns that keep a book: those that print a paper, as exchanges do.</summary>
    public static IEnumerable<CreditUnionAccount> Exchanges => CreditUnion.Accounts.Where(static each => each.town is { Destroyed: false } town && TownPapers.Prints(town));

    // ---- Time ----

    static double HoursSince(BetQuestion question) => (Find.TickManager.TicksAbs - (double)question.quadrum * GenDate.TicksPerQuadrum) / GenDate.TicksPerHour;

    public static bool IsOpen(BetQuestion question) => question.result < 0 && question.quadrum == GameComponent_PhobosEconomy.QuadrumNow && HoursSince(question) < F.openDays * GenDate.HoursPerDay;

    /// <summary>Ticks until its book closes; 0 once it has.</summary>
    public static int TicksOpen(BetQuestion question) => Math.Max(0, (int)((F.openDays * GenDate.HoursPerDay - HoursSince(question)) * GenDate.TicksPerHour));

    internal static void Hourly(GameComponent_PhobosBetting store, bool daily)
    {
        if (!On)
        {
            // Switched off with bets running: every stake goes back.
            if (store.questions.Any(static each => each.result < 0 && each.stakes.Count > 0)) foreach (BetQuestion each in store.questions.Where(static each => each.result < 0)) Pay(store, each, 2);
            if (store.questions.Count > 0)
            {
                store.questions.Clear();
                store.Changed();
            }
            return;
        }
        // A colony that joins an exchange in a quadrum's first days finds its book open.
        if (OpenDay) foreach (CreditUnionAccount account in Exchanges)
            if (!HasBook(store, account.town!) && CreditUnion.Frozen(account) == null) Open(store, account.town!);
        if (daily) PeopleDaily(store);
    }

    static bool HasBook(GameComponent_PhobosBetting store, Settlement exchange) => store.questions.Any(each => each.exchange == exchange && each.quadrum == GameComponent_PhobosEconomy.QuadrumNow);

    static bool OpenDay => Find.TickManager.TicksAbs % GenDate.TicksPerQuadrum < F.openDays * GenDate.TicksPerDay;

    // ---- The pool ----

    /// <summary>What is on each side now: the towns' slips that have come in, and the colony's.</summary>
    public static (double Yes, double No) Pool(BetQuestion question)
    {
        double hours = question.quadrum < GameComponent_PhobosEconomy.QuadrumNow ? double.MaxValue : HoursSince(question), yes = 0, no = 0;
        foreach (CrowdStake each in question.Crowd)
            if (each.Hour <= hours) (yes, no) = (yes + each.Yes, no + each.No);
        foreach (BetStake each in question.stakes)
            if (each.yes) yes += each.silver;
            else no += each.silver;
        return (yes, no);
    }

    /// <summary>What one silver on this side would bring back as the pool stands, the stake counted in.</summary>
    public static double Odds(BetQuestion question, bool yes, double stake = 0)
    {
        (double y, double n) = Pool(question);
        return BetRule.Odds(yes ? y : n, yes ? n : y, stake, F);
    }

    /// <summary>The silver the colony itself has on a side, its people's slips apart.</summary>
    public static int Yours(BetQuestion question, bool yes) => question.stakes.Where(each => !each.slip && each.yes == yes).Sum(static each => each.silver);

    public static CreditUnionAccount? AccountOf(BetQuestion question) => question.exchange is { } town ? CreditUnion.Of(town) : null;

    /// <summary>Why the colony can't stake this much on it now; null when it can.</summary>
    public static string? Refusal(BetQuestion question, int silver)
    {
        if (!On) return "PhobosBet_Off".Translate().Resolve();
        if (!IsOpen(question)) return "PhobosBet_RefusedClosed".Translate().Resolve();
        if (AccountOf(question) is not { } account) return "PhobosBet_RefusedNoAccount".Translate(question.exchangeName.Named("TOWN")).Resolve();
        if (CreditUnion.Frozen(account) is { } frozen) return frozen;
        int room = F.mostStake - Yours(question, true) - Yours(question, false);
        if (silver > room) return "PhobosBet_RefusedMost".Translate(F.mostStake.Named("MOST"), Math.Max(0, room).Named("ROOM")).Resolve();
        int free = LedgerRule.Free(account.balance, account.share);
        return silver > free ? "PhobosBet_RefusedShort".Translate(account.townName.Named("TOWN"), free.Named("FREE")).Resolve() : null;
    }

    /// <summary>The colony lays a stake; what happened, or why not. There is no taking one back.</summary>
    public static string Stake(BetQuestion question, bool yes, int silver)
    {
        if (Refusal(question, silver) is { } refused) return refused;
        Lay(question, yes, silver, null, AccountOf(question)!);
        string text = "PhobosBet_Laid".Translate(silver.Named("SILVER"), SideText(question, yes).Named("SIDE"), Ask(question).Named("QUESTION")).Resolve();
        if (Seen.Wants("radio.bet-laid", null)) Seen.Note("radio.bet-laid", null, text, null, new[] { new KeyValuePair<string, double>("silver", silver), new KeyValuePair<string, double>("odds", Odds(question, yes)) });
        return text;
    }

    /// <summary>Silver leaves the account for the pool: the exchange holds it apart until the question is settled.</summary>
    static void Lay(BetQuestion question, bool yes, int silver, Pawn? by, CreditUnionAccount account, bool fromAccount = true)
    {
        if (fromAccount)
        {
            CreditUnion.Change(account, -silver, CreditUnionEntry.BetStaked);
            account.vault = Math.Max(0, account.vault - silver);
        }
        int who = by == null ? 0 : Persons.Of(by);
        BetStake? same = question.stakes.Find(each => each.yes == yes && each.person == who && each.slip == (by != null) && each.account == account.id);
        if (same != null) same.silver += silver;
        else question.stakes.Add(new BetStake { yes = yes, silver = silver, by = by, person = who, slip = by != null, who = by?.LabelShortCap ?? "", account = account.id });
        Store!.staked += silver;
        Store.Changed();
    }

    // ---- The turn ----

    /// <summary>The quadrum ended and its figures are in: what was asked is settled and paid, and the next quadrum's books open.</summary>
    internal static void Turn(GameComponent_PhobosEconomy economy)
    {
        if (!On || Store is not { } store) return;
        // Last time's answers have been read by now.
        store.questions.RemoveAll(static each => each.result >= 0);
        var lines = new List<string>();
        int back = 0, laid = 0;
        foreach (BetQuestion question in store.questions)
        {
            int result = Settle(question);
            int stake = question.stakes.Sum(static each => each.silver), paid = Pay(store, question, result);
            if (stake <= 0) continue;
            (back, laid) = (back + paid, laid + stake);
            lines.Add("PhobosBet_ResultLine".Translate(Ask(question).Named("QUESTION"), ResultText(question).Named("RESULT"), stake.Named("STAKED"), paid.Named("BACK")).Resolve());
        }
        if (lines.Count > 0)
        {
            int won = back - laid;
            Find.LetterStack.ReceiveLetter((won >= 0 ? "PhobosBet_LetterWon" : "PhobosBet_LetterLost").Translate(Math.Abs(won).Named("SILVER")),
                "PhobosBet_Letter".Translate(laid.Named("STAKED"), back.Named("BACK")).Resolve() + "\n\n" + string.Join("\n\n", lines), won >= 0 ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent);
            RadioLog.Add(RadioLogKind.World, "PhobosBet_Letter".Translate(laid.Named("STAKED"), back.Named("BACK")).Resolve());
            if (Seen.Wants("radio.bets-settled", null)) Seen.Note("radio.bets-settled", null, lines.Count.ToString(), null, new[] { new KeyValuePair<string, double>("staked", laid), new KeyValuePair<string, double>("back", back) });
        }
        foreach (CreditUnionAccount account in Exchanges)
            if (CreditUnion.Frozen(account) == null) Open(store, account.town!);
        store.Changed();
    }

    /// <summary>What the world says to a question: 1 yes, 0 no, 2 nobody can say.</summary>
    static int Settle(BetQuestion question)
    {
        static int Yes(bool so) => so ? 1 : 0;
        IReadOnlyList<ColonyQuadrum> books = ColonyShares.Store?.Books ?? (IReadOnlyList<ColonyQuadrum>)Array.Empty<ColonyQuadrum>();
        switch (question.kind)
        {
            case BetKind.Peace: return question.a is { defeated: false } a && question.b is { defeated: false } b ? Yes(!FactionWars.AtWar(a, b)) : 2;
            // A town that is no more did not hold.
            case BetKind.Holds: return question.town is { Destroyed: false } held ? Yes((TownHolders.OfOthers(held) ?? held.Faction) == question.holder) : 0;
            case BetKind.ColonyLoses: return books.Count > 0 && books[books.Count - 1].Lost >= 0 ? Yes(books[books.Count - 1].Lost > 0) : 2;
            case BetKind.ColonyPoorer: return Poorer(books, 0) is { } poorer ? Yes(poorer) : 2;
        }
        if (LivingEconomy.Of(question.town) is not { outputs.Count: > 0 } place || question.town!.Destroyed) return 2;
        return question.kind switch
        {
            BetKind.HarvestFails => Yes(place.causes.LastOrDefault() is EconomyCause.Frost or EconomyCause.PoorHarvest),
            BetKind.HardTimes => Yes(place.run.Verdict == EconomyVerdict.Recession),
            BetKind.BetterThanUsual => Yes(place.Gap(Economy) > 0),
            _ => 2,
        };
    }

    /// <summary>Whether the colony earned less in a closed quadrum than in an ordinary one of the year before it; null where there is too little to say.</summary>
    static bool? Poorer(IReadOnlyList<ColonyQuadrum> books, int back)
    {
        double sum = 0;
        int count = 0;
        for (int before = back + 1; before <= back + 4 && books.Count - 1 - before >= 1; before++, count++) sum += ColonyShareRule.LastEarned(books, before);
        return count < 2 ? null : ColonyShareRule.LastEarned(books, back) < sum / count;
    }

    /// <summary>Pays everybody of the colony who was right, or everybody what they staked where nobody can say. What was paid.</summary>
    static int Pay(GameComponent_PhobosBetting store, BetQuestion question, int result)
    {
        (double yes, double no) = Pool(question);
        question.result = result;
        int all = 0;
        foreach (IGrouping<int, BetStake> group in question.stakes.GroupBy(static each => each.account))
        {
            int sum = 0;
            foreach (BetStake stake in group)
            {
                bool right = result == 1 == stake.yes;
                int back = result == 2 ? stake.silver : right ? (int)Math.Round(BetRule.Payout(stake.silver, stake.yes ? yes : no, stake.yes ? no : yes, F)) : 0;
                sum += back;
                if (stake.by is { } pawn) SlipSettled(store, pawn, stake.silver, back, result == 2);
            }
            all += sum;
            if (sum > 0) Give(sum, group.Key);
        }
        store.cameBack += all;
        return all;
    }

    /// <summary>Silver from a pool goes to the account it was staked from, or to the colony's door where that is gone.</summary>
    static void Give(int silver, int id)
    {
        if ((CreditUnion.Accounts.FirstOrDefault(each => each.id == id) ?? CreditUnion.Accounts.OrderByDescending(static each => each.balance).FirstOrDefault()) is { } account)
        {
            account.vault += silver;
            CreditUnion.Change(account, silver, CreditUnionEntry.BetWon);
            return;
        }
        if (Find.AnyPlayerHomeMap is not { } map) return;
        for (int left = silver; left > 0;)
        {
            Thing pile = ThingMaker.MakeThing(ThingDefOf.Silver);
            left -= pile.stackCount = Math.Min(left, ThingDefOf.Silver.stackLimit);
            GenPlace.TryPlaceThing(pile, DropCellFinder.TradeDropSpot(map), map, ThingPlaceMode.Near);
        }
    }

    // ---- Opening a book ----

    sealed record Idea(BetQuestion Question, double Chance);

    /// <summary>
    /// An exchange opens its book for the quadrum: up to six questions about the towns in its reach, their wars and the colony, chosen by their pasts to be the least certain,
    /// each with the towns' stakes to come. The same world always asks the same.
    /// </summary>
    static void Open(GameComponent_PhobosBetting store, Settlement exchange)
    {
        int quadrum = GameComponent_PhobosEconomy.QuadrumNow;
        if (HasBook(store, exchange)) return;
        float reach = Market.F.exchangeTiles;
        List<(Settlement Town, EconomyPlace Place, float Tiles)> near = Find.WorldObjects.Settlements.Where(LivingEconomy.Counts)
            .Select(town => (town, LivingEconomy.Of(town), WorldPlaces.TilesApart(exchange.Tile, town.Tile))).Where(each => each.Item2 is { outputs.Count: > 0 } && each.Item3 <= reach)
            .Select(static each => (each.town, each.Item2!, each.Item3)).OrderBy(static each => each.Item3).ThenBy(static each => each.town.ID).ToList();
        if (near.Count == 0) return;
        var ideas = new List<Idea>();
        void Add(BetKind kind, Settlement? town, int happened, int of, Faction? a = null, Faction? b = null)
        {
            // One exchange asks what no other of the colony's asks already.
            if (store.questions.Any(each => each.quadrum == quadrum && each.kind == kind && each.town == town && each.a == a && each.b == b)) return;
            ideas.Add(new Idea(new BetQuestion
            {
                kind = kind, quadrum = quadrum, town = town, a = a, b = b, holder = town == null ? null : TownHolders.OfOthers(town) ?? town.Faction, name = town?.LabelCap ?? a?.Name ?? "", other = b?.Name ?? "",
                exchange = exchange, exchangeName = exchange.LabelCap, happened = happened, of = of,
            }, BetRule.Chance(happened, of, F)));
        }
        foreach ((Settlement town, EconomyPlace place, float _) in near)
        {
            if (place.causes.Count >= 2 && Grows(town, quadrum)) Add(BetKind.HarvestFails, town, Failed(place), place.causes.Count);
            if (place.verdicts.Count >= 2) Add(BetKind.HardTimes, town, Hard(place), place.verdicts.Count);
            if (place.outputs.Count >= 3) Add(BetKind.BetterThanUsual, town, Better(place), place.outputs.Count - 1);
        }
        Wars(near.Select(static each => each.Town).ToList(), Add);
        if (ColonyShares.Store?.Books is { Count: > 0 } books)
        {
            Add(BetKind.ColonyLoses, null, books.Count(static each => each.Lost > 0), books.Count(static each => each.Lost >= 0));
            int poorer = 0, judged = 0;
            for (int back = 0; back < books.Count; back++)
                if (Poorer(books, back) is { } was) (poorer, judged) = (poorer + (was ? 1 : 0), judged + 1);
            if (judged > 0) Add(BetKind.ColonyPoorer, null, poorer, judged);
        }
        // The least certain first, never twice about one town, and no kind more than twice.
        var chosen = new List<Idea>();
        foreach (Idea idea in ideas.OrderBy(static each => Math.Abs(each.Chance - 0.35)).ThenBy(static each => each.Question.kind).ThenBy(each => each.Question.town?.ID ?? 0))
        {
            if (chosen.Count >= F.questionsEach) break;
            if (idea.Question.town != null && chosen.Any(each => each.Question.town == idea.Question.town) || chosen.Count(each => each.Question.kind == idea.Question.kind) >= 2) continue;
            chosen.Add(idea);
        }
        foreach (Idea idea in chosen)
        {
            idea.Question.id = store.NextId();
            idea.Question.Crowd = near.Select(each => BetRule.Town(LivingEconomy.PeopleOf(each.Town), each.Place.Gap(Economy), BetRule.Belief(idea.Chance, Own(idea.Question.kind, each.Place, idea.Chance), F), each.Tiles, reach, F))
                .GroupBy(static each => each.Hour).OrderBy(static each => each.Key).Select(static each => new CrowdStake(each.Key, each.Sum(static one => one.Yes), each.Sum(static one => one.No))).ToList();
            store.questions.Add(idea.Question);
        }
        store.Changed();
        PlaceHeld(store);
        if (Seen.Wants("radio.book-open", null))
            Seen.Note("radio.book-open", null, exchange.LabelCap + ": " + chosen.Count, null, new[] { new KeyValuePair<string, double>("questions", chosen.Count), new KeyValuePair<string, double>("towns", near.Count) });
    }

    static int Failed(EconomyPlace place) => place.causes.Count(static each => each is EconomyCause.Frost or EconomyCause.PoorHarvest);

    static int Hard(EconomyPlace place) => place.verdicts.Count(static each => each == EconomyVerdict.Recession);

    static int Better(EconomyPlace place)
    {
        int better = 0;
        for (int i = 1; i < place.outputs.Count; i++)
            if (place.outputs[i] > EconomyRule.Trend(place.outputs.GetRange(0, i), Economy)) better++;
        return better;
    }

    /// <summary>What a town's own past says to such a question: people judge others by themselves.</summary>
    static double Own(BetKind kind, EconomyPlace place, double otherwise) => kind switch
    {
        BetKind.HarvestFails => BetRule.Chance(Failed(place), place.causes.Count, F),
        BetKind.HardTimes => BetRule.Chance(Hard(place), place.verdicts.Count, F),
        BetKind.BetterThanUsual => BetRule.Chance(Better(place), place.outputs.Count - 1, F),
        _ => otherwise,
    };

    /// <summary>Whether anything grows at a town in a quadrum: nobody bets on a harvest in the snow.</summary>
    static bool Grows(Settlement town, int quadrum)
    {
        int first = quadrum % 4 * 3;
        for (int i = 0; i < 3; i++)
            if (EconomyRule.Growth(GenTemperature.AverageTemperatureAtTileForTwelfth(town.Tile, (Twelfth)(first + i))) >= 0.3f) return true;
        return false;
    }

    /// <summary>The wars' questions: the town last struck on each losing side, and whether two factions at war make peace.</summary>
    static void Wars(List<Settlement> near, Action<BetKind, Settlement?, int, int, Faction?, Faction?> add)
    {
        if (!FactionWars.Listed || GameComponent_PhobosWars.Current is not { } wars) return;
        int year = GenDate.TicksPerQuadrum * 4, now = Find.TickManager.TicksGame;
        var by = near.GroupBy(static town => TownHolders.OfOthers(town) ?? town.Faction).ToDictionary(static group => group.Key, static group => group.ToList());
        List<Faction> sides = by.Keys.OrderBy(static each => each.loadID).ToList();
        foreach (Faction side in sides)
        {
            if (!sides.Any(other => other != side && FactionWars.AtWar(side, other))) continue;
            if (by[side].OrderByDescending(static town => LivingEconomy.Of(town)?.lastHit ?? -1).ThenBy(static town => town.ID).FirstOrDefault() is not { } town) continue;
            // A year of its towns' quadrums, less those it lost.
            int of = 4 * Math.Max(1, Find.WorldObjects.Settlements.Count(each => each.Faction == side)), lost = wars.Losses.Count(each => each.loser == side && now - each.tick < year);
            // Of one town that is in the front line the past is worse than of all: its own strikes count as well.
            if (LivingEconomy.Of(town) is { lastHit: >= 0 } place && now - place.lastHit < GenDate.TicksPerQuadrum) of = Math.Max(1, of / 4);
            add(BetKind.Holds, town, Math.Max(0, of - lost), of, null, null);
        }
        int ended = wars.Wars.Count(each => each.ended >= 0 && now - each.ended < year), fought = wars.Wars.Where(each => each.ended < 0).Sum(each => Mathf.Clamp((now - each.begun) / GenDate.TicksPerQuadrum, 1, 4));
        for (int i = 0; i < sides.Count; i++)
            for (int j = i + 1; j < sides.Count; j++)
                if (FactionWars.AtWar(sides[i], sides[j])) add(BetKind.Peace, null, ended, ended + fought, sides[i], sides[j]);
    }

    // ---- Words ----

    /// <summary>The question itself: "Will frost or drought spoil Evene's harvest?"</summary>
    public static string Ask(BetQuestion question) => ("PhobosBet_Ask" + question.kind).Translate(question.name.Named("NAME"), question.other.Named("OTHER"), (question.holder?.Name ?? "").Named("HOLDER")).Resolve();

    /// <summary>How the world will settle it, in a sentence.</summary>
    public static string SettledBy(BetQuestion question) => ("PhobosBet_By" + question.kind).Translate(question.name.Named("NAME"), question.other.Named("OTHER"), (question.holder?.Name ?? "").Named("HOLDER")).Resolve();

    public static string SideText(BetQuestion question, bool yes) => (yes ? "PhobosBet_Yes" : "PhobosBet_No").Translate().Resolve();

    public static string ResultText(BetQuestion question) => (question.result switch { 1 => "PhobosBet_Yes", 0 => "PhobosBet_No", 2 => "PhobosBet_Void", _ => "PhobosBet_Waiting" }).Translate().Resolve();

    /// <summary>What people go by: "3 of the last 8 quadrums", or that nobody knows.</summary>
    public static string PastText(BetQuestion question) => question.of <= 0 ? "PhobosBet_PastNone".Translate().Resolve() : question.kind is BetKind.Holds or BetKind.Peace
        ? "PhobosBet_PastWar".Translate(BetRule.Chance(question.happened, question.of, F).ToString("0%").Named("PART")).Resolve()
        : "PhobosBet_Past".Translate(question.happened.Named("COUNT"), question.of.Named("OF")).Resolve();
}
