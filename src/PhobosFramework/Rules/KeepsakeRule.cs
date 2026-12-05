using System;

namespace Phobos.Framework.Rules;

/// <summary>How a faction takes the effects of one of theirs the colony killed, sent home anyway (KS7).</summary>
public enum KeepsakeReception
{
    /// <summary>Slightly appreciated: a little goodwill.</summary>
    Appreciated,
    /// <summary>Taken coldly: their letter, and nothing else.</summary>
    Coldly,
    /// <summary>A slap in the face: a little goodwill lost.</summary>
    Slap,
}

/// <summary>
/// The game-free rules of sending a person's effects home (Framework 0.473.0; docs/development/identity-keepsakes-and-duplicates.md, KS7). Where
/// the colony did not kill them, their faction is thankful; where it did, the storyteller's say in trouble (<c>StoryMercy.Share</c>, which goes by
/// what the storyteller does, never by its name) decides how it is taken, leaned by how the faction feels. Every figure is the agent's (owner to
/// revise); the yearly caps keep it from ever becoming a way to buy or lose goodwill.
/// </summary>
public static class KeepsakeRule
{
    /// <summary>Goodwill for the effects of somebody the colony did not kill, and the most from one faction in a year (the owner's card).</summary>
    public const int ThanksEach = 3, ThanksEachYear = 10;
    /// <summary>Goodwill gained or lost for an enemy's effects, and the most either way from one faction in a year.</summary>
    public const int EnemyEach = 1, EnemyEachYear = 3;
    /// <summary>The chances of a slap in the face and of thanks, before the storyteller's share and the faction's feeling.</summary>
    public const double SlapBase = 0.4, AppreciatedBase = 0.4;
    /// <summary>How much a faction's dislike can add to the chance of a slap, at goodwill -100.</summary>
    public const double DislikeLean = 0.3;

    /// <summary>
    /// How an enemy's effects are taken: <paramref name="share"/> is how much trouble the storyteller allows now (0 none, 1 all of it, a little
    /// more on a hard difficulty), <paramref name="goodwill"/> the faction's goodwill towards the colony (-100 to 100), and
    /// <paramref name="roll"/> a random number from 0 to 1.
    /// </summary>
    public static KeepsakeReception Receive(double share, int goodwill, double roll)
    {
        share = Math.Max(0, Math.Min(1.5, share));
        double lean = Math.Max(0, -Math.Max(-100, goodwill)) / 100.0 * DislikeLean;
        double slap = Math.Min(0.8, SlapBase * share + lean);
        double thanks = Math.Max(0.05, AppreciatedBase * (1.25 - share * 0.5) - lean);
        if (roll < slap) return KeepsakeReception.Slap;
        return roll < slap + thanks ? KeepsakeReception.Appreciated : KeepsakeReception.Coldly;
    }

    /// <summary>The goodwill this reception is worth, before the yearly cap.</summary>
    public static int GoodwillOf(KeepsakeReception reception) => reception switch
    {
        KeepsakeReception.Appreciated => EnemyEach,
        KeepsakeReception.Slap => -EnemyEach,
        _ => 0,
    };

    /// <summary>
    /// How much of <paramref name="amount"/> may still be given this year, where <paramref name="givenThisYear"/> is how much goodwill (either way,
    /// counted as a size) such effects have already moved with this faction, and <paramref name="yearCap"/> the most. Keeps the sign of the amount.
    /// </summary>
    public static int Allowed(int givenThisYear, int amount, int yearCap)
    {
        int room = Math.Max(0, yearCap - Math.Max(0, givenThisYear));
        return Math.Sign(amount) * Math.Min(Math.Abs(amount), room);
    }
}
