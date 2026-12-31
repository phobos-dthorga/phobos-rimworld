using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>The figures of betting and of the habit it can grow into (docs/development/world/stock-market.md, SX26 to SX36), every one the agent's for the owner to tune but where it says so.</summary>
public sealed class BetFigures
{
    /// <summary>What the house keeps of every pool (SX26).</summary>
    public float houseShare = 0.15f;
    /// <summary>How many days after the quadrum turns the book stays open (SX28), and the most silver the colony may put on one question.</summary>
    public float openDays = 5f;
    public int mostStake = 200;
    /// <summary>How many questions one exchange's book holds at most.</summary>
    public int questionsEach = 6;
    /// <summary>Silver a person in the towns round the exchange stakes on one question in an ordinary quadrum (SX27); a town above its usual stakes more, one below it less.</summary>
    public float crowdPerHead = 0.2f;
    /// <summary>How much of what a town thinks of another comes from its own past: people judge others by themselves.</summary>
    public float crowdOwnPast = 0.3f;
    /// <summary>The least and the most chance anybody gives a thing.</summary>
    public float chanceLeast = 0.03f, chanceMost = 0.97f;

    /// <summary>Silver on one of a colonist's slips; what each may bet in a quadrum until the player changes it (the owner's card of 1 Jan 2027: 10 silver); and the sums the player may choose.</summary>
    public int slip = 5, allowance = 10;
    public List<int> allowances = new() { 0, 5, 10, 25, 50 };
    /// <summary>The most slips one person fills in a quadrum: a larger allowance makes larger slips.</summary>
    public int slipsMost = 5;

    /// <summary>How a habit grows (SX34): with each bet, and with each silver lost.</summary>
    public float habitBet = 0.05f, habitSilver = 0.001f;
    /// <summary>How it fades (SX36): each day once this many days have passed without a bet, and with each talk; a friend's talk counts for more.</summary>
    public float habitFade = 0.004f, habitTalk = 0.04f, habitFriend = 1.75f;
    public int habitQuietDays = 3;
    /// <summary>How much faster it grows in somebody who has had it before.</summary>
    public float habitAgain = 1.5f;
    /// <summary>Where it shows, where they can't leave it alone, and where it rules their days.</summary>
    public float habitShows = 0.2f, habitStrong = 0.5f, habitWorst = 0.8f;
    /// <summary>Days without a bet before somebody with a habit feels low for it, and between two talks about it.</summary>
    public int habitWantsDays = 3, habitTalkDays = 3;
    /// <summary>The silver somebody takes from the store at a breakdown, at the least and at the worst (the owner's card of 1 Jan 2027: by how bad the habit is).</summary>
    public int breakLeast = 50, breakMost = 500;
}

/// <summary>What a question asks (SX29 to SX31). Saved by number: never renumber one.</summary>
public enum BetKind
{
    /// <summary>Will frost or a poor harvest be what holds a town back most?</summary>
    HarvestFails = 0,
    /// <summary>Will a town be in hard times when the quadrum turns?</summary>
    HardTimes = 1,
    /// <summary>Will a town make more than its usual?</summary>
    BetterThanUsual = 2,
    /// <summary>Will a town at war still be in the same hands?</summary>
    Holds = 3,
    /// <summary>Will two factions at war have made peace?</summary>
    Peace = 4,
    /// <summary>Will the colony lose anybody?</summary>
    ColonyLoses = 5,
    /// <summary>Will the colony earn less than it usually does?</summary>
    ColonyPoorer = 6,
}

/// <summary>One town's stakes on one question, and the hour after the book opened at which they come in.</summary>
public readonly record struct CrowdStake(int Hour, double Yes, double No);

/// <summary>
/// A pool, game-free (SX26 to SX28): everybody's stakes go in, the house keeps its part, and whoever was right shares the rest by what they staked. Nobody sets the odds,
/// so a large stake spoils its own. <b>No dice</b>: the towns' people bet by what has happened before, and the world settles it.
/// </summary>
public static class BetRule
{
    /// <summary>The chance the past gives a thing that happened so many times of so many, never certain either way.</summary>
    public static double Chance(int happened, int of, BetFigures f) =>
        Math.Clamp((Math.Max(0, happened) + 0.5) / (Math.Max(0, of) + 1.0), f.chanceLeast, f.chanceMost);

    /// <summary>What a town thinks of a question: mostly the subject's own past, and somewhat its own.</summary>
    public static double Belief(double subject, double own, BetFigures f) =>
        Math.Clamp(subject * (1.0 - f.crowdOwnPast) + own * f.crowdOwnPast, f.chanceLeast, f.chanceMost);

