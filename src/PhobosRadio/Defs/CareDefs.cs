using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Mail;
using Phobos.Framework.Tapes;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>The figures of tapes and of care by mail (Radio 0.221.0; docs/development/radio-care-mail.md). All authored, in XML, for the owner's review.</summary>
public class CareRulesDef : Def
{
    /// <summary>Hours at the desk to record a tape, and hours to play one through.</summary>
    public float recordHours = 1f, playHours = 0.5f;
    /// <summary>The fewest days between two tapes by one person for another, and the fewest hours between two tapes played to one person.</summary>
    public float daysBetweenTapes = 10f, hoursBetweenPlays = 4f;
    /// <summary>Hours to read a counsellor's letter, or to read it out to somebody (Radio 0.222.0), and hours at the desk to write one with nobody asking (Radio 0.224.0).</summary>
    public float readHours = 0.5f, writeHours = 0.5f;
    /// <summary>What a counsellor's letter, voice and video weigh, in kilobytes. A voice just fits HF, and a video needs a satellite, microwave or a fast data radio.</summary>
    public float letterKilobytes = 2f, voiceKilobytes = 90f, videoKilobytes = 22000f;
    /// <summary>Hours a counsellor takes to answer for somebody who has broken down: less than for the rest.</summary>
    public FloatRange crisisAnswerHours = new(1f, 3f);
    /// <summary>The least Social skill with which one of the colony's own is any help to somebody at another home.</summary>
    public int leastCounsellorSocial = 4;
    /// <summary>Days a reply waits for its patient; after that its words are in the mail, and no more than words.</summary>
    public float replyWaitsDays = 15f;
    /// <summary>
    /// Memories by what they are, for a counsellor's letter: a loss, a pain of the body or a wrong done to it, and a quarrel. By name, so one that is not there is no error. What the game and
    /// its mods say is felt at a relation's death or loss is a loss without being listed; what is in no list is spoken of in general words.
    /// </summary>
    public List<string> losses = new(), pains = new(), quarrels = new();
    /// <summary>Conditions that are a breakdown of the mind and nothing else, which a voice may end. By name, so one that is not there is no error.</summary>
    public List<string> breakdowns = new();
    /// <summary>Harmless comas that run for a set time, which a voice may shorten. Nothing that heals, changes or kills the body belongs here.</summary>
    public List<string> comas = new();

    [Unsaved] HashSet<HediffDef>? breakdownDefs, comaDefs;

    static HashSet<HediffDef> Find(List<string> names) => names.Select(DefDatabase<HediffDef>.GetNamedSilentFail).Where(static def => def != null).ToHashSet()!;

    [Unsaved] Dictionary<string, Services.CareSort>? sorts;

    public int ReadTicks => System.Math.Max(1, (int)(readHours * GenDate.TicksPerHour));

    /// <summary>What sort of memory one is.</summary>
    public Services.CareSort SortOf(ThoughtDef memory)
    {
        if (sorts == null)
        {
            sorts = new Dictionary<string, Services.CareSort>();
            foreach (PawnRelationDef relation in DefDatabase<PawnRelationDef>.AllDefsListForReading)
                foreach (ThoughtDef? felt in new[] { relation.diedThought, relation.diedThoughtFemale, relation.lostThought, relation.lostThoughtFemale })
                    if (felt != null) sorts[felt.defName] = Services.CareSort.Loss;
            foreach (string name in losses) sorts[name] = Services.CareSort.Loss;
            foreach (string name in pains) sorts[name] = Services.CareSort.Pain;
            foreach (string name in quarrels) sorts[name] = Services.CareSort.Quarrel;
        }
        return sorts.TryGetValue(memory.defName, out Services.CareSort sort) ? sort : Services.CareSort.Other;
    }

    public bool IsBreakdown(HediffDef def) => (breakdownDefs ??= Find(breakdowns)).Contains(def);
    public bool IsComa(HediffDef def) => (comaDefs ??= Find(comas)).Contains(def);

    public static CareRulesDef Current => CareDefOf.PhobosRadio_CareRules;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (recordHours <= 0f || playHours <= 0f || readHours <= 0f || writeHours <= 0f) yield return "recording, playing, reading and writing take some time";
        if (letterKilobytes <= 0f || voiceKilobytes < letterKilobytes || videoKilobytes < voiceKilobytes) yield return "a letter is smaller than a voice, and a voice than a video";
    }
}

[DefOf]
public static class CareDefOf
{
    public static CareRulesDef PhobosRadio_CareRules = null!;
    /// <summary>One colonist's voice for another.</summary>
    public static PhobosTapeKindDef PhobosRadio_TapeFromHome = null!;
    public static RulePackDef PhobosRadio_TapeWords = null!;
    public static ThoughtDef PhobosRadio_HeardTape = null!;
    /// <summary>The voice of somebody who has died: a comfort, too soon, or unwelcome, in that order.</summary>
    public static ThoughtDef PhobosRadio_HeardTheDeadOnTape = null!;
    public static JobDef PhobosRadio_RecordTape = null!;
    public static JobDef PhobosRadio_PlayTape = null!;

    // Radio 0.222.0: therapy by mail.
    public static SatelliteMailDef PhobosRadio_Therapy = null!;
    public static PhobosMailKindDef PhobosRadio_CounsellorsAnswer = null!;
    public static PhobosCorrespondenceDef PhobosRadio_Counselling = null!;
    public static PhobosTapeKindDef PhobosRadio_CounsellorsTape = null!;
    public static RulePackDef PhobosRadio_CounselWords = null!;
    /// <summary>What a counsellor's words leave somebody with; its size is worked out when it is given.</summary>
    public static ThoughtDef PhobosRadio_Counselled = null!;
    public static JobDef PhobosRadio_ReadReply = null!;
    public static JobDef PhobosRadio_BringReply = null!;

    // Radio 0.224.0: the colony's people look after each other by themselves.
    public static SatelliteMailDef PhobosRadio_HomeTherapy = null!;
    public static SatelliteMailDef PhobosRadio_MailReadings = null!;
    public static SatelliteMailDef PhobosRadio_HomeReadings = null!;
    public static JobDef PhobosRadio_WriteCare = null!;

    static CareDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(CareDefOf));
}
