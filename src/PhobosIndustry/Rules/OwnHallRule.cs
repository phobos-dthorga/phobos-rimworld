using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Industry.Rules;

/// <summary>What one of the colony's own halls goes by (D'thorga Industry 0.25.2; docs/development/world/world-industry.md, IN55 to IN74). Every figure is authored [A] unless it says otherwise.</summary>
public class OwnHallFigures
{
    // ---- What a day's work is worth (IN62; the owner's card wi5-pay, 1 Jan 2027: modest, with a setting to raise it) ----
    /// <summary>What somebody adds to goods in a day, in silver: with no skill in it, at the middling skill and at the best.</summary>
    public float worthNone = 12f, worthMiddling = 24f, worthBest = 34f;
    public float middlingSkill = 8f, bestSkill = 20f;
    /// <summary>What a hired hand adds in a day, and is paid.</summary>
    public float hiredWorth = 20f, payPerDay = 15f;
    /// <summary>The part of a day the people of an outpost next door give, as at a pit.</summary>
    public float neighbourShare = 0.5f;
    /// <summary>The most skill a hired hand has: a good that needs more needs somebody of the colony's too.</summary>
    public int hiredSkill = 6;

    // ---- Selling and buying (IN63, IN64) ----
    /// <summary>The least a hall sells for, as a share of what its goods are worth, once carriage is paid: below it they are better kept.</summary>
    public float leastSale = 0.75f;
    /// <summary>The most it pays for what it lacks, carriage and all, as a share of what the goods are worth.</summary>
    public float mostPaid = 1.35f;

    // ---- In a town (IN68, IN69) ----
    /// <summary>The town's share of the profit: the least a new friend takes, at <see cref="friendFrom"/> goodwill, and the least an old ally or a client takes.</summary>
    public float shareNew = 1f / 3f, shareOld = 0.1f;
    public float friendFrom = 20f, friendBest = 100f;
    /// <summary>What silver offered above the least share is worth in goodwill, beside the same silver given as a gift.</summary>
    public float overGoodwill = 0.5f;

    public IEnumerable<string> Errors()
    {
        if (worthNone < 0f || worthMiddling < worthNone || worthBest < worthMiddling || middlingSkill <= 0f || bestSkill <= middlingSkill)
            yield return "a hall's worth must not fall with skill, and middlingSkill must be above 0 and below bestSkill";
        if (hiredWorth < 0f || payPerDay < 0f || neighbourShare is < 0f or > 1f) yield return "hiredWorth and payPerDay must not be below 0, and neighbourShare from 0 to 1";
        if (leastSale is < 0f or > 1f || mostPaid < 1f) yield return "leastSale must be from 0 to 1, and mostPaid not below 1";
        if (shareOld is < 0f or > 1f || shareNew is < 0f or > 1f || shareNew < shareOld || friendBest <= friendFrom) yield return "the town's shares must be from 0 to 1, shareNew not below shareOld, and friendBest above friendFrom";
    }
}

/// <summary>A day's making: whole batches, and the work that goes on into tomorrow, in silver.</summary>
public readonly record struct HallMade(int Batches, double Begun);

/// <summary>
/// A town as a hall's sales or purchases see it: its price beside the goods' worth, what carrying a kilogram costs, how much it still lacks or has to spare of them this quadrum, in silver of worth,
/// and the silver in its shop (for a purchase, none is asked).
/// </summary>
public readonly record struct HallTown(string Key, double Price, double CarriageEach, double Worth, double Silver = double.PositiveInfinity);

/// <summary>Goods that change hands with one town: whole pieces, what the town pays or is paid, and what the carriage comes to.</summary>
public readonly record struct HallDeal(string Town, int Pieces, double Silver, double Carriage);

/// <summary>Why a hall stands still: one reason at a time, the first that holds (IN73).</summary>
public enum HallStop
{
    None,
    /// <summary>It is on ground, or in a town, of somebody hostile.</summary>
    War,
    /// <summary>What makes its goods is no longer in the game.</summary>
    Unknown,
    /// <summary>The player has closed it.</summary>
    Off,
    /// <summary>Its first bay does not stand yet.</summary>
    Building,
    /// <summary>Nobody has said what it should make.</summary>
    NoGood,
    Food,
    Pay,
    Nobody,
    /// <summary>Nobody there is skilled enough for what it makes.</summary>
    Skill,
    Power,
    Inputs,
    Room,
    /// <summary>It has as many as it should keep.</summary>
    Enough,
    /// <summary>A works is being refitted to newer plans (0.31.0).</summary>
    Refit,
    /// <summary>What wore out in a works waits for parts (0.31.0).</summary>
    Parts,
}

