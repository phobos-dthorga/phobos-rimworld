using System.Collections.Generic;
using System.Linq;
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
    /// <summary>Conditions that are a breakdown of the mind and nothing else, which a voice may end. By name, so one that is not there is no error.</summary>
    public List<string> breakdowns = new();
    /// <summary>Harmless comas that run for a set time, which a voice may shorten. Nothing that heals, changes or kills the body belongs here.</summary>
    public List<string> comas = new();

    [Unsaved] HashSet<HediffDef>? breakdownDefs, comaDefs;

    static HashSet<HediffDef> Find(List<string> names) => names.Select(DefDatabase<HediffDef>.GetNamedSilentFail).Where(static def => def != null).ToHashSet()!;

    public bool IsBreakdown(HediffDef def) => (breakdownDefs ??= Find(breakdowns)).Contains(def);
    public bool IsComa(HediffDef def) => (comaDefs ??= Find(comas)).Contains(def);

    public static CareRulesDef Current => CareDefOf.PhobosRadio_CareRules;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (recordHours <= 0f || playHours <= 0f) yield return "recording and playing a tape take some time";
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
    public static ThoughtDef PhobosRadio_HeardTheDead = null!;
    public static JobDef PhobosRadio_RecordTape = null!;
    public static JobDef PhobosRadio_PlayTape = null!;

    static CareDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(CareDefOf));
}
