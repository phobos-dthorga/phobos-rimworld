using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// How a town's researcher writes (Radio 0.160.0; docs/development/radio-data-links.md, DL65 and DL66): one word for them, and the openings, remarks and
/// closings that are theirs. A modder adds a manner with a Def and a rule pack; nothing in code names one.
/// <para>Its rules are written as the game's own grammar is. They may use [researcher], [colonist], [home], [town], [faction], [project], [thing], [satellite],
/// [time], [weather] and [asked], and ask about trust (0 a stranger, 1 known, 2 a friend), hasColonist, hasThing, cold, hot, high, slow, done and asks. Since
/// Radio 0.161.0 also [field], for a line that asks inField==true (the project is in a field the town is good at), and hasPaper (its last paper comes with the letter).</para>
/// </summary>
public class JointMannerDef : Def
{
    /// <summary>Their own words: opening, remark and closing, included with every letter's.</summary>
    public RulePackDef? words;
    /// <summary>How often a researcher is like this, beside the others.</summary>
    public float commonality = 1f;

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
    public static JobDef PhobosRadio_FilePaper = null!;
    public static JobDef PhobosRadio_ReadJointNotes = null!;
    public static JobDef PhobosRadio_WorkOnTownsProblem = null!;
    public static JobDef PhobosRadio_TakeJointPicture = null!;
    /// <summary>Bench work on the town's own problem: what stands in for any other ask.</summary>
    public static JointAskDef PhobosRadio_AskBench = null!;
    /// <summary>Why a faction's goodwill changed: research done together.</summary>
    public static HistoryEventDef PhobosRadio_JointResearch = null!;

    static JointResearchDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(JointResearchDefOf));
}
