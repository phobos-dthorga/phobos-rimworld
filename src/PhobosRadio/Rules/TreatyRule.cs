using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// The figures of diplomacy (Framework 0.694.0; docs/development/client-states-wars-diplomacy.md, slice 7 step 1, DS6 to DS12; the owner's cards S3, S4
/// and S10 of 15 Dec 2026). <b>Every figure is the agent's [A]</b>, the owner's choice of them as starting values, to be tried on the owner's world. They
/// live on the radio's rules Def (<c>treaties</c>), so a pack of Defs can change them. Each kind of treaty's own lines are on its kind's Def.
/// </summary>
public sealed class TreatyFigures
{
    // The trust ledger (DS6, DS7): what each deed weighs, before it fades.
    /// <summary>A treaty kept to its end, in its partner's trust.</summary>
    public float treatyKept = 10f;
    /// <summary>A treaty broken (ended early, or a war declared on the partner).</summary>
    public float treatyBroken = -30f;
    public float promiseKept = 3f;
    public float promiseBroken = -6f;
    /// <summary>A client's call for help answered, or let run out (CS11).</summary>
    public float callAnswered = 4f;
    public float callIgnored = -6f;
    /// <summary>Help the colony gives a faction (a contract met, a doctor sent, a distress call answered), once a day at most.</summary>
    public float help = 2f;
    /// <summary>A war declared on the other side.</summary>
    public float warDeclared = -15f;
    /// <summary>A raid on one of the colony's homes, in the colony's trust in the raiders.</summary>
    public float raid = -10f;
    /// <summary>An attack on the colony's people away from home.</summary>
    public float attack = -8f;
    /// <summary>The share of a broken treaty's, a missile strike's or a held boat's weight every other faction the colony has met books when it hears of it.</summary>
    public float heardShare = 0.2f;
    /// <summary>A missile strike on them that they lay to the colony (Radio 0.587.0; the owner's card wm-strike-price), and a nuclear one.</summary>
    public float struck = -15f;
    public float struckNuclear = -40f;
    /// <summary>The first nuclear strike of the game, once, with everyone who hears of it.</summary>
    public float firstNuclear = -20f;
    /// <summary>A boat of the colony's found under in their own water (Radio 0.589.0; WM23), and one they held for it. Others hear of the second alone.</summary>
    public float caughtInWater = -3f;
    public float heldInWater = -10f;
    /// <summary>Their own dead put in a bone works of the colony's, once they learn it (Radio 0.628.0; HM483). A side that hears it of somebody else's books a share.</summary>
    public float desecrated = -20f;

    // Fading (DS6, card S4).
    /// <summary>Years for an entry to fade to half its weight.</summary>
    public float halfLifeYears = 2f;
    /// <summary>Years for a broken treaty or a nuclear strike to fade to half: such things are remembered longer.</summary>
    public float breakHalfLifeYears = 4f;
    /// <summary>An entry faded below this weight, either way, is let go.</summary>
    public float forgetBelow = 0.5f;

    // Signing (DS10, DS12, card S10).
    /// <summary>The trust needed moves by this much for each level of the speaker's Social skill below <see cref="socialMiddle"/> (less above it).</summary>
    public float trustPerSocialLevel = 0.5f;
    public int socialMiddle = 10;
    /// <summary>The most the speaker's skill moves the trust needed, either way.</summary>
    public float socialMost = 5f;
    /// <summary>A courier's letter has nobody to speak for it: this much more trust is needed.</summary>
    public float letterExtra = 5f;
    /// <summary>The extra trust needed for each term, by years (0 for "until ended"): 1 year, 2 years, 5 years.</summary>
    public float twoYearExtra = 5f;
    public float fiveYearExtra = 10f;
    public float untilEndedExtra = 15f;
    /// <summary>Days before a term ends that the colony is told.</summary>
    public int noticeDays = 15;
}

/// <summary>How a proposal was put (DS10): talk counts more than a letter.</summary>
public enum TreatyVoice
{
    /// <summary>At the radio desk, or by an envoy: the speaker's Social skill counts.</summary>
    Talk,
    /// <summary>A courier's letter: no skill, and a little more trust needed.</summary>
    Letter,
}

/// <summary>A proposal's answer (DS10): signed, or which line is short and by how much.</summary>
public readonly record struct TreatyAnswer(bool Signs, int GoodwillShort, float TrustShort, float TrustNeeded);

/// <summary>The rule of diplomacy (DS6 to DS12): how trust fades and adds up, and whether a treaty is signed. Game-free; no dice.</summary>
public static class TreatyRule
{
    /// <summary>Trust's bounds: -100 to 100; nought for a stranger.</summary>
    public const float Most = 100f;

    /// <summary>An entry's weight now, halving every <paramref name="halfLifeYears"/> (card S4).</summary>
    public static float Faded(float weight, double ageYears, float halfLifeYears) =>
        halfLifeYears <= 0f ? 0f : (float)(weight * Math.Pow(0.5, Math.Max(0.0, ageYears) / halfLifeYears));

    /// <summary>Trust from the faded weights of a side's entries, held between -100 and 100.</summary>
    public static float Trust(IEnumerable<float> faded)
    {
        float sum = 0f;
        foreach (float each in faded) sum += each;
        return Math.Clamp(sum, -Most, Most);
    }

    /// <summary>Whether an entry has faded enough to be let go.</summary>
    public static bool Forgotten(float faded, TreatyFigures f) => Math.Abs(faded) < f.forgetBelow;

    /// <summary>The extra trust a term needs (DS12): 1 year none, 2 years and 5 years more, "until ended" (0 years) the most.</summary>
    public static float TermExtra(int years, TreatyFigures f) => years switch
    {
        <= 0 => f.untilEndedExtra,
        1 => 0f,
        2 => f.twoYearExtra,
        _ => f.fiveYearExtra,
    };

    /// <summary>How the voice moves the trust needed (DS10): talk by the speaker's Social skill, half a point a level from ten, at most five either way; a letter five more.</summary>
    public static float VoiceShift(TreatyVoice voice, int socialLevel, TreatyFigures f) => voice == TreatyVoice.Letter
        ? f.letterExtra
        : Math.Clamp((f.socialMiddle - socialLevel) * f.trustPerSocialLevel, -f.socialMost, f.socialMost);

    /// <summary>The trust a proposal needs: the kind's line, its term's extra, and the voice's shift.</summary>
    public static float TrustNeeded(float kindLine, int years, TreatyVoice voice, int socialLevel, TreatyFigures f) =>
        kindLine + TermExtra(years, f) + VoiceShift(voice, socialLevel, f);

    /// <summary>
    /// Whether they sign (DS10): goodwill at or past the kind's line (none where the line is below -100), and their trust in the colony at or past what is
    /// needed. Below, how short each is.
    /// </summary>
    public static TreatyAnswer Answer(int goodwill, float trust, int goodwillLine, float trustNeeded)
    {
        int goodwillShort = Math.Max(0, goodwillLine - goodwill);
        float trustShort = Math.Max(0f, trustNeeded - trust);
        return new TreatyAnswer(goodwillShort == 0 && trustShort <= 0f, goodwillShort, trustShort, trustNeeded);
    }
}
