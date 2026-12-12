using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>How urgent a message is, the least first (Framework 0.439.0; docs/development/radio-mail.md, ML3). Saved by name.</summary>
public enum MailGrade
{
    Routine,
    Priority,
    Immediate,
    Flash,
}

/// <summary>How a message makes itself known. Saved by name.</summary>
public enum MailTelling
{
    /// <summary>It opens by itself.</summary>
    PopUp,
    /// <summary>A letter at the side of the screen, as the game's own.</summary>
    Letter,
    /// <summary>The colony's one mail alert, and a lamp where its mail comes in.</summary>
    Lamp,
    /// <summary>A quiet line at the top of the screen, which does not pause the game, and it waits in the inbox with no lamp (Framework 0.646.0; docs/development/notices.md, NT3).</summary>
    Message,
    /// <summary>It is in the inbox, and nothing says so.</summary>
    InboxOnly,
    /// <summary>It is not kept.</summary>
    Off,
}

/// <summary>What the limit needs to know of a kept message. <paramref name="Quiet"/>: it is in a folder that tells nobody (Framework 0.465.0).</summary>
public readonly record struct MailKept(MailGrade Grade, bool Read, bool Pinned, long At, bool Quiet = false);

/// <summary>What tells a message from a copy of it. <paramref name="Same"/>: everything two copies share, in one text; "" for one that is never taken for a copy.</summary>
public readonly record struct MailCopy(string Same, bool Read, bool Pinned);

/// <summary>
/// The mailbox's rules (Framework 0.439.0; docs/development/radio-mail.md, "How it tells you" and "How much is kept"): how a grade tells the player, what goes first
/// when the mailbox is full, and which of two pieces goes on the air first. Game-free.
/// </summary>
public static class MailboxRule
{
    /// <summary>The most messages kept: the owner's "quite reasonably high" (4 Dec 2026), as a figure of the agent's.</summary>
    public const int DefaultMost = 1000;

    /// <summary>What the setting offers.</summary>
    public static readonly IReadOnlyList<int> MostChoices = new[] { 250, 500, DefaultMost, 2500 };

    /// <summary>The grade a message counts as: a stranger may write what they like on it, and it is still only routine.</summary>
    public static MailGrade GradeOf(MailGrade written, bool known) => known ? written : MailGrade.Routine;

    /// <summary>How a message tells the player: as its grade says, or as the player has chosen for that sender.</summary>
    public static MailTelling Telling(MailGrade grade, MailTelling? chosen) => chosen ?? grade switch
    {
        MailGrade.Flash or MailGrade.Immediate => MailTelling.PopUp,
        MailGrade.Priority => MailTelling.Letter,
        _ => MailTelling.Lamp,
    };

    /// <summary>Whether a message told so counts toward the mail's alert and its lamps until it is read: not one that only waits in the inbox, nor one told by a quiet line (Framework 0.646.0).</summary>
    public static bool Lit(MailTelling told) => told is not (MailTelling.InboxOnly or MailTelling.Message);

    /// <summary>
    /// The same for a message whose folder may be quiet (Framework 0.465.0): there it only waits in its folder, unless it is <paramref name="loud"/>, which tells the player as
    /// any other message would. A sender whose mail is not kept stays not kept, in any folder and however loud.
    /// </summary>
    public static MailTelling Telling(MailGrade grade, MailTelling? chosen, bool quiet, bool loud)
    {
        if (chosen == MailTelling.Off) return MailTelling.Off;
        return quiet && !loud ? MailTelling.InboxOnly : Telling(grade, chosen);
    }

    /// <summary>Whether a message that opens by itself may pause the game too, where the player's own options pause it for a big threat.</summary>
    public static bool MayPause(MailGrade grade) => grade == MailGrade.Flash;

