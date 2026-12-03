using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// How much of what is said gets through a voice line (Radio 0.177.0; docs/development/radio-data-links.md, slice 7 part 3), and what that does to a
/// request, a price and a lesson. Game-free. It is asked only while the player has links follow the signal (<see cref="DataSpeedChoice.Shannon"/>);
/// the other two choices keep marginal, workable and clean.
/// <para>The chain is Fletcher's articulation theory as J. B. Allen sets it out (IEEE Trans. Speech and Audio Processing 2(4), 1994, equations 29 to
/// 33): what is heard of speech is the share of a <see cref="SpeechRangeDb"/> range that stands above the noise; the chance a sound is missed is
/// <see cref="LeastMissed"/> to the power of that share; a syllable is three sounds; and knowing what is being talked about makes a word easier than
/// a syllable. Three figures fit it to a radio channel, each from a measurement: see the constants.</para>
/// </summary>
public static class SpeechRule
{
    /// <summary>The range of levels speech fills, in dB (Allen, equation 29).</summary>
    public const double SpeechRangeDb = 30.0;
    /// <summary>The share of sounds missed when all of speech's range is heard (Allen, equation 31).</summary>
    public const double LeastMissed = 0.015;
    /// <summary>
    /// How much of the full range a radio's narrow channel ever passes. Fitted to NTIA Report TR-13-495 (2013), table 5: 90.7% heard rightly over
    /// 12.5 kHz analogue FM with no noise. Its modified rhyme test asks which of six words was said that differ in one sound, so it scores single sounds.
    /// </summary>
    public const double ChannelShare = 0.5655;
    /// <summary>
    /// How far below what its mode needs a line's last sound is lost, in dB. Two sources meet here: the same report's 59.0% over the degraded FM channel
    /// (tables 2 and 13) gives 16.2; and single sideband's 10 dB with peaks 6 dB above the speech (ITU-R F.339-8, note 18) gives 16.
    /// </summary>
    public const double LostBelowDb = 16.0;
    /// <summary>How much knowing what is talked about helps. Fitted to ITU-R F.339-8, table 1: single sideband at 47 dB-Hz is just usable, with 90% of
    /// sentences understood; that is 3.2 dB more than our mode needs.</summary>
    public const double Context = 3.55;

    static readonly double best = Words(double.PositiveInfinity);

    /// <summary>The share of words that get through one way, 0 to 1, on a line with this much to spare over what its mode needs.</summary>
    public static double Words(double marginDb)
    {
        double heard = ChannelShare * Math.Clamp((marginDb + LostBelowDb) / SpeechRangeDb, 0.0, 1.0);
        double sound = 1.0 - Math.Pow(LeastMissed, heard);
        return 1.0 - Math.Pow(1.0 - sound * sound * sound, Context);
    }

    /// <summary>The same against the clearest line there is: 1 when nothing is lost to noise.</summary>
    public static double Through(double marginDb) => Math.Min(1.0, Words(marginDb) / best);

    /// <summary>How many times over a thing is said until both sides have it, 1 on the clearest line: the question has to get there, and the answer back.</summary>
    public static double TimesOver(double marginDb)
    {
        double through = Math.Max(0.1, Through(marginDb));
        return 1.0 / (through * through);
    }

    /// <summary>The share of a skill gap advice closes: the whole of <paramref name="solid"/> on the clearest line, less as more of it is lost both
    /// ways; <paramref name="aid"/> is added, and the whole is at most all of it.</summary>
    public static double AdviceShare(double marginDb, double solid, double aid) =>
        Math.Min(1.0, solid / TimesOver(marginDb) + Math.Max(0.0, aid));

    /// <summary>The pace of work talked through: <paramref name="factor"/> on the clearest line, where every step is spoken once, and slower as steps are
    /// said again.</summary>
    public static double WorkPace(double factor, double marginDb) =>
        factor <= 0.0 || factor >= 1.0 ? factor : 1.0 / (1.0 + (1.0 / factor - 1.0) * TimesOver(marginDb));

    /// <summary>The chance that a message goes wrong: at least one of its <paramref name="keyWords"/> is lost every time it is said.</summary>
    public static double Lost(double marginDb, int keyWords, int timesSaid)
    {
        double wordLost = Math.Pow(1.0 - Through(marginDb), Math.Max(1, timesSaid));
        return 1.0 - Math.Pow(1.0 - wordLost, Math.Max(0, keyWords));
    }

    /// <summary>What a request costs in goodwill: their patience. The clean line's price, more as things are said again, and never more than
    /// <paramref name="most"/>.</summary>
    public static int Price(double marginDb, double clean, int most) => (int)Math.Min(most, Math.Round(clean * TimesOver(marginDb)));

    /// <summary>How much longer a talk takes than on the clearest line, in ticks.</summary>
    public static int ExtraTicks(double marginDb, int talkTicks) => (int)Math.Round(talkTicks * (TimesOver(marginDb) - 1.0));

    /// <summary>A call through two links is as good as the worse of them. One that is not speech (NaN) makes the whole not speech.</summary>
    public static double Worse(double a, double b) => double.IsNaN(a) || double.IsNaN(b) ? double.NaN : Math.Min(a, b);
}
