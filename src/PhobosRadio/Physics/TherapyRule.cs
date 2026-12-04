using System;

namespace Phobos.Radio.Physics;

/// <summary>What a counsellor sends back: words on paper, their voice, or their voice and face.</summary>
public enum TherapyForm { Letter, Voice, Video }

/// <summary>
/// Which of them a counsellor sends, game-free (Radio 0.222.0; docs/development/radio-care-mail.md, CL24): the best that would be there in time, and never more than the player allows. A letter
/// goes by anything, so there is always one to fall back on.
/// </summary>
public static class TherapyFormRule
{
    /// <summary>How long a voice and a video may take to come, in game hours, and how much longer either may take for somebody who has broken down, whom it would do the most good (authored).</summary>
    public const double VoiceHours = 12, VideoHours = 24, CrisisFactor = 2;

    /// <param name="most">The most the player allows, or the far end can make.</param>
    /// <param name="least">The least that will do: a voice where a tape was asked for.</param>
    /// <param name="voiceHours">Hours until a voice would be here; null where nothing would bring it.</param>
    /// <param name="videoHours">The same for a video.</param>
    /// <param name="crisis">The patient has broken down.</param>
    /// <param name="hoursLeft">What is left of the breakdown or coma; null where there is none, or it keeps no time.</param>
    public static TherapyForm Choose(TherapyForm most, TherapyForm least, double? voiceHours, double? videoHours, bool crisis, double? hoursLeft)
    {
        bool InTime(double? hours, double within) => hours is { } takes && takes <= (crisis ? within * CrisisFactor : within) && !(takes > hoursLeft);
        TherapyForm best = most >= TherapyForm.Video && InTime(videoHours, VideoHours) ? TherapyForm.Video
            : most >= TherapyForm.Voice && InTime(voiceHours, VoiceHours) ? TherapyForm.Voice : TherapyForm.Letter;
        return best < least ? least : best;
    }
}

/// <summary>
/// What a counsellor's words are worth, game-free (Radio 0.222.0; docs/development/radio-care-mail.md, CL24 to CL27): their skill, the trust between the two, and what the words came as. Every
/// figure is authored, for the game and not as a model of any treatment.
/// </summary>
public static class TherapyRule
{
    /// <summary>How much of it is skill, and how much trust.</summary>
    public const float SkillShare = 0.7f, TrustShare = 0.3f;

    /// <summary>The mood at no quality and at the best, before the form; for <see cref="MoodDays"/> days.</summary>
    public const float LeastMood = 2f, MostMood = 6f, MoodDays = 4f;

    /// <summary>The chance of a breakthrough at no quality, what the best adds, the most a kind storyteller adds, and the most it can ever be.</summary>
    public const float LeastBreakthrough = 0.03f, QualityBreakthrough = 0.12f, KindBreakthrough = 0.15f, MostBreakthrough = 0.40f;

    /// <summary>What is left of that chance for words heard before, or for somebody violent.</summary>
    public const float HardHearing = 0.5f;

    /// <summary>The share taken off what is left of a harmless coma, at no quality and at the best, before the form.</summary>
    public const float LeastComa = 0.10f, MostComa = 0.25f;

    /// <summary>How good a counsellor is to this patient, 0 to 1.</summary>
    public static float Quality(int skill, float trust) => SkillShare * Math.Clamp(skill, 0, 20) / 20f + TrustShare * Math.Clamp(trust, 0f, 1f);

    public static float Mood(float quality, float kind, float worth) => (LeastMood + (MostMood - LeastMood) * Math.Clamp(quality, 0f, 1f)) * kind * Math.Clamp(worth, 0f, 1f);

    /// <summary>The chance that this hearing is the one that reaches them.</summary>
    /// <param name="kindness">How kind the storyteller is now, 0 to 1. It counts for words that are new to them, and never for a replay.</param>
    /// <param name="again">They have heard these words before.</param>
    public static float Breakthrough(float quality, float kind, float worth, float kindness, bool again, bool violent)
    {
        float chance = (LeastBreakthrough + QualityBreakthrough * Math.Clamp(quality, 0f, 1f)) * kind + (again ? 0f : KindBreakthrough * Math.Clamp(kindness, 0f, 1f));
        return Math.Min(MostBreakthrough, chance) * Math.Clamp(worth, 0f, 1f) * (again || violent ? HardHearing : 1f);
    }

    public static float Coma(float quality, float kind, float worth) => Math.Clamp((LeastComa + (MostComa - LeastComa) * Math.Clamp(quality, 0f, 1f)) * kind * Math.Clamp(worth, 0f, 1f), 0f, 1f);
}