    /// <summary>
    /// Which messages go so that one more fits: the oldest read routine ones first, then the oldest read of any grade. One unread or pinned never goes. The list may be
    /// shorter than is needed, and is empty while there is room. Since Framework 0.465.0 read mail of a quiet folder goes before all of those, in the same order among
    /// itself: it was never what the player was told of.
    /// </summary>
    public static List<int> ToLetGo(IReadOnlyList<MailKept> kept, int most)
    {
        var go = new List<int>();
        int over = kept.Count + 1 - Math.Max(1, most);
        if (over <= 0) return go;
        for (int i = 0; i < kept.Count; i++)
            if (kept[i].Read && !kept[i].Pinned) go.Add(i);
        go.Sort((a, b) =>
        {
            int quiet = (kept[a].Quiet ? 0 : 1).CompareTo(kept[b].Quiet ? 0 : 1);
            if (quiet != 0) return quiet;
            int routine = (kept[a].Grade == MailGrade.Routine ? 0 : 1).CompareTo(kept[b].Grade == MailGrade.Routine ? 0 : 1);
            if (routine != 0) return routine;
            int age = kept[a].At.CompareTo(kept[b].At);
            return age != 0 ? age : a.CompareTo(b);
        });
        if (go.Count > over) go.RemoveRange(over, go.Count - over);
        return go;
    }

    /// <summary>Whether a new message is taken in once all that may go has gone: a routine one only where there is room, any other always.</summary>
    public static bool Takes(MailGrade grade, int left, int most) => grade != MailGrade.Routine || left < Math.Max(1, most);

    /// <summary>
    /// Which of some messages go so that only the last few stay (Framework 0.470.0): the oldest first, and never one that is pinned, which does not count among the few either.
    /// </summary>
    /// <param name="pinned">Whether each is pinned, the oldest first.</param>
    public static List<int> BeforeTheLast(IReadOnlyList<bool> pinned, int most)
    {
        var go = new List<int>();
        int stay = 0;
        for (int i = pinned.Count - 1; i >= 0; i--)
            if (!pinned[i] && ++stay > most) go.Add(i);
        return go;
    }

    /// <summary>
    /// Which messages are copies that may go (Framework 0.465.1): of each that came more than once, all but one. The one that stays is pinned if any is, else read if any is,
    /// else the first. A pinned one never goes.
    /// </summary>
    public static List<int> Copies(IReadOnlyList<MailCopy> kept)
    {
        static int Worth(MailCopy copy) => copy.Pinned ? 2 : copy.Read ? 1 : 0;
        var stays = new Dictionary<string, int>();
        for (int i = 0; i < kept.Count; i++)
            if (kept[i].Same.Length > 0 && (!stays.TryGetValue(kept[i].Same, out int best) || Worth(kept[i]) > Worth(kept[best]))) stays[kept[i].Same] = i;
        var go = new List<int>();
        for (int i = 0; i < kept.Count; i++)
            if (kept[i].Same.Length > 0 && !kept[i].Pinned && stays[kept[i].Same] != i) go.Add(i);
        return go;
    }

    /// <summary>How many records of sent pieces weigh as much as one letter (Framework 0.505.0; MA44) [authored: a record holds no words, about a third of a letter's size].</summary>
    public const int SentPerLetter = 3;

    /// <summary>What the records of sent pieces weigh among the letters kept, in letters, rounded up.</summary>
    public static int SentWeight(int sent) => (Math.Max(0, sent) + SentPerLetter - 1) / SentPerLetter;

    /// <summary>
    /// How many of the oldest records of sent pieces go (Framework 0.505.0; MA44): they count among the letters kept, by <see cref="SentWeight"/>, and always go before a letter
    /// does, so the limit is never a new one to learn and no letter is lost for them.
    /// </summary>
    public static int SentToLetGo(int sent, int letters, int most)
    {
        int go = 0;
        while (go < sent && letters + SentWeight(sent - go) > Math.Max(1, most)) go++;
        return go;
    }

    /// <summary>Where a piece joins those waiting to go: behind all of its own grade and above, before the rest.</summary>
    public static int PlaceOf(IReadOnlyList<MailGrade> waiting, MailGrade grade)
    {
        int place = waiting.Count;
        while (place > 0 && waiting[place - 1] < grade) place--;
        return place;
    }
}
