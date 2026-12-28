using System;

namespace Phobos.Radio.Physics;

/// <summary>What happens to a letter nobody asked for when the home's box has had its share (Radio 0.582.0, RW28).</summary>
public enum MailTurn
{
    /// <summary>Whoever would write asks again later.</summary>
    Waits,
    /// <summary>Only written where there is room to spare: otherwise it is let go, and told some other way.</summary>
    Spare,
    /// <summary>It has a clock of its own and is written at once; whatever comes after it waits the longer.</summary>
    Goes,
}

/// <summary>
/// The one budget all mail nobody asked for draws on (Radio 0.582.0; docs/development/research-letters-and-payback.md, RW28; the owner, card 1, 29 Dec 2026): about one
/// letter a day at a home, and two together after a quiet while. Game-free. It is a limit and never a reason to write: nobody writes more often for it.
/// <para>One number is kept for each home: when its box will be quite empty again. A letter sets it one letter's time further on. No dice.</para>
/// </summary>
public static class MailBudgetRule
{
    /// <summary>Days to a letter at Normal [authored]: the owner's own colony had about 36 such letters in 25 days before there was a limit.</summary>
    public const double NormalDays = 1.0;

    /// <summary>How many may come together after a quiet while [authored].</summary>
    public const int Together = 2;

    /// <summary>The most letters' worth the letters that go anyway can put a home behind by [authored], so that a bad week never shuts everybody else out for long.</summary>
    public const int MostOwed = 4;

    /// <summary>Days to a letter, by how busy the player wants the mail.</summary>
    public static double Days(MailBusy busy) => NormalDays / PenPalRule.Share(busy);

    /// <summary>When the box is empty again, for one kept in a save: never further off than what may be owed at the pace of today, so that a changed setting tells at once.</summary>
    public static long Kept(long now, long emptyAt, long every) => Math.Min(emptyAt, now + MostOwed * every);

    /// <summary>Whether a letter may be written to a home now.</summary>
    public static bool Room(long now, long emptyAt, long every, MailTurn turn) =>
        turn == MailTurn.Goes || Kept(now, emptyAt, every) <= now + (turn == MailTurn.Spare ? 0 : (Together - 1) * every);

    /// <summary>When the box is empty again once a letter has been written now.</summary>
    public static long After(long now, long emptyAt, long every) => Kept(now, Math.Max(now, Kept(now, emptyAt, every)) + every, every);

    /// <summary>How long until there is room for one that waits; nought when there is.</summary>
    public static long Wait(long now, long emptyAt, long every) => Math.Max(0, Kept(now, emptyAt, every) - now - (Together - 1) * every);
}
