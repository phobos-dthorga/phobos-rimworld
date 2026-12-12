using System;

namespace Phobos.Framework.Rules;

/// <summary>The notice layer's rules (Framework 0.646.0; docs/development/notices.md): how a kind's written loudness reads, and how it tells the player until they choose. Game-free.</summary>
public static class NoticeRule
{
    /// <summary>Where a kind of notice's sender key starts, in the mail: one sender for each kind.</summary>
    public const string SenderPrefix = "notice:";

    /// <summary>A loudness written by name; null for empty or a name that is none of them, for "as its grade says".</summary>
    public static MailTelling? Parse(string? written) =>
        !string.IsNullOrWhiteSpace(written) && Enum.TryParse(written.Trim(), ignoreCase: true, out MailTelling telling) && Enum.IsDefined(typeof(MailTelling), telling) ? telling : null;

    /// <summary>
    /// How a notice tells the player until they choose: its kind's own way, or else as its grade says, with a routine one told by a quiet line rather than the mail's
    /// lamp, since a notice of the colony's own needs no answer.
    /// </summary>
    public static MailTelling Usual(MailTelling? kind, MailGrade grade) => kind ?? (grade == MailGrade.Routine ? MailTelling.Message : MailboxRule.Telling(grade, null));

    /// <summary>Whether a mail sender's key is a kind of notice's, and which.</summary>
    public static bool IsNotice(string key, out string kind)
    {
        bool notice = key.StartsWith(SenderPrefix, StringComparison.Ordinal);
        kind = notice ? key.Substring(SenderPrefix.Length) : "";
        return notice;
    }
}
