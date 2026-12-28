using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// How a town's researcher writes (Radio 0.160.0; docs/development/radio-data-links.md, DL65 and DL66): one word for them, and the openings, remarks and
/// closings that are theirs. A modder adds a manner with a Def and a rule pack; nothing in code names one.
/// <para>Its rules are written as the game's own grammar is. They may use [researcher], [colonist], [home], [town], [faction], [project], [thing], [satellite],
/// [time], [weather] and [asked], and ask about trust (0 a stranger, 1 known, 2 a friend), hasColonist, hasThing, cold, hot, high, slow, done and asks. Since
/// Radio 0.161.0 also [field], for a line that asks inField==true (the project is in a field the town is good at), and hasPaper (its last paper comes with the letter).
/// Since Radio 0.168.0 way (how the round went: mail, voice or road), elder (the town keeps no radio) and hasVisitor, for a line that uses [visitor] (who sat with them). A
/// line that speaks of satellites must ask way==mail, and one that speaks of a station, an operator or printing elder==false. Since Radio 0.171.0 notes (there are research notes with the letter, and not only thanks), and
/// three parts more for each manner: hello (they write first), quiet (they ask whether anybody is there, after [time]) and shut (they close the file).</para>
/// </summary>
public class JointMannerDef : Def
{
    /// <summary>Their own words: opening, remark and closing, hello, quiet and shut, included with every letter's.</summary>
    public RulePackDef? words;
    /// <summary>What they say on the research net beside what anybody may (Radio 0.176.0): evening and night for whoever keeps it, hello, remark, wanting and answering. May be left out.</summary>
    public RulePackDef? netWords;
    /// <summary>How often a researcher is like this, beside the others.</summary>
    public float commonality = 1f;
    /// <summary>How often a certain town's researcher is like this (Radio 0.227.0: a class that inherits this one may go by the town). Asked once for each town, and always answered alike.</summary>
    public virtual float CommonalityFor(RimWorld.Planet.Settlement town) => commonality;

    /// <summary>What its own letters may use or ask beside what every letter knows (Radio 0.227.0). Not asked for what is said on the research net.</summary>
    public virtual void Tell(Services.JointPartner partner, LetterTold told) { }

    /// <summary>Only for the elders of towns that keep no radio, who are never like the others (Radio 0.168.0).</summary>
    public bool elder;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (words == null) yield return "a manner needs its words";
    }
}

[DefOf]
public static class JointResearchDefOf
{
    /// <summary>A round of working papers, and the notes that come back.</summary>
    public static SatelliteMailDef PhobosRadio_MailResearch = null!;
    /// <summary>What every researcher's letters are put together from.</summary>
    public static RulePackDef PhobosRadio_JointLetter = null!;
    /// <summary>What a paper's title and summary are put together from.</summary>
    public static RulePackDef PhobosRadio_JointPaperWords = null!;
    public static ThingDef PhobosRadio_JointPaper = null!;
    public static ThingDef PhobosRadio_PaperFolder = null!;
    public static ThoughtDef PhobosRadio_NameOnPaper = null!;
    public static ThoughtDef PhobosRadio_ThankedInPaper = null!;
    /// <summary>The research net (Radio 0.176.0): what anybody may say on it, its letter, and the mood of a colonist a town speaks of.</summary>
    public static RulePackDef PhobosRadio_NetWords = null!;
    public static LetterDef PhobosRadio_ResearchNetLetter = null!;
    public static ThoughtDef PhobosRadio_NamedOnNet = null!;
    /// <summary>A case of papers on its way to a town, or of its notes on their way home (Radio 0.168.0), and the mood of whoever sat with a researcher in their own town.</summary>
    public static ThingDef PhobosRadio_JointCase = null!;
    public static ThoughtDef PhobosRadio_SatWithResearcher = null!;
    public static JobDef PhobosRadio_ReadJointNotes = null!;
    public static JobDef PhobosRadio_WorkOnTownsProblem = null!;
    public static JobDef PhobosRadio_TakeJointPicture = null!;
    /// <summary>Bench work on the town's own problem: what stands in for any other ask.</summary>
    public static JointAskDef PhobosRadio_AskBench = null!;
    /// <summary>The same work run again, where the figures do not agree; and the letter that puts an offer to the player (Radio 0.171.0).</summary>
    public static JointAskDef PhobosRadio_AskCheck = null!;
    public static LetterDef PhobosRadio_JointOffer = null!;
    /// <summary>Why a faction's goodwill changed: research done together.</summary>
    public static HistoryEventDef PhobosRadio_JointResearch = null!;

    static JointResearchDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(JointResearchDefOf));
}
