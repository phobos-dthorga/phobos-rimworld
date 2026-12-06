using System;

namespace Phobos.Framework.Rules;

/// <summary>Where a promise made by mail stands (Framework 0.507.0; docs/development/radio-mail-answers.md, MA13). Saved by name.</summary>
public enum MailPromiseState
{
    Open,
    Kept,
    /// <summary>Its day passed and it was not kept.</summary>
    Broken,
    /// <summary>Its day passed with promises that cannot be broken (the setting off): it ends with nothing for either side.</summary>
    LetGo,
}

/// <summary>How a promise by mail ends and how long its hope lasts (Framework 0.507.0; MA13). Game-free, with tests; the figures are the record's starting figures [A].</summary>
public static class MailPromiseRule
{
    /// <summary>How long the hope of a promise lasts at the home it is read to: until it is due, and never more than <paramref name="mostDays"/>.</summary>
    public static float HopeDays(float dueInDays, float mostDays) => Math.Clamp(dueInDays, 0f, mostDays);

    /// <summary>
    /// Where a promise stands: kept whenever what it promised has happened, even on its last day; once overdue and not kept, broken, or only let go where promises may not
    /// be broken.
    /// </summary>
    public static MailPromiseState Now(bool kept, bool overdue, bool mayBreak) =>
        kept ? MailPromiseState.Kept : !overdue ? MailPromiseState.Open : mayBreak ? MailPromiseState.Broken : MailPromiseState.LetGo;
}