/// <summary>How a hall stands, for <see cref="OwnHallRule.Stop"/>.</summary>
/// <param name="Hungry">Those who live there went without food yesterday.</param>
/// <param name="Unpaid">Hands are wanted, and there is no silver for even one.</param>
/// <param name="Wanted">How many more batches it should make.</param>
/// <param name="Fed">How many batches there are goods for, and <paramref name="Room"/> how many there is room for.</param>
/// <param name="Refitting">A works is being changed to newer plans, and <paramref name="Mended"/> whether what wore out in one has been mended.</param>
public readonly record struct HallState(bool War, bool Known, bool Off, bool Built, bool Chosen, bool Hungry, bool Unpaid, bool Anybody, bool Skilled, bool Powered, int Wanted, int Fed, int Room, bool Refitting = false, bool Mended = true);

/// <summary>
/// The sums of a hall of the colony's own (D'thorga Industry 0.25.2; IN55 to IN74). Game-free, with tests, and no chance anywhere. <b>What goes out is worth what went in and the work put into it</b>: so
/// many silver a day for each person, whatever the goods, so no good makes a fortune and no silver comes from nothing. tools/EconomyReplay runs the same rules over a save's past.
/// </summary>
public static class OwnHallRule
{
    /// <summary>What somebody of a skill adds in a day, in silver. <paramref name="pays"/> is the player's setting, 1 as designed.</summary>
    public static double Worth(double skill, OwnHallFigures f, double pays = 1.0)
    {
        skill = Math.Clamp(Clean(skill), 0.0, f.bestSkill);
        double worth = skill <= f.middlingSkill ? f.worthNone + (f.worthMiddling - f.worthNone) * skill / f.middlingSkill
            : f.worthMiddling + (f.worthBest - f.worthMiddling) * (skill - f.middlingSkill) / (f.bestSkill - f.middlingSkill);
        return worth * Clean(pays);
    }

    /// <summary>What a day's work in a hall adds in all: those who live there, the people next door for part of it, and the hired.</summary>
    public static double DayWorth(IEnumerable<double> skills, IEnumerable<double> neighbours, int hired, OwnHallFigures f, double pays = 1.0) =>
        skills.Sum(skill => Worth(skill, f, pays)) + neighbours.Sum(skill => Worth(skill, f, pays)) * f.neighbourShare + Math.Max(0, hired) * (double)f.hiredWorth * Clean(pays);

    /// <summary>What a unit of work adds to goods, in silver, by the game's own sum for what a made thing is worth [the game: <c>StatWorker_MarketValue</c>].</summary>
    public const double WorthOfWork = 0.0036;

    /// <summary>
    /// What the work on one batch is worth, in silver: what comes out less what goes in, and never less than the game's own worth for the recipe's work. So goods worth less than what they are made from can be
    /// made, at a loss, and take as long as their work does; nothing is ever free to make.
    /// </summary>
    /// <param name="work">The recipe's work, in the game's units (60 to a second at a bench).</param>
    public static double WorkOn(double worthOut, double worthIn, double work) => Math.Max(WorthOfWork, Math.Max(Clean(worthOut) - Clean(worthIn), Clean(work) * WorthOfWork));

    /// <summary>What is made in a day: whole batches, by the work put in, and never more than there are goods for or room for. Work on the next batch is kept, up to a whole one.</summary>
    /// <param name="begun">Work kept from before, in silver.</param>
    /// <param name="each">What the work on one batch is worth: its goods less what they are made from.</param>
    public static HallMade Make(double begun, double worth, double each, int fed, int room)
    {
        double all = Clean(begun) + Clean(worth);
        if (!(each > 0.0) || double.IsInfinity(each)) return new HallMade(0, 0.0);
        int most = Math.Max(0, Math.Min(fed, room));
        double could = Math.Floor(all / each + 1e-9);
        int made = could >= most ? most : (int)could;
        return new HallMade(made, Math.Min(each, Math.Max(0.0, all - made * each)));
    }

    /// <summary>How many batches the goods at hand are enough for: the scarcest of them decides.</summary>
    public static int Fed(IEnumerable<(int Have, int Each)> goods)
    {
        int fed = int.MaxValue;
        foreach ((int have, int each) in goods)
            if (each > 0) fed = Math.Min(fed, Math.Max(0, have) / each);
        return fed;
    }

