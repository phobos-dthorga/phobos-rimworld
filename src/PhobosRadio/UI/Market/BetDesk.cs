using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>One question on the tote board.</summary>
/// <param name="Yes">Silver on each side now, the colony's counted in.</param>
public sealed record BetLine(int Id, string Exchange, string Ask, string By, string Past, double Yes, double No, double OddsYes, double OddsNo)
{
    public int YoursYes { get; init; }
    public int YoursNo { get; init; }
    public bool Open { get; init; }
}

/// <summary>A slip pinned beside the board: whose it is, what it says, and how it went (-1 waiting, 0 lost, 1 won, 2 given back).</summary>
public sealed record BetSlip(string Ask, string Side, int Silver, string Who, int Result, int Back);

/// <summary>One of the colony's people, as far as betting goes.</summary>
public sealed record BetPerson(int Id, string Name, int Staked, int Won, int Lost, int Stage, string State, bool Barred);

/// <summary>What the tote board is drawn from, and where its clicks go: the game's own, or a scene's.</summary>
public interface IBetDesk
{
    /// <summary>Why there is nothing to bet on, in place of the board; null when there is.</summary>
    string? Closed { get; }
    /// <summary>What the clock beside the board says, in flaps, and the words over it.</summary>
    (string Words, string Flaps) Clock { get; }
    IReadOnlyList<BetLine> Lines();
    IReadOnlyList<BetSlip> Slips();
    IReadOnlyList<BetPerson> People();
    string? Refusal(int id, int silver);
    /// <summary>What this much on a side would bring back, as the pool stands.</summary>
    int Back(int id, bool yes, int silver);
    string Stake(int id, bool yes, int silver);
    IReadOnlyList<int> Allowances { get; }
    int Allowance { get; set; }
    void Bar(int person, bool barred);
}

/// <summary>The tote board over the running game. Presentation only: it words what <see cref="Betting"/> says and hands every click to it.</summary>
public sealed class LiveBetDesk : IBetDesk
{
    public string? Closed
    {
        get
        {
            if (!Betting.On) return "PhobosBet_Off".Translate().Resolve();
            if (Betting.Questions.Any(static each => each.result < 0)) return null;
            if (Betting.Exchanges.Any()) return "PhobosBet_NoneYet".Translate(NextBook.Named("TIME")).Resolve();
            List<string> near = Find.WorldObjects.Settlements.Where(static each => LivingEconomy.Counts(each) && !each.Faction.HostileTo(Faction.OfPlayer) && TownPapers.Prints(each)).OrderBy(static each => Market.Away(each)).Take(3)
                .Select(static each => (string)each.LabelCap).ToList();
            return near.Count == 0 ? "PhobosBet_NoExchange".Translate().Resolve() : "PhobosBet_JoinExchange".Translate(near.ToCommaListOr().Named("TOWNS")).Resolve();
        }
    }

    static string NextBook => Market.TicksToTurn.ToStringTicksToPeriod(allowSeconds: false);

    public (string Words, string Flaps) Clock
    {
        get
        {
            int left = Betting.Questions.Where(static each => each.result < 0).Select(Betting.TicksOpen).DefaultIfEmpty(0).Max();
            bool open = left > 0;
            if (!open) left = Market.TicksToTurn;
            int days = left / GenDate.TicksPerDay, hours = left % GenDate.TicksPerDay / GenDate.TicksPerHour;
            return ((open ? "PhobosBet_ClockCloses" : "PhobosBet_ClockSettled").Translate().Resolve(), "PhobosBet_ClockFlaps".Translate(days.Named("DAYS"), hours.Named("HOURS")).Resolve());
        }
    }

    static BetQuestion? Question(int id) => Betting.Questions.FirstOrDefault(each => each.id == id);

    public IReadOnlyList<BetLine> Lines() => Betting.Questions.Where(static each => each.result < 0).OrderBy(static each => each.exchangeName).ThenBy(static each => each.kind).ThenBy(static each => each.id).Select(static each =>
    {
        (double yes, double no) = Betting.Pool(each);
        return new BetLine(each.id, each.exchangeName, Betting.Ask(each), Betting.SettledBy(each), Betting.PastText(each), yes, no, Betting.Odds(each, true), Betting.Odds(each, false))
        {
            YoursYes = Betting.Yours(each, true), YoursNo = Betting.Yours(each, false), Open = Betting.IsOpen(each),
        };
    }).ToList();

    public IReadOnlyList<BetSlip> Slips() => Betting.Questions.OrderBy(static each => each.result >= 0).SelectMany(static each =>
    {
        (double yes, double no) = Betting.Pool(each);
        return each.stakes.OrderBy(static stake => stake.slip).Select(stake => new BetSlip(Betting.Ask(each), Betting.SideText(each, stake.yes), stake.silver, stake.slip ? stake.who : "",
            each.result < 0 ? -1 : each.result == 2 ? 2 : each.result == 1 == stake.yes ? 1 : 0, (int)Math.Round(BetRule.Payout(stake.silver, stake.yes ? yes : no, stake.yes ? no : yes, Betting.F))));
    }).ToList();

    public IReadOnlyList<BetPerson> People() => Persons.Once(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoSuspended).Where(Betting.May).Select(static pawn =>
    {
        Bettor? record = Betting.Of(pawn);
        int stage = Betting.Stage(pawn);
        return new BetPerson(Persons.Of(pawn), Persons.NameFor(pawn), record?.StakedNow ?? 0, record?.won ?? 0, record?.lost ?? 0, stage,
            stage > 0 ? BettingDefOf.PhobosRadio_BettingHabit.stages[stage - 1].label.CapitalizeFirst() : "", record is { barred: true });
    }).OrderByDescending(static each => each.Stage).ThenByDescending(static each => each.Staked).ThenBy(static each => each.Name).ToList();

    public string? Refusal(int id, int silver) => Question(id) is { } question ? Betting.Refusal(question, silver) : "PhobosBet_RefusedClosed".Translate().Resolve();

    public int Back(int id, bool yes, int silver) => Question(id) is { } question ? (int)Math.Round(Betting.Odds(question, yes, silver) * silver) : 0;

    public string Stake(int id, bool yes, int silver) => Question(id) is { } question ? Betting.Stake(question, yes, silver) : "";

    public IReadOnlyList<int> Allowances => Betting.F.allowances;

    public int Allowance
    {
        get => Betting.Allowance;
        set => Betting.Allowance = value;
    }

    public void Bar(int person, bool barred)
    {
        if (PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoSuspended.FirstOrDefault(each => Persons.Is(each, person)) is { } pawn) Betting.Bar(pawn, barred);
    }
}
