using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// How the towns' own papers are made (Radio 0.617.0; docs/development/colony-gazette.md, GZ27 to GZ31): what they are called, what they say of each thing, and what an editor puts before what. One Def;
/// another mod changes it by a patch.
/// </summary>
public class PhobosTownPaperRulesDef : Def
{
    /// <summary>The papers' names, from r_name on; [town] is the town.</summary>
    public RulePackDef names = null!;
    /// <summary>What a paper says, from r_story on, by (topic==...). A topic that is not in <see cref="says"/> is printed in the words the town's notice board has for it.</summary>
    public RulePackDef words = null!;
    /// <summary>The topics <see cref="words"/> has a line for.</summary>
    public List<string> says = new();
    /// <summary>What goes before what on a page, the gravest first.</summary>
    public List<string> gravest = new();
    /// <summary>A town hears of the colony's deeds from no farther than this, in tiles; a faction's own towns hear of what befell their people wherever they are.</summary>
    public float hearsTiles = 40f;
    /// <summary>Other factions with a town this near read the paper too, in tiles.</summary>
    public float readTiles = 12f;
    /// <summary>For how many days a deed of the colony's is news.</summary>
    public int deedDays = 20;
    /// <summary>A trader carries the papers of so many printing towns, the nearest within <see cref="hearsTiles"/>, and besides them the nearest one hostile to the colony.</summary>
    public int traderPapers = 3;
    /// <summary>How many front pages a home's listeners take down in an evening.</summary>
    public int heardAnEvening = 4;
    /// <summary>The hours of the evening a paper is read out in, by the town's own clock.</summary>
    public FloatRange readHours = new(18f, 22f);
    /// <summary>How many issues are kept of each town, and in all.</summary>
    public int keepATown = 3, keepInAll = 60;
    /// <summary>How many gaps the colony's own reader points out in a paper.</summary>
    public int notesMost = 2;

    public static PhobosTownPaperRulesDef Current => TownPaperDefOf.PhobosRadio_TownPapers;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (names == null || words == null) yield return "it needs names and words";
        if (keepATown < 1 || keepInAll < keepATown) yield return "keepATown is 1 or more, and keepInAll no fewer";
        if (readHours.min < 0f || readHours.max > 24f) yield return "readHours lies within a day";
    }
}

/// <summary>
/// A paper's slant (Radio 0.617.0; GZ27): what a town whose people believe one of these things leads with, and what its paper keeps quiet about. <b>It only orders and leaves out: it never changes a
/// fact</b> (the owner's card of 30 Dec 2026, "Leaves out, never lies"). A town takes the first that fits, by <see cref="order"/>; one that fits none prints everything there is room for.
/// </summary>
public class PhobosPaperSlantDef : Def
{
    public int order;
    public List<MemeDef> memes = new();
    /// <summary>Topics it puts first, and topics it leaves out.</summary>
    public List<string> leads = new(), leavesOut = new();

    static List<PhobosPaperSlantDef>? inOrder;

    static List<PhobosPaperSlantDef> InOrder => inOrder ??= DefDatabase<PhobosPaperSlantDef>.AllDefsListForReading.OrderBy(static def => def.order).ThenBy(static def => def.defName).ToList();

    /// <summary>The slant of these people's papers, or null for a plain one.</summary>
    public static PhobosPaperSlantDef? Of(Faction? faction) => faction?.ideos?.PrimaryIdeo is { } faith
        ? InOrder.Find(slant => slant.memes.Exists(meme => meme != null && faith.HasMeme(meme))) : null;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (leads.Count == 0 && leavesOut.Count == 0) yield return "it leads with nothing and leaves nothing out";
        if (leads.Exists(leavesOut.Contains)) yield return "it leads with a topic it leaves out";
    }
}

[DefOf]
public static class TownPaperDefOf
{
    public static PhobosTownPaperRulesDef PhobosRadio_TownPapers = null!;
    public static ThingDef PhobosRadio_TownPaper = null!;

    static TownPaperDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(TownPaperDefOf));
}