    /// <summary>
    /// Who is sold to, the best paid after carriage first: never more than a town lacks of these goods this quadrum, nor than its shop has silver for, nor for less than
    /// <see cref="OwnHallFigures.leastSale"/> of what they are worth, or than they were made from.
    /// </summary>
    /// <param name="madeFrom">What one piece's materials are worth.</param>
    public static List<HallDeal> Sell(int pieces, double worthEach, double kilogramsEach, double madeFrom, IEnumerable<HallTown> towns, OwnHallFigures f)
    {
        var sold = new List<HallDeal>();
        if (pieces <= 0 || !(worthEach > 0.0)) return sold;
        double least = Math.Max(worthEach * f.leastSale, Clean(madeFrom));
        foreach ((HallTown town, double net) in towns.Select(town => (town, Net: worthEach * town.Price - Clean(kilogramsEach) * town.CarriageEach)).Where(one => one.Net >= least - 1e-9)
            .OrderByDescending(static one => one.Net).ThenBy(static one => one.town.Key, StringComparer.Ordinal))
        {
            double price = worthEach * town.Price;
            int count = Math.Min(Whole(town.Worth / worthEach, pieces), Whole(town.Silver / price, pieces));
            if (count <= 0) continue;
            sold.Add(new HallDeal(town.Key, count, count * price, count * (price - net)));
            if ((pieces -= count) <= 0) break;
        }
        return sold;
    }

    /// <summary>Who is bought from, the cheapest after carriage first: never more than a town has to spare this quadrum, nor than the purse pays for, nor dearer than <see cref="OwnHallFigures.mostPaid"/>.</summary>
    public static List<HallDeal> Buy(int pieces, double worthEach, double kilogramsEach, double purse, IEnumerable<HallTown> towns, OwnHallFigures f)
    {
        var bought = new List<HallDeal>();
        if (pieces <= 0 || !(worthEach > 0.0)) return bought;
        foreach ((HallTown town, double landed) in towns.Select(town => (town, Landed: worthEach * town.Price + Clean(kilogramsEach) * town.CarriageEach)).Where(one => one.Landed <= worthEach * f.mostPaid + 1e-9)
            .OrderBy(static one => one.Landed).ThenBy(static one => one.town.Key, StringComparer.Ordinal))
        {
            int count = Math.Min(Whole(town.Worth / worthEach, pieces), Whole(purse / landed, pieces));
            if (count <= 0) continue;
            double price = worthEach * town.Price;
            bought.Add(new HallDeal(town.Key, count, count * price, count * (landed - price)));
            purse -= count * landed;
            if ((pieces -= count) <= 0) break;
        }
        return bought;
    }

    /// <summary>The least share of the profit a friendly town takes: a third from a new friend to a tenth from an old one, by goodwill.</summary>
    public static double LeastShare(double goodwill, OwnHallFigures f)
    {
        double old = Math.Clamp((Clean(goodwill) - f.friendFrom) / (f.friendBest - f.friendFrom), 0.0, 1.0);
        return f.shareNew + (f.shareOld - f.shareNew) * old;
    }

    /// <summary>What a town gets of a quadrum's profit, and how much of it is above the least it would take. A loss is the colony's own (IN35a).</summary>
    public static (double Share, double Over) TownShare(double profit, double offered, double least)
    {
        if (!(profit > 0.0)) return default;
        least = Math.Clamp(Clean(least), 0.0, 1.0);
        double share = Math.Clamp(Math.Max(Clean(offered), least), 0.0, 1.0);
        return (profit * share, profit * (share - least));
    }

    /// <summary>What a town thinks better of the colony for silver above its least share, in goodwill (0.29.0; IN69): a part of what the same silver given as a gift would do.</summary>
    /// <param name="giftSilver">What a gift takes for one goodwill, in silver [the game's].</param>
    /// <param name="factor">How much a gift still counts at the goodwill there is, 0 to 1 [the game's].</param>
    public static double Thanks(double over, double giftSilver, double factor, OwnHallFigures f) => giftSilver <= 0.0 ? 0.0 : Clean(over) / giftSilver * Math.Clamp(Clean(factor), 0.0, 1.0) * f.overGoodwill;

    /// <summary>Why a hall stands still, the first reason that holds; none while it works.</summary>
    public static HallStop Stop(in HallState now) =>
        now.War ? HallStop.War : !now.Known ? HallStop.Unknown : now.Off ? HallStop.Off : !now.Built ? HallStop.Building : now.Refitting ? HallStop.Refit : !now.Chosen ? HallStop.NoGood
            : !now.Anybody ? now.Hungry ? HallStop.Food : now.Unpaid ? HallStop.Pay : HallStop.Nobody
            : !now.Skilled ? HallStop.Skill : !now.Mended ? HallStop.Parts : !now.Powered ? HallStop.Power : now.Wanted <= 0 ? HallStop.Enough : now.Fed <= 0 ? HallStop.Inputs : now.Room <= 0 ? HallStop.Room : HallStop.None;

    static int Whole(double pieces, int most) => double.IsNaN(pieces) || pieces <= 0.0 ? 0 : pieces >= most ? most : (int)Math.Floor(pieces + 1e-9);

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : Math.Max(0.0, value);
}
