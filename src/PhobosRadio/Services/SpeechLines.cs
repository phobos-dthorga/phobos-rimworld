using Phobos.Radio.Physics;
using UnityEngine;

namespace Phobos.Radio.Services;

/// <summary>
/// What a voice line does to what is said over it (Radio 0.177.0; docs/development/radio-data-links.md, slice 7 part 3): the one place that chooses
/// between the words that get through (<see cref="SpeechRule"/>, while links run "as clear as the signal is") and the three names marginal, workable
/// and clean (the setting's other two choices, as before). Morse and digital keep their own rules under every choice.
/// </summary>
public static class SpeechLines
{
    /// <summary>A talk that runs over by less than this, in ticks, is not worth waiting for (authored: a second at normal speed).</summary>
    const int LeastExtraTicks = 60;

    /// <summary>A chance of being misheard under this is neither said nor read back (authored: one request in a hundred).</summary>
    public const double WorthSaying = 0.01;

    /// <summary>Whether voice lines are worked out by the words that get through.</summary>
    public static bool ByWords => RadioMod.Settings.dataSpeed == DataSpeedChoice.Shannon;

    /// <summary>Whether a mode carries speech: not keyed, and not bits. A call with no mode of its own goes by microwave, which carries it as clean speech.</summary>
    public static bool Speech(ModeDef? mode) => mode == null || !mode.keyed && mode.modem == null;

    /// <summary>Whether a call to a town is worked out by its words.</summary>
    public static bool Counts(FactionDoctorLink link) => ByWords && Speech(link.Mode);

    /// <summary>Words in a hundred, as the player reads it.</summary>
    public static string InHundred(double marginDb) => (SpeechRule.Words(marginDb) * 100.0).ToString("0");

    /// <summary>
    /// The least a link in this mode has to spare for its two ends to be in touch (Radio 0.178.0; the owner's answer of 4 Dec 2026, "Everywhere"): nothing
    /// for speech where words are counted, as the call is then as good as the words that get through. Morse, digital and orders to a machine, and speech
    /// under the setting's other two choices, still want a workable line. The one place that says so.
    /// </summary>
    public static double LeastDb(ModeDef? mode, RadioRulesDef rules) => ByWords && Speech(mode) ? rules.marginalDb : rules.workableDb;

    /// <summary>The chance a request over this line is misheard.</summary>
    public static double MishearChance(FactionDoctorLink link)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        if (Counts(link)) return SpeechRule.Lost(link.MarginDb, rules.requestKeyWords, rules.requestTimesSaid);
        return !ByWords && RadioDiplomacy.Line(link) == LinkOutcome.Marginal ? rules.radioMishearChance : 0.0;
    }

    /// <summary>The chance two colonists on one map mishear each other, before practice is counted.</summary>
    public static double ChatMishearChance(double marginDb, bool faint, RadioRulesDef rules) =>
        ByWords ? SpeechRule.Lost(marginDb, rules.requestKeyWords, rules.requestTimesSaid)
        : faint ? rules.radioMishearChance : 0.0;

    /// <summary>The chance a call for help or a sighting loses its detail: said once to a colonist who takes it down for them, with no time to read it
    /// back. Where words are counted, over the caller's own line too (Radio 0.178.0), as a faint one carries it now; there it is read back.</summary>
    public static double UrgentLossChance(MapWayHome way, RadioRulesDef rules) =>
        ByWords ? SpeechRule.Lost(way.HopMarginDb, rules.urgentKeyWords, way.Via != null ? 1 : rules.requestTimesSaid)
        : way.Faint ? rules.personRelayMishearChance : 0.0;

    /// <summary>A request's goodwill over this line: <paramref name="clean"/> on the clearest, and never more than the comms console's.</summary>
    public static int Goodwill(FactionDoctorLink link, float clean, int console) =>
        Counts(link) ? SpeechRule.Price(link.MarginDb, clean, console)
        : RadioDiplomacy.Line(link) == LinkOutcome.Clean ? Mathf.Min(console, Mathf.RoundToInt(clean)) : console;

    /// <summary>How long a request takes to get across beyond saying it once, in ticks.</summary>
    public static int RequestTicks(FactionDoctorLink link) => RequestTicks(link.Mode, link.MarginDb);

    /// <summary>The same for any line in this mode with this much to spare (Radio 0.182.0: a ship overhead).</summary>
    public static int RequestTicks(ModeDef? mode, double marginDb)
    {
        if (!ByWords || !Speech(mode)) return 0;
        int ticks = SpeechRule.ExtraTicks(marginDb, RadioRulesDef.Current.requestTalkTicks);
        return ticks < LeastExtraTicks ? 0 : ticks;
    }

    /// <summary>How many times longer a talk over this line takes; 1 for one that is not counted.</summary>
    public static double TimesOver(FactionDoctorLink? link) => link != null && Counts(link) ? SpeechRule.TimesOver(link.MarginDb) : 1.0;

    /// <summary>The share of a skill gap advice closes: by the words that get through, where the call is speech (<paramref name="marginDb"/> is a number)
    /// and words are counted; else by the line's name.</summary>
    public static double AdviceShare(LinkOutcome outcome, double marginDb, double aid, RadioRulesDef rules) =>
        outcome == LinkOutcome.NoContact ? 0.0
        : ByWords && !double.IsNaN(marginDb) ? SpeechRule.AdviceShare(marginDb, rules.adviceShareSolid, aid)
        : AdviceRule.Share(outcome, rules.adviceShareSolid, rules.adviceShareMarginal, aid);

    /// <summary>The pace of work talked through over this line.</summary>
    public static float WorkPace(double marginDb, RadioRulesDef rules) => ByWords && !double.IsNaN(marginDb)
        ? (float)SpeechRule.WorkPace(rules.adviceWorkSpeedFactor, marginDb)
        : rules.adviceWorkSpeedFactor;
}
