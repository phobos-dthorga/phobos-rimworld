using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>The notice layer's rules (Framework 0.646.0; docs/development/notices.md): how a kind's written loudness reads, and how it tells the player until they choose. Game-free.</summary>
public static class NoticeRule
{
    /// <summary>Where a kind of notice's sender key starts, in the mail: one sender for each kind.</summary>
    public const string SenderPrefix = "notice:";

    /// <summary>
    /// How many reports of one kind the mail keeps (Framework 0.978.0; docs/development/signals-intelligence.md, SI63) [authored; a constant, not a setting, unless the owner asks
    /// for one]. Older ones go by themselves, read or not; a pinned one stays and is not counted (<see cref="MailboxRule.BeforeTheLast"/>).
    /// </summary>
    public const int KeptOfAKind = 50;

    /// <summary>A loudness written by name; null for empty or a name that is none of them, for "as its grade says".</summary>
    public static MailTelling? Parse(string? written) =>
        !string.IsNullOrWhiteSpace(written) && Enum.TryParse(written.Trim(), ignoreCase: true, out MailTelling telling) && Enum.IsDefined(typeof(MailTelling), telling) ? telling : null;

    /// <summary>
    /// How a notice tells the player until they choose: its kind's own way, or else as its grade says, with a routine one told by a quiet line rather than the mail's
    /// lamp, since a notice of the colony's own needs no answer.
    /// </summary>
    public static MailTelling Usual(MailTelling? kind, MailGrade grade) => kind ?? (grade == MailGrade.Routine ? MailTelling.Message : MailboxRule.Telling(grade, null));

    /// <summary>
    /// A gathered notice's headline (Framework 0.978.0; docs/development/signals-intelligence.md, SI61): its lead, a whole sentence, then what there was some of, in one more. A part with
    /// none is left out: "Recon: 14 pictures read. Changes at 2 places, 3 places seen for the first time."
    /// </summary>
    /// <param name="parts">How many there are of each thing, and the words for that many.</param>
    public static string Headline(string lead, IEnumerable<(int Count, string Words)> parts)
    {
        string told = string.Join(", ", parts.Where(static part => part.Count > 0 && part.Words.Length > 0).Select(static part => part.Words));
        return told.Length == 0 ? lead : lead + " " + char.ToUpper(told[0]) + told.Substring(1) + ".";
    }

    /// <summary>The key of the words for a count: the key itself, or the one ending in "One" for exactly one.</summary>
    public static string KeyFor(string key, int count) => count == 1 ? key + "One" : key;

    /// <summary>Whether a mail sender's key is a kind of notice's, and which.</summary>
    public static bool IsNotice(string key, out string kind)
    {
        bool notice = key.StartsWith(SenderPrefix, StringComparison.Ordinal);
        kind = notice ? key.Substring(SenderPrefix.Length) : "";
        return notice;
    }
}
