using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Which part of a town's past a happening belongs to.</summary>
public enum TownEventTime
{
    /// <summary>How the town began: each has one.</summary>
    Founding,
    /// <summary>Its first radio, before the colony came: each town that has something to send on.</summary>
    FirstRadio,
    /// <summary>In the colony's own years.</summary>
    Since,
    /// <summary>A hard year for a whole part of the planet, which neighbours remember alike.</summary>
    HardYear,
}

/// <summary>
/// One thing that may have happened in a town (Radio 0.201.0; docs/development/living-region.md, LR31). It explains what the town is, and changes nothing about it. Data, so another writer adds
/// more. <b>Never a war, a conquest, a death or anything with the colony</b>: those happened in play, and an invented one could contradict them.
/// </summary>
public class PhobosTownEventDef : Def
{
    public TownEventTime time = TownEventTime.Since;
    public float commonality = 1f;
    /// <summary>The ways it may be told, {TOWN} the town and {PERSON} somebody there. A save keeps the place in this list, so <b>add new ones at the end and never move one</b>.</summary>
    [MustTranslate] public List<string> lines = new();
    /// <summary>It is about their radio, and says why they have or lack something. Only for factions that keep radio, and the first that is told.</summary>
    public bool radio;
    /// <summary>What the town must have on the air, and what it must not.</summary>
    public List<PhobosTownRadioPartDef> has = new(), lacks = new();
    /// <summary>The hard year it came of: told in its place, where the town fits.</summary>
    public PhobosTownEventDef? cameOf;

    public TechLevel minTechLevel = TechLevel.Undefined, maxTechLevel = TechLevel.Archotech;
    public int minPeople, maxPeople = int.MaxValue;
    /// <summary>The land's mean temperature, in degrees Celsius.</summary>
    public FloatRange temperature = new(-1000f, 1000f);
    public bool needsCoast, needsHills, needsLonely;

    static List<PhobosTownEventDef>? all;
    /// <summary>Every one by name, so a draw does not hang on the order of the mods.</summary>
    public static List<PhobosTownEventDef> All
    {
        get
        {
            if (all != null) return all;
            all = new List<PhobosTownEventDef>(DefDatabase<PhobosTownEventDef>.AllDefsListForReading);
            all.SortBy(static def => def.defName);
            return all;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (lines.Count == 0) yield return "it has no lines to tell it by";
        if (defName.Contains(' ') || defName.Contains(';') || defName.Contains(',')) yield return "its defName cannot be kept in a town's line";
        if (cameOf != null && (cameOf.time != TownEventTime.HardYear || time != TownEventTime.Since)) yield return "only something Since comes of a HardYear";
        if (!radio && time != TownEventTime.FirstRadio && (has.Count > 0 || lacks.Count > 0)) yield return "it asks for radios and is not marked as radio";
    }
}
