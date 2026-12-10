namespace Phobos.Framework.Rules;

/// <summary>What becomes of a message held after the load: none came, the one that came is shown as it was, or one line sums them up.</summary>
public enum HeldRelease
{
    Nothing,
    AsItWas,
    Summary,
}

/// <summary>
/// Which of our messages wait out the first in-game hour after a save loads, and what is said once it has passed (Framework 0.585.0; the
/// owner's choice by card, 10 Dec 2026: "one quiet spell after load", the held lines summed up in one line that points to the Fleet tab).
/// Game-free: the caller says whether the game is settling, whether our code posted the message and whether a click asked for it.
/// Each of our checks once saw every standing state as news at its first look after a load, and four separate guards never caught
/// them all; this holds whatever they miss, in one place.
/// </summary>
public static class HeldAfterLoadRule
{
    /// <summary>How long after a load our unasked-for messages wait: one in-game hour (agent's choice), long enough for a vehicle's
    /// rare look (250 ticks) to come round twice and a long look (2000 ticks) once, so a state that stood when the game was saved is
    /// not told again as news.</summary>
    public const int SettleTicks = 2500;

    /// <summary>Message types never held: a threat must be seen at once, and a refusal or quiet reply answers the player.</summary>
    public static bool Urgent(string? messageTypeDefName) =>
        messageTypeDefName is "ThreatBig" or "ThreatSmall" or "RejectInput" or "SilentInput";

    /// <summary>Whether this message waits: while settling, posted by our code, no click of the player's behind it, and not urgent.</summary>
    public static bool Holds(bool settling, bool ours, bool askedFor, string? messageTypeDefName) =>
        settling && ours && !askedFor && !Urgent(messageTypeDefName);

    /// <summary>What is said once the hour has passed, by how many different messages were held.</summary>
    public static HeldRelease After(int held) => held switch
    {
        <= 0 => HeldRelease.Nothing,
        1 => HeldRelease.AsItWas,
        _ => HeldRelease.Summary,
    };
}