    /// <summary>What one town's people stake: by how many they are and how the town fares, each side by what they believe. The nearest towns' slips come in first.</summary>
    public static CrowdStake Town(int people, double gap, double belief, double tiles, double reach, BetFigures f)
    {
        double silver = Math.Max(0, people) * f.crowdPerHead * Math.Clamp(1.0 + 2.0 * gap, 0.25, 2.0);
        double away = reach <= 0 ? 0 : Math.Clamp(tiles / reach, 0.0, 1.0);
        // The farthest town's slips still come in before the book closes.
        return new CrowdStake((int)Math.Round(away * f.openDays * 24.0 * 0.85), silver * belief, silver * (1.0 - belief));
    }

    public static double Pool(double yes, double no) => Math.Max(0, yes) + Math.Max(0, no);

    /// <summary>
    /// What a stake brings back when its side is right, the stake itself with it: its part of the pool less the house's, and never less than was staked (the house's
    /// part covers that, as at a racecourse). <paramref name="right"/> already has the stake in it.
    /// </summary>
    public static double Payout(double stake, double right, double wrong, BetFigures f) =>
        stake <= 0 || right <= 0 ? 0 : Math.Max(stake, stake / right * Pool(right, wrong) * (1.0 - f.houseShare));

    /// <summary>What one silver on this side brings back as the pool stands, the stake about to be laid counted in.</summary>
    public static double Odds(double right, double wrong, double stake, BetFigures f)
    {
        double laid = Math.Max(1.0, stake);
        return Payout(laid, Math.Max(0, right) + laid, wrong, f) / laid;
    }

    /// <summary>What each of a colonist's slips is worth, and how many they fill, for a sum allowed: five silver each, and larger slips above that.</summary>
    public static (int Slip, int Count) Slips(int allowance, BetFigures f)
    {
        if (allowance < f.slip) return (0, 0);
        int slip = Math.Max(f.slip, (int)Math.Ceiling(allowance / (double)Math.Max(1, f.slipsMost)));
        return (slip, allowance / slip);
    }

    public static string Line(IEnumerable<CrowdStake> crowd) => string.Join(",", crowd.Select(static each =>
        each.Hour.ToString(CultureInfo.InvariantCulture) + ";" + each.Yes.ToString("0.#", CultureInfo.InvariantCulture) + ";" + each.No.ToString("0.#", CultureInfo.InvariantCulture)));

    public static List<CrowdStake> Crowd(string? line)
    {
        var crowd = new List<CrowdStake>();
        foreach (string each in (line ?? "").Split(','))
            if (each.Split(';') is [{ } hour, { } yes, { } no] && int.TryParse(hour, NumberStyles.Integer, CultureInfo.InvariantCulture, out int at)
                && double.TryParse(yes, NumberStyles.Float, CultureInfo.InvariantCulture, out double y) && double.TryParse(no, NumberStyles.Float, CultureInfo.InvariantCulture, out double n))
                crowd.Add(new CrowdStake(at, y, n));
        return crowd;
    }
}

/// <summary>How a betting habit comes and goes (SX34 to SX36), 0 to 1, by what somebody really did. No roll anywhere.</summary>
public static class HabitRule
{
    static float Held(double habit) => (float)Math.Clamp(habit, 0.0, 1.0);

    public static float AfterBet(float habit, bool before, BetFigures f) => Held(habit + f.habitBet * (before ? f.habitAgain : 1f));

    public static float AfterLoss(float habit, int silver, bool before, BetFigures f) => Held(habit + Math.Max(0, silver) * f.habitSilver * (before ? f.habitAgain : 1f));

    /// <summary>A day passes: it fades once they have left betting alone for some days.</summary>
    public static float AfterDay(float habit, int daysSinceBet, BetFigures f) => daysSinceBet < f.habitQuietDays ? Held(habit) : Held(habit - f.habitFade);

    /// <summary>Somebody sat with them and they talked about it: worth more from a friend, and more from somebody good with people (0 to 20).</summary>
    public static float AfterTalk(float habit, bool friend, int social, BetFigures f) =>
        Held(habit - f.habitTalk * (friend ? f.habitFriend : 1f) * (0.75f + Math.Clamp(social, 0, 20) * 0.025f));

    /// <summary>0: nothing to see. 1: bets more than they meant to. 2: can't leave it alone. 3: it rules their days.</summary>
    public static int Stage(float habit, BetFigures f) => habit >= f.habitWorst ? 3 : habit >= f.habitStrong ? 2 : habit >= f.habitShows ? 1 : 0;

    /// <summary>The silver somebody takes at a breakdown, in round tens; nothing before the habit shows.</summary>
    public static int Takes(float habit, BetFigures f)
    {
        if (habit < f.habitShows) return 0;
        double way = (Math.Clamp(habit, 0f, 1f) - f.habitShows) / Math.Max(0.01, 1.0 - f.habitShows);
        return (int)Math.Round((f.breakLeast + (f.breakMost - f.breakLeast) * way) / 10.0) * 10;
    }
}
