using System;

namespace Phobos.Framework.Rules;

/// <summary>How a dead person's voice lands with whoever hears it.</summary>
public enum DeadVoice
{
    /// <summary>Nothing much: somebody they hardly knew.</summary>
    Nothing,
    /// <summary>A comfort: somebody dear, long enough ago.</summary>
    Comfort,
    /// <summary>Too soon: somebody dear, lost only days ago.</summary>
    TooSoon,
    /// <summary>Unwelcome: somebody they could not stand.</summary>
    Unwelcome,
}

/// <summary>
/// What a tape one colonist recorded for another is worth, game-free (Framework 0.466.0; docs/development/radio-care-mail.md, CL18 and CL29). It goes by what the listener thinks of the
/// speaker first and by how well the speaker talks second, and is never worth what a counsellor's is. Every figure is authored.
/// </summary>
public static class KinTapeRule
{
    /// <summary>The shares of opinion and of Social skill in a tape's strength, the most a tape may end a breakdown by, and what a second hearing or a violent listener leaves of that chance.</summary>
    public const float OpinionShare = 0.6f, SkillShare = 0.4f, MostBreakthrough = 0.10f, HardHearing = 0.5f;

    /// <summary>The mood a tape gives at no strength and at full strength, before the kind of tape.</summary>
    public const float LeastMood = 2f, MostMood = 6f;

    /// <summary>What a voice and what moving pictures are worth beside a letter (a letter is 1).</summary>
    public const float Voice = 1.25f, Pictures = 1.75f;

    /// <summary>Days after a death within which a dear voice hurts, and the opinion from which somebody is dear or disliked.</summary>
    public const float TooSoonDays = 15f;
    public const int Dear = 20, Disliked = -20;

    /// <summary>How strong a tape is, 0 to 1. Somebody the listener does not care for says nothing worth hearing.</summary>
    public static float Strength(int opinion, int social) =>
        opinion <= 0 ? 0f : Math.Clamp(OpinionShare * Math.Min(100, opinion) / 100f + SkillShare * Math.Clamp(social, 0, 20) / 20f, 0f, 1f);

    /// <summary>What kind of tape it counts as: pictures only where there is a screen to see them on, else a voice.</summary>
    public static float Kind(bool pictures, bool screen) => pictures && screen ? Pictures : Voice;

    /// <summary>The mood one hearing gives, for a few days. None from a tape of no strength.</summary>
    public static float Mood(float strength, float kind, float worth) =>
        strength <= 0f ? 0f : (LeastMood + (MostMood - LeastMood) * Math.Clamp(strength, 0f, 1f)) * kind * Math.Clamp(worth, 0f, 1f);

    /// <summary>The chance that a hearing ends a breakdown at once.</summary>
    /// <param name="hard">Heard before by this listener, or the listener is violent: half the chance.</param>
    public static float Breakthrough(float strength, float kind, float worth, bool hard) =>
        Math.Min(MostBreakthrough, MostBreakthrough * Math.Clamp(strength, 0f, 1f) * kind) * Math.Clamp(worth, 0f, 1f) * (hard ? HardHearing : 1f);

    /// <summary>The share of what is left of a harmless coma that a hearing takes off, at no strength and at full strength, before the kind of tape.</summary>
    public const float LeastComa = 0.05f, MostComa = 0.125f;

    /// <summary>How much shorter a hearing makes a harmless coma, as a share of what is left of it.</summary>
    public static float Coma(float strength, float kind, float worth) =>
        strength <= 0f ? 0f : (LeastComa + (MostComa - LeastComa) * Math.Clamp(strength, 0f, 1f)) * kind * Math.Clamp(worth, 0f, 1f);

    /// <summary>Whether a tape may be played with nobody ordering it: never the voice of somebody who has died.</summary>
    public static bool PlaysByItself(bool speakerDead) => !speakerDead;

    /// <summary>The freshness under which a tape is left to rest rather than played, or counted on, with nobody ordering it (Framework 0.469.0).</summary>
    public const float FreshEnough = 0.5f;

    /// <summary>Whether a recording is fresh enough for that.</summary>
    public static bool Fresh(float worth) => worth >= FreshEnough;

    /// <summary>What a tape is worth choosing for somebody who has broken down, with nobody ordering it: the fresher the better, and one they have not heard before ahead of one they have. 0 for one that should rest.</summary>
    public static float ChosenByItself(float worth, bool heardBefore) => Fresh(worth) ? worth * (heardBefore ? HardHearing : 1f) : 0f;

    /// <summary>How the voice of somebody who has died lands, by who they were to the listener and how long ago it was.</summary>
    public static DeadVoice Dead(int opinion, float daysSinceDeath) =>
        opinion <= Disliked ? DeadVoice.Unwelcome : opinion < Dear ? DeadVoice.Nothing : daysSinceDeath < TooSoonDays ? DeadVoice.TooSoon : DeadVoice.Comfort;
}
