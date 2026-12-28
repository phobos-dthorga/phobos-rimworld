using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The arithmetic of a member's account at a town's credit union, game-free (docs/development/mail-and-data-connections.md, MD18). Which
/// towns, letters and silver are the game's; this only counts whole silver, days and shares. Every figure is the agent's, for the owner to
/// revise.
/// </summary>
public static class LedgerRule
{
    /// <summary>Days in a game year (four quadrums of fifteen days).</summary>
    public const int DaysPerYear = 60;
    /// <summary>Days between dividends: a quadrum, a quarter of the year.</summary>
    public const int DaysPerQuarter = 15;

    /// <summary>Whether a town's tie with the colony is close enough to join or to pay ahead: stages count up from 1 (known).</summary>
    public static bool CloseEnough(int stage, int least) => stage >= least && stage > 0;

    /// <summary>
    /// The dividend for a quarter, in whole silver: the yearly rate over a quarter of the year, rounded down, so it never pays more than
    /// the rate; nothing on an empty account or a rate of nothing.
    /// </summary>
    public static int Dividend(int balance, float ratePerYear)
    {
        if (balance <= 0 || ratePerYear <= 0f) return 0;
        return (int)MathF.Floor(balance * ratePerYear * DaysPerQuarter / DaysPerYear);
    }

    /// <summary>A transfer's fee: so much a world tile, never under the least; nothing for a transfer of nothing.</summary>
    public static int Fee(int amount, int tiles, float perTile, int least)
    {
        if (amount <= 0) return 0;
        return Math.Max(least, (int)MathF.Ceiling(Math.Max(0, tiles) * Math.Max(0f, perTile)));
    }

    /// <summary>Whether an account can pay this much with its fee: the balance must cover both, and the joining share stays.</summary>
    public static bool CanPay(int balance, int share, int amount, int fee) =>
        amount > 0 && balance - share >= amount + Math.Max(0, fee);

    /// <summary>What may be taken out: all above the joining share, which stays until the colony leaves.</summary>
    public static int Free(int balance, int share) => Math.Max(0, balance - Math.Max(0, share));

    /// <summary>
    /// What the faction's other towns honour of an account at a town that fell: the share by trust (more when trusted), rounded down;
    /// the rest is lost.
    /// </summary>
    public static int Honoured(int balance, bool trusted, float share, float trustedShare)
    {
        if (balance <= 0) return 0;
        float part = Math.Clamp(trusted ? trustedShare : share, 0f, 1f);
        return (int)MathF.Floor(balance * part);
    }

    /// <summary>
    /// Whether what the colony knows of a balance is behind: something changed the account after the last statement it has. The page draws
    /// a stale figure faint, dated from the statement.
    /// </summary>
    public static bool Behind(int lastChangeTick, int statementTick) => lastChangeTick > statementTick;

    /// <summary>Whole quarters due since the last dividend: never negative, so a load or a clock change can never pay twice.</summary>
    public static int QuartersDue(int nowDay, int lastPaidDay) =>
        nowDay <= lastPaidDay ? 0 : (nowDay - lastPaidDay) / DaysPerQuarter;
}
